using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

public class EquipmentUnavailability
{
    public int ID { get; set; }
    public int EquipmentID { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = "";
}