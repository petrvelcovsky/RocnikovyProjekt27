using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

public class Reservation
{
    public int ID { get; set; }
    public int UserID { get; set; }
    public int EquipmentID { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }

    [MaxLength(1000)]
    public string Description { get; set; } = "";

    public ReservationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}