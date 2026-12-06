using System;

namespace InventoryApp.Entities
{
    // Egy mezoszintu adatmodositas naploja - minden adatmodositaskor
    // mezonkent kulon sor, igy a teljes valtozastortenet visszakereshetoe.
    public class AssetChangeLog
    {
        public int Id { get; set; }

        public int AssetId { get; set; }
        public Asset? Asset { get; set; }

        public string FieldName { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        public int? ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }
    }
}
