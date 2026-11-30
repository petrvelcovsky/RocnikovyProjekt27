using System.ComponentModel.DataAnnotations;

namespace ReservationService.Dtos;

public class CreateReservationRequest
{
    public int EquipmentID { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    [Required]
    [MaxLength(1000)]   // stejný limit jako sloupec Description ve wiki
    public string Description { get; set; } = "";
}