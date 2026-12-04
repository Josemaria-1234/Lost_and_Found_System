namespace LostAndFound.Models;

/// <summary>
/// A single report made by a person. The same shape is used for both
/// lost reports (the owner) and found reports (the finder).
/// </summary>
public class ItemReport
{
    public int Id { get; set; }

    /// <summary>Name of the loser (lost report) or finder (found report).</summary>
    public string PersonName { get; set; } = "";

    /// <summary>Exactly 12 digits.</summary>
    public string MatricNo { get; set; } = "";

    public string Department { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string Colour { get; set; } = "";

    /// <summary>Null when the user typed "none" - nothing is stored for brand.</summary>
    public string? Brand { get; set; }

    /// <summary>Where the item was lost, or where it was found.</summary>
    public string Place { get; set; } = "";

    /// <summary>Morning, Afternoon or Evening.</summary>
    public string PeriodOfDay { get; set; } = "";

    /// <summary>Optional short description (null if left blank).</summary>
    public string? Description { get; set; }

    /// <summary>Date the item was lost or found.</summary>
    public DateTime EventDate { get; set; }
}
