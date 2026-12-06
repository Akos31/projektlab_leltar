namespace InventoryApp.Dtos
{
    // Egy lezárt leltári időszak a választólistához
    public record ClosedPeriodDto(
        int Id,
        int ZoneId,
        string ZoneCode,
        string ZoneName,
        DateTime StartDate,
        DateTime? EndDate,
        int ScanCount);

    // Egy időszak összesítője az összehasonlításban
    public record ComparePeriodDto(
        int Id,
        DateTime StartDate,
        DateTime? EndDate,
        int ScanCount,
        int AssetCount,     // hány különböző eszközt olvastak be
        int TotalQuantity); // összesen hány darabot

    // Egy eszköz állapota egy időszakban
    public record ComparePeriodState(
        int Quantity,
        List<string> Rooms,
        bool OtherZone);

    // Változás kategóriák (ChangeType):
    //   unchanged - mindkettőben megvan, ugyanannyi, ugyanott
    //   moved     - mindkettőben ugyanannyi, de más helyiség(ek)ben
    //   quantity  - mindkettőben megvan, de eltér a darabszám
    //   missing   - a korábbiban megvolt, a későbbiben nem került elő
    //   found     - a korábbiban nem volt meg, a későbbiben előkerült
    //   notfound  - egyikben sem olvasták be (a körzet eszköze)
    public record CompareItemDto(
        int AssetId,
        string SourceId,
        string Name,
        string? InventoryNumber,
        string? Type,
        string Status,
        int ExpectedQuantity,
        bool BelongsToZone,
        ComparePeriodState A,
        ComparePeriodState B,
        string ChangeType,
        string? AccessorySummary);

    public record CompareSummaryDto(
        int Total,
        int Unchanged,
        int Moved,
        int Quantity,
        int Missing,
        int Found,
        int NotFound);

    public record CompareResultDto(
        int ZoneId,
        string ZoneCode,
        string ZoneName,
        ComparePeriodDto PeriodA,
        ComparePeriodDto PeriodB,
        CompareSummaryDto Summary,
        List<CompareItemDto> Items);

    public record PeriodInfoDto(
        int Id,
        int ZoneId,
        string ZoneCode,
        string ZoneName,
        DateTime StartDate,
        DateTime? EndDate,
        string Status);

    public record PeriodResultRoomDto(string Room, int Quantity);

    public record PeriodResultItemDto(
        int AssetId,
        string SourceId,
        string Name,
        string? InventoryNumber,
        string? Type,
        string Status,
        string? ResponsiblePerson,
        string HomeZone,
        int Expected,
        int Scanned,
        int Difference,
        List<PeriodResultRoomDto> Rooms,
        string Category);

    public record PeriodResultSummaryDto(
        int Total,
        int Found,
        int Missing,
        int NotScanned,
        int Surplus,
        int OtherZone,
        int Inactive,
        int ExpectedQuantity,
        int ScannedQuantity);

    public record PeriodResultDto(
        PeriodInfoDto Period,
        PeriodResultSummaryDto Summary,
        List<PeriodResultItemDto> Items,
        int TotalCount);
}
