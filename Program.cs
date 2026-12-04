using LostAndFound.Data;
using LostAndFound.Models;
using LostAndFound.Services;
using LostAndFound.UI;

var db = new DatabaseHelper();
var service = new LostFoundService(db);

// The program never ends on its own: after each person is done, it
// restarts and greets the next person. Close the window or press Ctrl+C to quit.
while (true)
{
    Console.WriteLine();
    Console.WriteLine("==========================================");
    Console.WriteLine("      LOST AND FOUND MANAGEMENT SYSTEM");
    Console.WriteLine("==========================================");

    string choice = ConsoleInput.ReadLostOrFound();
    Console.WriteLine();

    if (choice == "lost")
        HandleLost(service);
    else
        HandleFound(service);

    Console.WriteLine();
    Console.WriteLine("Press Enter for the next person...");
    Console.ReadLine();
    Console.Clear();
}

static void HandleLost(LostFoundService service)
{
    Console.WriteLine("--- LOST ITEM REPORT ---");

    var report = new ItemReport
    {
        PersonName = ConsoleInput.ReadRequired("Name of Student: "),
        MatricNo = ConsoleInput.ReadMatricNo("Matric No (11 digits): "),
        Department = ConsoleInput.ReadRequired("Department: "),
        ItemName = ConsoleInput.ReadRequired("Item lost: "),
        Colour = ConsoleInput.ReadRequired("Colour: "),
        Brand = ConsoleInput.ReadBrand("Brand (type 'none' if no brand): "),
        Place = ConsoleInput.ReadRequired("Where it was lost: "),
        PeriodOfDay = ConsoleInput.ReadPeriodOfDay("Period of day (Morning / Afternoon / Evening): "),
        Description = ConsoleInput.ReadOptional("Short description (optional, press Enter to skip): "),
        EventDate = ConsoleInput.ReadDate("Date it was lost (dd/MM/yyyy): ")
    };

    Console.WriteLine();
    Console.WriteLine("Searching the found items...");

    ItemReport? match = service.SubmitLost(report);

    Console.WriteLine();
    if (match == null)
{
        if (service.AlreadyClaimed(report))
        {
            Console.WriteLine("This item has already been matched and claimed by its owner.");
            Console.WriteLine("It can no longer be claimed.");
        }
        else
        {
            Console.WriteLine("Sorry, your item is not here or not available yet.");
            Console.WriteLine("Your report has been saved. Please check again later.");
        }
}
    else
    {
        Console.WriteLine("GOOD NEWS! Your item has been found. It belongs to you.");
        Console.WriteLine($"  Item      : {match.ColourAndItem()}");
        Console.WriteLine($"  Found at  : {match.Place} ({match.PeriodOfDay}, {match.EventDate:dd/MM/yyyy})");
        Console.WriteLine();
        Console.WriteLine($"It was found by {match.PersonName} in the {match.PeriodOfDay.ToLower()} on {match.EventDate:dd MMMM yyyy}.");

        string phone = ConsoleInput.ReadPhoneNo("Please enter your phone number to collect it : ");
        service.SavePhoneNumber(report.Id, phone);
        
        Console.WriteLine();
        Console.WriteLine("You may proceed to collect your found item.");

        Console.WriteLine();
        Console.WriteLine("Thank you for using the Lost and Found Management System.");
    }
}

static void HandleFound(LostFoundService service)
{
    Console.WriteLine("--- FOUND ITEM REPORT ---");

    var report = new ItemReport
    {
        PersonName = ConsoleInput.ReadRequired("Name of Student: "),
        MatricNo = ConsoleInput.ReadMatricNo("Matric No (11 digits): "),
        Department = ConsoleInput.ReadRequired("Department: "),
        ItemName = ConsoleInput.ReadRequired("Item found: "),
        Colour = ConsoleInput.ReadRequired("Colour: "),
        Brand = ConsoleInput.ReadBrand("Brand (type 'none' if no brand): "),
        Place = ConsoleInput.ReadRequired("Place it was found: "),
        PeriodOfDay = ConsoleInput.ReadPeriodOfDay("Period of day (Morning / Afternoon / Evening): "),
        Description = ConsoleInput.ReadOptional("Short description (optional, press Enter to skip): "),
        EventDate = ConsoleInput.ReadDate("Date it was found (dd/MM/yyyy): ")
    };

    service.SubmitFound(report);

    Console.WriteLine();
    Console.WriteLine("Thank you! The found item has been recorded.");
    Console.WriteLine("The owner will be matched to it when they report the loss.");
}

// Small display helper kept next to the entry point.
static class ReportExtensions
{
    public static string ColourAndItem(this ItemReport r) =>
        r.Brand == null ? $"{r.Colour} {r.ItemName}" : $"{r.Colour} {r.Brand} {r.ItemName}";
}
