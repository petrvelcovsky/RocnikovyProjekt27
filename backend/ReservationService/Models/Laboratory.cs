using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

public class Laboratory
{
    public int ID { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(100)]
    public string Location { get; set; } = "";
}