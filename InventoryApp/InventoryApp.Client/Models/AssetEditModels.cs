using System;
using System.Collections.Generic;

namespace InventoryApp.Client.Models;

// Egy eszköz kódja - az AssetDetail részeként (olvasás) és a mentési
// törzsben (írás) is ugyanezt a formát használjuk.
public class AssetCodeItem
{
    public string CodeType { get; set; } = string.Empty;
    public string CodeValue { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}

// GET api/assets/{id} válasza - szerkesztéshez kellő mezőkkel kibővítve
public class AssetDetail
{
    public int Id { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int ExpectedQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public int AssetTypeId { get; set; }
    public int InventoryZoneId { get; set; }
    public int? ResponsiblePersonId { get; set; }
    public DateTime? ActivationDate { get; set; }
    public decimal? PurchaseValue { get; set; }
    public decimal? NetBookValue { get; set; }
    public string? Type { get; set; }
    public string? Zone { get; set; }
    public string? ResponsiblePersonName { get; set; }
    public string? LastKnownRoom { get; set; }
    public string? LastKnownZoneCode { get; set; }
    public DateTime? LastKnownLocationAt { get; set; }
    public string? InventoryNumber { get; set; }
    public List<AssetCodeItem> Codes { get; set; } = new();
}

// POST api/assets és PUT api/assets/{id} törzse
public class AssetUpsertPayload
{
    public string Name { get; set; } = string.Empty;
    public string? SourceId { get; set; }
    public int AssetTypeId { get; set; }
    public int InventoryZoneId { get; set; }
    public int ExpectedQuantity { get; set; } = 1;
    public DateTime? ActivationDate { get; set; }
    public decimal? PurchaseValue { get; set; }
    public decimal? NetBookValue { get; set; }
    public int? ResponsiblePersonId { get; set; }
    public List<AssetCodeItem> Codes { get; set; } = new();
}

// GET api/assets/{id}/change-log egy eleme
public class AssetChangeLogEntry
{
    public int Id { get; set; }
    public string FieldName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedByName { get; set; }

    private static string Display(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

    public string ChangeText => $"{FieldName}: {Display(OldValue)} → {Display(NewValue)}";
    public string ChangedAtText => ChangedAt.ToLocalTime().ToString("yyyy.MM.dd. HH:mm");
    public string ChangedByText => string.IsNullOrWhiteSpace(ChangedByName) ? "Ismeretlen felhasználó" : ChangedByName;
}
