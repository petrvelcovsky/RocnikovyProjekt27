namespace ReservationService.Models;

// Přiřazení schvalovatele k zařízení (wiki: složený PK EquipmentID + UserID)
public class EquipmentApprover
{
    public int EquipmentID { get; set; }
    public int UserID { get; set; }   // logický odkaz do Auth DB, bez FK
}