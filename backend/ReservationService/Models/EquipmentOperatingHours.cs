namespace ReservationService.Models;

public class EquipmentOperatingHours
{
    public int ID { get; set; }
    public int EquipmentID { get; set; }
    public int DayOfWeek { get; set; }        // 1 = pondělí … 7 = neděle
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsEnabled { get; set; }
}