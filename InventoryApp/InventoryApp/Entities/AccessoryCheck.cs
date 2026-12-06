using System;

namespace InventoryApp.Entities
{
    // Egy kiegeszito kozvetlen ellenorzesenek allapota egy adott leltari
    // idoszakban. Idoszakonkent ertendo (nem az eszkozhoz van kotve, mint
    // az Accessory.VerifiedDirectly), ezert uj idoszakban ujra kell kezdeni,
    // a korabbi idoszakok rekordja viszont megmarad.
    public class AccessoryCheck
    {
        public int Id { get; set; }

        public int AccessoryId { get; set; }
        public Accessory? Accessory { get; set; }

        public int InventoryPeriodId { get; set; }
        public InventoryPeriod? InventoryPeriod { get; set; }

        // verified = kozvetlenul ellenorizve, megvan; missing = kozvetlenul ellenorizve, hianyzik
        public string Status { get; set; } = string.Empty;

        public DateTime CheckedAt { get; set; } = DateTime.UtcNow;

        public int? CheckedByUserId { get; set; }
        public User? CheckedByUser { get; set; }

        public int? RoomId { get; set; }
        public Room? Room { get; set; }
    }
}
