namespace InventoryApp.Client.Models;

public class PeriodInfo
{
    public int Id { get; set; }
    public int ZoneId { get; set; }
    public string ZoneCode { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public string Display =>
        $"#{Id} · {StartDate.ToLocalTime():yyyy.MM.dd HH:mm} – " +
        (EndDate == null ? "nyitott" : EndDate.Value.ToLocalTime().ToString("yyyy.MM.dd HH:mm"));
}

public class PeriodResultRoom
{
    public string Room { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class PeriodResultItem
{
    public int AssetId { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? InventoryNumber { get; set; }
    public string? Type { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ResponsiblePerson { get; set; }
    public string HomeZone { get; set; } = string.Empty;
    public int Expected { get; set; }
    public int Scanned { get; set; }
    public int Difference { get; set; }
    public List<PeriodResultRoom> Rooms { get; set; } = new();
    public string Category { get; set; } = string.Empty;

    public string Title => string.IsNullOrWhiteSpace(InventoryNumber) ? Name : $"{InventoryNumber} – {Name}";
    public string CategoryText => ResultCategories.Label(Category);
    public Color CategoryColor => ResultCategories.ColorOf(Category);

    public string QuantityText =>
        $"Elvárt: {Expected} db · Beolvasva: {Scanned} db" +
        (Difference == 0 ? "" : $" · Eltérés: {Difference:+0;-0} db");

    public string RoomsText => Rooms.Count == 0
        ? "Helyiség: –"
        : "Helyiség: " + string.Join(", ", Rooms.Select(r => $"{r.Room} ({r.Quantity} db)"));

    public string Meta
    {
        get
        {
            var parts = new List<string> { AssetSummary.ToDisplayType(Type) };
            if (Status != "active") parts.Add($"Állapot: {AssetSummary.ToStatusText(Status)}");
            if (Category == "otherZone") parts.Add($"{HomeZone} körzet eszköze");
            if (!string.IsNullOrWhiteSpace(ResponsiblePerson)) parts.Add($"Felelős: {ResponsiblePerson}");
            return string.Join(" · ", parts);
        }
    }
}

public class PeriodResultSummary
{
    public int Total { get; set; }
    public int Found { get; set; }
    public int Missing { get; set; }
    public int NotScanned { get; set; }
    public int Surplus { get; set; }
    public int OtherZone { get; set; }
    public int Inactive { get; set; }
    public int ExpectedQuantity { get; set; }
    public int ScannedQuantity { get; set; }
}

public class PeriodResult
{
    public PeriodInfo Period { get; set; } = new();
    public PeriodResultSummary Summary { get; set; } = new();
    public List<PeriodResultItem> Items { get; set; } = new();
    public int TotalCount { get; set; }
}

public static class ResultCategories
{
    public const string All = "all";

    public static string Label(string category) => category switch
    {
        All => "Összes",
        "found" => "Megvan",
        "missing" => "Hiányos",
        "notScanned" => "Nincs beolvasva",
        "surplus" => "Többlet",
        "otherZone" => "Másik körzetből",
        "inactive" => "Nem aktív",
        _ => category
    };

    public static Color ColorOf(string category) => Color.FromArgb(category switch
    {
        "found" => "#2E7D32",
        "missing" => "#EF6C00",
        "notScanned" => "#C62828",
        "surplus" => "#6A1B9A",
        "otherZone" => "#1565C0",
        "inactive" => "#616161",
        _ => "#374151"
    });
}
