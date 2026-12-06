using InventoryApp.Data;
using InventoryApp.Entities;
using InventoryApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace InventoryApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AssetsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ExcelImportService _importService;

        public AssetsController(AppDbContext db, ExcelImportService importService)
        {
            _db = db;
            _importService = importService;
        }

        // GET /api/assets?skip=0&take=100&search=...&status=...&type=...&zone=...
        // Lapozott, szûrt lista
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int skip = 0,
            [FromQuery] int take = 100,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            [FromQuery] string? type = null,
            [FromQuery] string? zone = null,
            [FromQuery] int? roomId = null,
            [FromQuery] int? responsiblePersonId = null)
        {
            skip = Math.Max(0, skip);
            take = Math.Clamp(take, 1, 200);

            IQueryable<Asset> query = _db.Assets.AsNoTracking();

            // Keresés: név, eszközazonosító vagy bármelyik kód (pl. leltárszám)
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                query = query.Where(a =>
                    EF.Functions.ILike(a.Name, pattern) ||
                    EF.Functions.ILike(a.SourceId, pattern) ||
                    a.Codes.Any(c => EF.Functions.ILike(c.CodeValue, pattern)));
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);

            if (!string.IsNullOrWhiteSpace(type))
                query = query.Where(a => a.AssetType!.Name == type);

            if (!string.IsNullOrWhiteSpace(zone))
                query = query.Where(a => a.InventoryZone!.Code == zone);

            if (roomId is not null)
                query = query.Where(a => a.Scans.Any(s => s.RoomId == roomId));

            if (responsiblePersonId is not null)
                query = query.Where(a => a.ResponsiblePersonId == responsiblePersonId);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(a => a.Id)          // stabil sorrend kell a lapozáshoz
                .Skip(skip)
                .Take(take)
                .Select(a => new
                {
                    a.Id,
                    a.SourceId,
                    a.Name,
                    a.ExpectedQuantity,
                    a.Status,
                    Type = a.AssetType!.Name,
                    Zone = a.InventoryZone!.Code,
                    InventoryNumber = a.Codes
                        .Where(c => c.IsPrimary)
                        .Select(c => c.CodeValue)
                        .FirstOrDefault(),
                                        OpenPeriodId = a.InventoryZone!.InventoryPeriods
                        .Where(p => p.Status == "open")
                        .Select(p => (int?)p.Id)
                        .FirstOrDefault(),
                                        ScannedTotal = a.Scans
                        .Where(s => s.InventoryPeriod.Status == "open")
                        .Sum(s => (int?)s.ScannedQuantity) ?? 0,
                    HasWrongZoneScan = a.Scans.Any(s => s.InventoryPeriod.Status == "open" && s.IsOtherZone),
                    AccessoryCount = a.Accessories.Count,
                    ResponsiblePersonName = a.ResponsiblePerson != null ? a.ResponsiblePerson.Name : null
                })
                .ToListAsync();

            return Ok(new { Items = items, TotalCount = totalCount });
        }

        // GET /api/assets/filters
        // A legördülõ szûrõk lehetséges értékei
        [HttpGet("filters")]
        public async Task<IActionResult> GetFilters()
        {
            var statuses = await _db.Assets
                .Select(a => a.Status).Distinct().OrderBy(s => s).ToListAsync();

            var types = await _db.Assets
                .Select(a => a.AssetType!.Name).Distinct().OrderBy(n => n).ToListAsync();

            var zones = await _db.Assets
                .Select(a => a.InventoryZone!.Code).Distinct().OrderBy(c => c).ToListAsync();

            var rooms = await _db.Rooms
                .Include(r => r.InventoryZone)
                .OrderBy(r => r.InventoryZone!.Code).ThenBy(r => r.RoomNumber)
                .Select(r => new { r.Id, Label = r.InventoryZone!.Code + " / " + r.RoomNumber })
                .ToListAsync();

            var responsiblePersons = await _db.ResponsiblePersons
                .OrderBy(p => p.Name)
                .Select(p => new { p.Id, Label = p.Name })
                .ToListAsync();

            return Ok(new { Statuses = statuses, Types = types, Zones = zones, Rooms = rooms, ResponsiblePersons = responsiblePersons });
        }
        // GET /api/assets/5
        // ID alapu kereses
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var asset = LoadAssetQuery().FirstOrDefault(a => a.Id == id);

            if (asset is null) return NotFound();
            return Ok(ToDto(asset));
        }

        // GET /api/assets/inventory/3038981
        // Leltarszam alapu kereses
        [HttpGet("inventory/{inventoryNumber}")]
        public IActionResult GetByInventoryNumber(string inventoryNumber)
        {
            var asset = LoadAssetQuery()
                .FirstOrDefault(a => a.Codes.Any(c =>
                    c.CodeType == "InventoryNumber" && c.CodeValue == inventoryNumber));

            if (asset is null)
                return NotFound($"No asset found with inventory number '{inventoryNumber}'.");

            return Ok(ToDto(asset));
        }

        public class StatusUpdateRequest
        {
            public string NewStatus { get; set; } = string.Empty;
        }

        private static readonly string[] ValidStatuses = { "active", "decommissioned", "lost", "stolen", "other" };

        // PUT /api/assets/5/status
        // Allapotvaltas - csak admin, minden valtas elozmenykent is elmentve
        [HttpPut("{id:int}/status")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] StatusUpdateRequest req)
        {
            var newStatus = req.NewStatus?.Trim().ToLowerInvariant() ?? "";
            if (!ValidStatuses.Contains(newStatus))
                return BadRequest(new { message = $"Érvénytelen állapot: '{req.NewStatus}'." });

            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == id);
            if (asset is null)
                return NotFound();

            if (asset.Status == newStatus)
                return Ok(new { asset.Id, asset.Status, asset.StatusChangedAt });

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = int.TryParse(userIdClaim, out var uid) ? uid : null;

            _db.AssetStatusHistories.Add(new AssetStatusHistory
            {
                AssetId = asset.Id,
                OldStatus = asset.Status,
                NewStatus = newStatus,
                ChangedAt = DateTime.UtcNow,
                ChangedByUserId = userId
            });

            asset.Status = newStatus;
            asset.StatusChangedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(new { asset.Id, asset.Status, asset.StatusChangedAt });
        }

        // GET /api/assets/5/status-history
        [HttpGet("{id:int}/status-history")]
        public async Task<IActionResult> GetStatusHistory(int id)
        {
            var history = await _db.AssetStatusHistories
                .Where(h => h.AssetId == id)
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new
                {
                    h.Id,
                    h.OldStatus,
                    h.NewStatus,
                    h.ChangedAt,
                    ChangedByName = h.ChangedByUser != null
                        ? (string.IsNullOrWhiteSpace(h.ChangedByUser.DisplayName) ? h.ChangedByUser.Username : h.ChangedByUser.DisplayName)
                        : null
                })
                .ToListAsync();

            return Ok(history);
        }


        public class ResponsiblePersonUpdateRequest
        {
            public int? ResponsiblePersonId { get; set; }
        }

        // PUT /api/assets/5/responsible-person
        // Felelos szemely hozzarendelese (vagy torlese, ha null) - csak admin
        [HttpPut("{id:int}/responsible-person")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> UpdateResponsiblePerson(int id, [FromBody] ResponsiblePersonUpdateRequest req)
        {
            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == id);
            if (asset is null)
                return NotFound();

            if (req.ResponsiblePersonId is not null &&
                !await _db.ResponsiblePersons.AnyAsync(p => p.Id == req.ResponsiblePersonId))
                return BadRequest(new { message = "Nincs ilyen felelős személy." });

            asset.ResponsiblePersonId = req.ResponsiblePersonId;
            await _db.SaveChangesAsync();

            return Ok(new { asset.Id, asset.ResponsiblePersonId });
        }

        public class AssetCodeRequest
        {
            public string CodeType { get; set; } = string.Empty;
            public string CodeValue { get; set; } = string.Empty;
            public bool IsPrimary { get; set; }
        }

        public class AssetUpsertRequest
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
            public List<AssetCodeRequest> Codes { get; set; } = new();
        }

        // Kozos ellenorzes a letrehozasnal es a modositasnal.
        // excludeAssetId: modositasnal a sajat eszkoz kodjait ne tekintse utkozesnek.
        private async Task<IActionResult?> ValidateUpsertAsync(AssetUpsertRequest req, int? excludeAssetId)
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                return BadRequest(new { message = "A név nem lehet üres." });

            if (!await _db.AssetTypes.AnyAsync(t => t.Id == req.AssetTypeId))
                return BadRequest(new { message = "Nincs ilyen eszköztípus." });

            if (!await _db.InventoryZones.AnyAsync(z => z.Id == req.InventoryZoneId))
                return BadRequest(new { message = "Nincs ilyen leltárkörzet." });

            if (req.ExpectedQuantity < 1)
                return BadRequest(new { message = "Az elvárt mennyiség legalább 1 kell legyen." });

            if (req.ResponsiblePersonId is not null &&
                !await _db.ResponsiblePersons.AnyAsync(p => p.Id == req.ResponsiblePersonId))
                return BadRequest(new { message = "Nincs ilyen felelős személy." });

            if (req.Codes is null || req.Codes.Count == 0)
                return BadRequest(new { message = "Legalább egy kódot meg kell adni." });

            if (req.Codes.Any(c => string.IsNullOrWhiteSpace(c.CodeValue) || string.IsNullOrWhiteSpace(c.CodeType)))
                return BadRequest(new { message = "Minden kódnak legyen típusa és értéke." });

            if (req.Codes.Count(c => c.IsPrimary) != 1)
                return BadRequest(new { message = "Pontosan egy elsődleges kódot kell megjelölni." });

            var values = req.Codes.Select(c => c.CodeValue.Trim()).ToList();
            if (values.Count != values.Distinct().Count())
                return BadRequest(new { message = "A megadott kódok között van ismétlődő érték." });

            var conflicting = await _db.AssetCodes
                .Where(c => values.Contains(c.CodeValue) && (excludeAssetId == null || c.AssetId != excludeAssetId))
                .Select(c => c.CodeValue)
                .ToListAsync();
            if (conflicting.Count > 0)
                return Conflict(new { message = $"A(z) {string.Join(", ", conflicting)} kód már másik eszközhöz tartozik." });

            return null;
        }

        private static DateTime? NormalizeUtc(DateTime? dt) =>
            dt is null ? null : DateTime.SpecifyKind(dt.Value, DateTimeKind.Utc);

        // POST /api/assets
        // Uj eszkoz kezi felvetele - csak admin
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create([FromBody] AssetUpsertRequest req)
        {
            var validation = await ValidateUpsertAsync(req, excludeAssetId: null);
            if (validation is not null) return validation;

            string sourceId;
            if (string.IsNullOrWhiteSpace(req.SourceId))
            {
                do
                {
                    sourceId = $"MAN-{Guid.NewGuid():N}".ToUpperInvariant()[..12];
                } while (await _db.Assets.AnyAsync(a => a.SourceId == sourceId));
            }
            else
            {
                sourceId = req.SourceId.Trim();
                if (await _db.Assets.AnyAsync(a => a.SourceId == sourceId))
                    return Conflict(new { message = $"Már létezik eszköz '{sourceId}' azonosítóval." });
            }

            var asset = new Asset
            {
                Name = req.Name.Trim(),
                SourceId = sourceId,
                AssetTypeId = req.AssetTypeId,
                InventoryZoneId = req.InventoryZoneId,
                ExpectedQuantity = req.ExpectedQuantity,
                ActivationDate = NormalizeUtc(req.ActivationDate),
                PurchaseValue = req.PurchaseValue,
                NetBookValue = req.NetBookValue,
                ResponsiblePersonId = req.ResponsiblePersonId,
                Status = "active",
                StatusChangedAt = DateTime.UtcNow
            };

            foreach (var c in req.Codes)
                asset.Codes.Add(new AssetCode
                {
                    CodeType = c.CodeType.Trim(),
                    CodeValue = c.CodeValue.Trim(),
                    IsPrimary = c.IsPrimary
                });

            _db.Assets.Add(asset);
            await _db.SaveChangesAsync();

            var created = await LoadAssetQuery().FirstAsync(a => a.Id == asset.Id);
            return Ok(ToDto(created));
        }

        // PUT /api/assets/5
        // Eszkozadatok modositasa - csak admin. Az allapotot NEM ez kezeli,
        // arra a PUT api/assets/{id}/status vegpont valo.
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] AssetUpsertRequest req)
        {
            var asset = await _db.Assets.Include(a => a.Codes).FirstOrDefaultAsync(a => a.Id == id);
            if (asset is null) return NotFound();

            var validation = await ValidateUpsertAsync(req, excludeAssetId: id);
            if (validation is not null) return validation;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = int.TryParse(userIdClaim, out var uid) ? uid : null;
            var now = DateTime.UtcNow;

            void LogChange(string field, string? oldValue, string? newValue)
            {
                if (oldValue == newValue) return;
                _db.AssetChangeLogs.Add(new AssetChangeLog
                {
                    AssetId = asset.Id,
                    FieldName = field,
                    OldValue = oldValue,
                    NewValue = newValue,
                    ChangedAt = now,
                    ChangedByUserId = userId
                });
            }

            var newName = req.Name.Trim();
            LogChange("Név", asset.Name, newName);
            asset.Name = newName;

            LogChange("Eszköztípus", asset.AssetTypeId.ToString(), req.AssetTypeId.ToString());
            asset.AssetTypeId = req.AssetTypeId;

            LogChange("Leltárkörzet", asset.InventoryZoneId.ToString(), req.InventoryZoneId.ToString());
            asset.InventoryZoneId = req.InventoryZoneId;

            LogChange("Elvárt mennyiség", asset.ExpectedQuantity.ToString(), req.ExpectedQuantity.ToString());
            asset.ExpectedQuantity = req.ExpectedQuantity;

            var newActivationDate = NormalizeUtc(req.ActivationDate);
            LogChange("Aktiválás dátuma", asset.ActivationDate?.ToString("O"), newActivationDate?.ToString("O"));
            asset.ActivationDate = newActivationDate;

            LogChange("Beszerzési érték", asset.PurchaseValue?.ToString(), req.PurchaseValue?.ToString());
            asset.PurchaseValue = req.PurchaseValue;

            LogChange("Nettó érték", asset.NetBookValue?.ToString(), req.NetBookValue?.ToString());
            asset.NetBookValue = req.NetBookValue;

            LogChange("Felelős személy", asset.ResponsiblePersonId?.ToString(), req.ResponsiblePersonId?.ToString());
            asset.ResponsiblePersonId = req.ResponsiblePersonId;

            // Kodok: teljes csere - a regieket toroljuk, az ujakat felvesszuk.
            // Az AssetCode-nal elfogadhato a fizikai torles (nincs rajta logikai torles),
            // magat az eszkozt viszont sosem toroljuk.
            var oldCodesText = string.Join("; ", asset.Codes.Select(c => $"{c.CodeType}:{c.CodeValue}{(c.IsPrimary ? "*" : "")}"));
            _db.AssetCodes.RemoveRange(asset.Codes);
            asset.Codes.Clear();
            foreach (var c in req.Codes)
                asset.Codes.Add(new AssetCode
                {
                    CodeType = c.CodeType.Trim(),
                    CodeValue = c.CodeValue.Trim(),
                    IsPrimary = c.IsPrimary
                });
            var newCodesText = string.Join("; ", req.Codes.Select(c => $"{c.CodeType.Trim()}:{c.CodeValue.Trim()}{(c.IsPrimary ? "*" : "")}"));
            LogChange("Kódok", oldCodesText, newCodesText);

            await _db.SaveChangesAsync();

            var fresh = await LoadAssetQuery().FirstAsync(a => a.Id == id);
            return Ok(ToDto(fresh));
        }

        // GET /api/assets/5/change-log
        [HttpGet("{id:int}/change-log")]
        public async Task<IActionResult> GetChangeLog(int id)
        {
            var log = await _db.AssetChangeLogs
                .Where(c => c.AssetId == id)
                .OrderByDescending(c => c.ChangedAt)
                .Select(c => new
                {
                    c.Id,
                    c.FieldName,
                    c.OldValue,
                    c.NewValue,
                    c.ChangedAt,
                    ChangedByName = c.ChangedByUser != null
                        ? (string.IsNullOrWhiteSpace(c.ChangedByUser.DisplayName) ? c.ChangedByUser.Username : c.ChangedByUser.DisplayName)
                        : null
                })
                .ToListAsync();

            return Ok(log);
        }

        // --- Segedmetodusok ---

        private IQueryable<Asset> LoadAssetQuery() =>
        _db.Assets
        .AsNoTracking()
        .Include(a => a.AssetType)
        .Include(a => a.InventoryZone)
        .Include(a => a.ResponsiblePerson)
        .Include(a => a.Codes)
        .Include(a => a.Accessories);

        private static object ToDto(Asset asset) => new
        {
            asset.Id,
            asset.SourceId,
            asset.Name,
            asset.ExpectedQuantity,
            asset.Status,
            asset.AssetTypeId,
            asset.InventoryZoneId,
            asset.ResponsiblePersonId,
            asset.ActivationDate,
            asset.PurchaseValue,
            asset.NetBookValue,
            Type = asset.AssetType?.Name,
            Zone = asset.InventoryZone?.Code,
            ResponsiblePersonName = asset.ResponsiblePerson?.Name,
            InventoryNumber = asset.Codes
                .Where(c => c.IsPrimary)
                .Select(c => c.CodeValue)
                .FirstOrDefault(),
            Codes = asset.Codes.Select(c => new { c.CodeType, c.CodeValue, c.IsPrimary }),
            Accessories = asset.Accessories.Select(ac => new
            {
                ac.Name,
                ac.Quantity,
                ac.SubNumber,
                ac.VerifiedDirectly
            })
        };
        // POST /api/assets/import
        // Excel feltoltese - csak admin
        [HttpPost("import")]
        [Authorize(Roles = Roles.Admin)]

        public async Task<IActionResult> Import(IFormFile file, [FromForm] string zoneName)
        {
            if (file is null || file.Length == 0)
                return BadRequest("No file was uploaded.");

            var tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.xlsx");
            await using (var stream = System.IO.File.Create(tempPath))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var result = _importService.ImportFromFile(tempPath, zoneName);
                return Ok(new
                {
                    result.Imported,
                    result.SkippedExisting,
                    result.SkippedInvalid
                });
            }
            finally
            {
                System.IO.File.Delete(tempPath);
            }
        }
    }
}
