using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

public class Equipment
{
    public int ID { get; set; }

    [MaxLength(50)]
    public string InventoryNumber { get; set; } = "";

    [MaxLength(50)]
    public string Name { get; set; } = "";

    public int TypeID { get; set; }
    public int LaboratoryID { get; set; }
    public bool IsActive { get; set; }
    public int MaxAdvanceDays { get; set; }   // kolik dní dopředu lze rezervovat
}