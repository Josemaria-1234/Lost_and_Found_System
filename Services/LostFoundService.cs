using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound.Services;

/// <summary>
/// Business-logic layer. Sits between the UI and the database.
/// </summary>
public class LostFoundService
{
    private readonly DatabaseHelper _db;

    public LostFoundService(DatabaseHelper db)
    {
        _db = db;
    }

    /// <summary>Saves a found report so future losers can be matched against it.</summary>
    public int SubmitFound(ItemReport found) => _db.AddFoundReport(found);

    /// <summary>
    /// Saves a lost report, then searches the stored found items for a match.
    /// Returns the matching found report, or null if the item is not available.
    /// </summary>
    
    public bool AlreadyClaimed(ItemReport lost) => _db.ClaimedMatchExists(lost);
    
    public ItemReport? SubmitLost(ItemReport lost)
    {
        int lostId = _db.AddLostReport(lost);
        lost.Id = lostId;
        ItemReport? match = _db.FindMatchingFoundItem(lost);

        if (match != null)
            _db.MarkRecovered(lostId, match.Id);

        return match;
    }

    public void SavePhoneNumber(int lostId, string phone) => _db.SavePhoneNumber(lostId, phone);
}
