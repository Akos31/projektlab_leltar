using System;

namespace InventoryApp.Client.Models;

// GET api/assets/{id}/accessories?periodId=.. egy eleme
public class AccessoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int SubNumber { get; set; }

    // assumed | verified | missing | notScanned
    public string Status { get; set; } = string.Empty;
    public DateTime? CheckedAt { get; set; }
    public int? PeriodId { get; set; }

    public string StatusText => Status switch
    {
        "assumed" => "Feltételezett (a fő eszköz beolvasva)",
        "verified" => "Ellenőrizve - megvan",
        "missing" => "Ellenőrizve - hiányzik",
        "notScanned" => "A fő eszköz nincs beolvasva ebben az időszakban",
        _ => Status
    };
}
