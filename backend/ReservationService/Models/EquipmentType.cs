using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

public class EquipmentType
{
    public int ID { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";
}