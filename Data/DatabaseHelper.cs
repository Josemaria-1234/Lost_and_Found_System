using LostAndFound.Models;
using Microsoft.Data.Sqlite;

namespace LostAndFound.Data;

/// <summary>
/// Data-storage layer. All SQL lives here so the UI and business logic
/// never touch the database directly.
/// </summary>
public class DatabaseHelper
{
    private readonly string _connectionString;

    public DatabaseHelper(string dbFile = "lostandfound.db")
    {
        _connectionString = $"Data Source={dbFile}";
        CreateTables();
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private void CreateTables()
    {
        // Both tables share the same columns. Status tracks recovery:
        //   LostItems : Open -> Matched
        //   FoundItems: Available -> Claimed
        const string schema = @"
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            PersonName  TEXT NOT NULL,
            MatricNo    TEXT NOT NULL,
            Department  TEXT NOT NULL,
            ItemName    TEXT NOT NULL,
            Colour      TEXT NOT NULL,
            Brand       TEXT NULL,
            Place       TEXT NOT NULL,
            PeriodOfDay TEXT NOT NULL,
            Description TEXT NULL,
            EventDate   TEXT NOT NULL,
            Status      TEXT NOT NULL";

        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            $"CREATE TABLE IF NOT EXISTS LostItems ({schema}); " +
            $"CREATE TABLE IF NOT EXISTS FoundItems ({schema});";
        cmd.ExecuteNonQuery();

        // Add the PhoneNo column to an existing database (ignored if it already exists).
        try
        {
            cmd.CommandText = "ALTER TABLE LostItems ADD COLUMN PhoneNo TEXT NULL;";
            cmd.ExecuteNonQuery();
        }
        catch (SqliteException) { /* column already exists */ }
    }

    public int AddLostReport(ItemReport r) => Insert("LostItems", r, "Open");

    public int AddFoundReport(ItemReport r) => Insert("FoundItems", r, "Available");

    // 'table' only ever receives the two constant names above, never user input.
    private int Insert(string table, ItemReport r, string status)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $@"
            INSERT INTO {table}
              (PersonName, MatricNo, Department, ItemName, Colour, Brand,
               Place, PeriodOfDay, Description, EventDate, Status)
            VALUES
              (@name, @matric, @dept, @item, @colour, @brand,
               @place, @period, @desc, @date, @status);
            SELECT last_insert_rowid();";

        cmd.Parameters.AddWithValue("@name", r.PersonName);
        cmd.Parameters.AddWithValue("@matric", r.MatricNo);
        cmd.Parameters.AddWithValue("@dept", r.Department);
        cmd.Parameters.AddWithValue("@item", r.ItemName);
        cmd.Parameters.AddWithValue("@colour", r.Colour);
        cmd.Parameters.AddWithValue("@brand", (object?)r.Brand ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@place", r.Place);
        cmd.Parameters.AddWithValue("@period", r.PeriodOfDay);
        cmd.Parameters.AddWithValue("@desc", (object?)r.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@date", r.EventDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("@status", status);

        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>
    /// Looks for an unclaimed found item that matches the lost report on
    /// item, colour and place. If the loser gave a brand, the brand
    /// must match too; if they typed "none", brand is ignored.
    /// Comparison is case-insensitive.
    /// </summary>
    public ItemReport? FindMatchingFoundItem(ItemReport lost)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT * FROM FoundItems
            WHERE Status = 'Available'
              AND ItemName = @item COLLATE NOCASE
              AND Colour   = @colour COLLATE NOCASE
              AND Place    = @place COLLATE NOCASE
              AND (@brand IS NULL OR Brand = @brand COLLATE NOCASE)
            ORDER BY Id
            LIMIT 1;";

        cmd.Parameters.AddWithValue("@item", lost.ItemName);
        cmd.Parameters.AddWithValue("@colour", lost.Colour);
        cmd.Parameters.AddWithValue("@place", lost.Place);
        cmd.Parameters.AddWithValue("@brand", (object?)lost.Brand ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new ItemReport
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            PersonName = reader.GetString(reader.GetOrdinal("PersonName")),
            MatricNo = reader.GetString(reader.GetOrdinal("MatricNo")),
            Department = reader.GetString(reader.GetOrdinal("Department")),
            ItemName = reader.GetString(reader.GetOrdinal("ItemName")),
            Colour = reader.GetString(reader.GetOrdinal("Colour")),
            Brand = reader.IsDBNull(reader.GetOrdinal("Brand")) ? null : reader.GetString(reader.GetOrdinal("Brand")),
            Place = reader.GetString(reader.GetOrdinal("Place")),
            PeriodOfDay = reader.GetString(reader.GetOrdinal("PeriodOfDay")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            EventDate = DateTime.ParseExact(reader.GetString(reader.GetOrdinal("EventDate")), "yyyy-MM-dd", null)
        };
    }

    /// <summary>True if a matching found item exists but was already claimed.</summary>
    public bool ClaimedMatchExists(ItemReport lost)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT COUNT(*) FROM FoundItems
            WHERE Status = 'Claimed'
              AND ItemName = @item COLLATE NOCASE
              AND Colour   = @colour COLLATE NOCASE
              AND Place    = @place COLLATE NOCASE
              AND (@brand IS NULL OR Brand = @brand COLLATE NOCASE);";

        cmd.Parameters.AddWithValue("@item", lost.ItemName);
        cmd.Parameters.AddWithValue("@colour", lost.Colour);
        cmd.Parameters.AddWithValue("@place", lost.Place);
        cmd.Parameters.AddWithValue("@brand", (object?)lost.Brand ?? DBNull.Value);

        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    /// <summary>Saves the loser's phone number against their lost report.</summary>
    public void SavePhoneNumber(int lostId, string phone)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE LostItems SET PhoneNo = @phone WHERE Id = @id";
        cmd.Parameters.AddWithValue("@phone", phone);
        cmd.Parameters.AddWithValue("@id", lostId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Marks the found item as claimed and the lost report as matched.</summary>
    public void MarkRecovered(int lostId, int foundId)
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE FoundItems SET Status = 'Claimed' WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", foundId);
            cmd.ExecuteNonQuery();
        }
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE LostItems SET Status = 'Matched' WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", lostId);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }
}