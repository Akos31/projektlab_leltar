using System;
using System.Collections.Generic;

namespace InventoryApp.Client.Models;

// Egy beolvasas a hely-elozmenyben
public class LocationHistoryEntry
{
    public int ScanId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserName { get; set; }
    public bool IsOtherZone { get; set; }

    public string Detail =>
        $"{RoomNumber} · {Quantity} db · {Timestamp.ToLocalTime():yyyy.MM.dd HH:mm:ss}" +
        (string.IsNullOrWhiteSpace(UserName) ? "" : $" · {UserName}") +
        (IsOtherZone ? " · ⚠ másik körzet eszköze" : "");
}

// GET api/assets/{id}/location-history egy idoszak-csoportja (ahogy a szerver kuldi)
public class LocationHistoryPeriodItem
{
    public int PeriodId { get; set; }
    public string ZoneCode { get; set; } = string.Empty;
    public DateTime PeriodStartDate { get; set; }
    public DateTime? PeriodEndDate { get; set; }
    public string PeriodStatus { get; set; } = string.Empty;
    public List<LocationHistoryEntry> Scans { get; set; } = new();
}

// A CollectionView csoportos megjelenitesehez: maga is a beolvasasok listaja,
// plusz egy fejlec-szoveg.
public class LocationHistoryPeriodGroup : List<LocationHistoryEntry>
{
    public string HeaderText { get; }

    public LocationHistoryPeriodGroup(LocationHistoryPeriodItem source) : base(source.Scans)
    {
        var range = source.PeriodEndDate is DateTime end
            ? $"{source.PeriodStartDate.ToLocalTime():yyyy.MM.dd} – {end.ToLocalTime():yyyy.MM.dd}"
            : $"{source.PeriodStartDate.ToLocalTime():yyyy.MM.dd} – nyitott";
        HeaderText = $"#{source.PeriodId} · Zóna {source.ZoneCode} · {range}";
    }
}
