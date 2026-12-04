using System.Globalization;

namespace LostAndFound.UI;

/// <summary>
/// Reads and validates user input from the console. Every method keeps
/// asking until the user gives a valid answer.
/// </summary>
public static class ConsoleInput
{
    public static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = (Console.ReadLine() ?? "").Trim();
            if (value.Length > 0) return value;
            Console.WriteLine("  This field is required. Please try again.");
        }
    }

    /// <summary>Matric number must be exactly 11 digits.</summary>
    public static string ReadMatricNo(string prompt)
    {
        while (true)
        {
            string value = ReadRequired(prompt);
            if (value.Length == 11 && value.All(char.IsAsciiDigit)) return value;
            Console.WriteLine("  Matric No must be exactly 11 digits (numbers only).");
        }
    }

    public static string ReadPhoneNo(string prompt)
    {
        while (true)
        {
            string value = ReadRequired(prompt);
            if (value.Length == 11 && value[0] == '0' && value.All(char.IsAsciiDigit)) return value;
            Console.WriteLine("  Phone number must be 11 digits and start with 0.");
        }
    }
    
    /// <summary>User types "none" for no brand; returns null so nothing is stored.</summary>
    public static string? ReadBrand(string prompt)
    {
        string value = ReadRequired(prompt);
        return value.Equals("none", StringComparison.OrdinalIgnoreCase) ? null : value;
    }

    /// <summary>Optional description; blank means nothing is stored.</summary>
    public static string? ReadOptional(string prompt)
    {
        Console.Write(prompt);
        string value = (Console.ReadLine() ?? "").Trim();
        return value.Length == 0 ? null : value;
    }

    public static string ReadPeriodOfDay(string prompt)
    {
        while (true)
        {
            string value = ReadRequired(prompt).ToLowerInvariant();
            switch (value)
            {
                case "morning": case "1": return "Morning";
                case "afternoon": case "2": return "Afternoon";
                case "evening": case "3": return "Evening";
            }
            Console.WriteLine("  Please type Morning, Afternoon or Evening (or 1, 2, 3).");
        }
    }

    /// <summary>Date in dd/MM/yyyy format, not in the future.</summary>
    public static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            string value = ReadRequired(prompt);
            if (!DateTime.TryParseExact(value, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime date))
            {
                Console.WriteLine("  Invalid date. Use the format dd/MM/yyyy, e.g. 25/11/2026.");
                continue;
            }
            if (date.Date > DateTime.Today)
            {
                Console.WriteLine("  The date cannot be in the future.");
                continue;
            }
            return date.Date;
        }
    }

    /// <summary>Asks "Lost or Found" until one of the two is typed.</summary>
    public static string ReadLostOrFound()
    {
        while (true)
        {
            string value = ReadRequired("Did you LOST an item or FIND an item? Type Lost or Found: ").ToLowerInvariant();
            if (value == "lost" || value == "found") return value;
            Console.WriteLine("  Please type exactly 'Lost' or 'Found'.");
        }
    }
}
