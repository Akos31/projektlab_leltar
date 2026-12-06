using InventoryApp.Data;
using InventoryApp.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Services
{
    public class PeriodResultService
    {
        public static readonly string[] Categories = { "notScanned", "missing", "surplus", "otherZone", "found", "inactive" };

        private readonly AppDbContext _db;

        public PeriodResultService(AppDbContext db) => _db = db;

        public async Task<PeriodResultDto?> GetAsync(int periodId)
        {
            var period = await _db.InventoryPeriods.AsNoTracking()
                .Include(p => p.InventoryZone)
                .FirstOrDefaultAsync(p => p.Id == periodId);
            if (period == null)
                return null;

            var zoneId = period.InventoryZoneId;

            var scans = await _db.Scans.AsNoTracking()
                .Where(s => s.InventoryPeriodId == periodId && !s.IsVoided)
                .Select(s => new { s.AssetId, s.ScannedQuantity, Room = s.Room!.RoomNumber })
                .ToListAsync();

            var roomsByAsset = scans
                .GroupBy(s => s.AssetId)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(s => s.Room)
                        .OrderBy(r => r.Key)
                        .Select(r => new PeriodResultRoomDto(r.Key, r.Sum(x => x.ScannedQuantity)))
                        .ToList());

            var scannedIds = roomsByAsset.Keys.ToList();

            var assets = await _db.Assets.AsNoTracking()
                .Where(a => a.InventoryZoneId == zoneId || scannedIds.Contains(a.Id))
                .Select(a => new
                {
                    a.Id,
                    a.SourceId,
                    a.Name,
                    a.Status,
                    a.ExpectedQuantity,
                    a.InventoryZoneId,
                    HomeZone = a.InventoryZone!.Code,
                    Type = a.AssetType!.Name,
                    ResponsiblePerson = a.ResponsiblePerson != null ? a.ResponsiblePerson.Name : null,
                    InventoryNumber = a.Codes
                        .Where(c => c.IsPrimary)
                        .Select(c => c.CodeValue)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var items = assets
                .Select(a =>
                {
                    var rooms = roomsByAsset.GetValueOrDefault(a.Id) ?? new List<PeriodResultRoomDto>();
                    var scanned = rooms.Sum(r => r.Quantity);
                    var ownZone = a.InventoryZoneId == zoneId;
                    var expected = ownZone && a.Status == "active" ? a.ExpectedQuantity : 0;
                    var category = !ownZone ? "otherZone"
                        : a.Status != "active" && scanned == 0 ? "inactive"
                        : scanned == expected ? "found"
                        : scanned == 0 ? "notScanned"
                        : scanned < expected ? "missing"
                        : "surplus";
                    return new PeriodResultItemDto(a.Id, a.SourceId, a.Name, a.InventoryNumber, a.Type, a.Status,
                        a.ResponsiblePerson, a.HomeZone, expected, scanned, scanned - expected, rooms, category);
                })
                .OrderBy(i => Array.IndexOf(Categories, i.Category))
                .ThenBy(i => i.Name)
                .ThenBy(i => i.SourceId)
                .ToList();

            var summary = new PeriodResultSummaryDto(
                items.Count,
                items.Count(i => i.Category == "found"),
                items.Count(i => i.Category == "missing"),
                items.Count(i => i.Category == "notScanned"),
                items.Count(i => i.Category == "surplus"),
                items.Count(i => i.Category == "otherZone"),
                items.Count(i => i.Category == "inactive"),
                items.Sum(i => i.Expected),
                items.Sum(i => i.Scanned));

            var info = new PeriodInfoDto(period.Id, zoneId, period.InventoryZone!.Code, period.InventoryZone.Name,
                period.StartDate, period.EndDate, period.Status);

            return new PeriodResultDto(info, summary, items, items.Count);
        }
    }
}
