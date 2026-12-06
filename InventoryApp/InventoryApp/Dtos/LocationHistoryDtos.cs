namespace InventoryApp.Dtos
{
    // Egy beolvasas egy eszkoz hely-elozmenyeben
    public record LocationHistoryEntryDto(
        int ScanId,
        string RoomNumber,
        int Quantity,
        DateTime Timestamp,
        string? UserName,
        bool IsOtherZone);

    // Egy leltari idoszak csoportja a hely-elozmenyben
    public record LocationHistoryPeriodDto(
        int PeriodId,
        string ZoneCode,
        DateTime PeriodStartDate,
        DateTime? PeriodEndDate,
        string PeriodStatus,
        List<LocationHistoryEntryDto> Scans);
}
