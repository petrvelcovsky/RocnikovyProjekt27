using Microsoft.EntityFrameworkCore;
using ReservationService.Data;
using ReservationService.Models;

namespace ReservationService.Services;

public class ReservationValidator
{
    private readonly ReservationsDbContext _db;

    public ReservationValidator(ReservationsDbContext db)
    {
        _db = db;
    }

    public async Task<ReservationCheckResult> ValidateAsync(int equipmentId, DateTime start, DateTime end)
    {
        // 1) Začátek musí být před koncem
        if (start >= end)
        {
            return ReservationCheckResult.Fail(422, "Začátek rezervace musí být před jejím koncem.");
        }

        // 2) Rezervace musí začínat i končit ve stejný den
        if (start.Date != end.Date)
        {
            return ReservationCheckResult.Fail(422, "Rezervace musí začínat i končit ve stejný den.");
        }

        // 3) Zařízení musí existovat
        var equipment = await _db.Equipments.FirstOrDefaultAsync(e => e.ID == equipmentId);
        if (equipment == null)
        {
            return ReservationCheckResult.Fail(404, "Zařízení neexistuje.");
        }

        // 4) Deaktivované zařízení nelze rezervovat
        if (!equipment.IsActive)
        {
            return ReservationCheckResult.Fail(422, "Zařízení je deaktivované a nelze ho rezervovat.");
        }

        // 5) Provozní doba pro daný den (wiki: 1 = pondělí … 7 = neděle)
        int day = start.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)start.DayOfWeek;

        var hours = await _db.EquipmentOperatingHours
            .FirstOrDefaultAsync(h => h.EquipmentID == equipmentId && h.DayOfWeek == day);

        if (hours == null || !hours.IsEnabled)
        {
            return ReservationCheckResult.Fail(422, "Zařízení v tento den není v provozu.");
        }

        if (TimeOnly.FromDateTime(start) < hours.StartTime || TimeOnly.FromDateTime(end) > hours.EndTime)
        {
            return ReservationCheckResult.Fail(422,
                $"Rezervace musí být v provozní době {hours.StartTime:HH:mm}–{hours.EndTime:HH:mm}.");
        }

        // 6) Nesmí zasahovat do odstávky (překryv: StartA < EndB && EndA > StartB)
        bool inUnavailability = await _db.EquipmentUnavailabilities.AnyAsync(u =>
            u.EquipmentID == equipmentId &&
            start < u.End && end > u.Start);

        if (inUnavailability)
        {
            return ReservationCheckResult.Fail(422, "Zařízení má v tomto čase odstávku.");
        }

        // 7) Nesmí se překrývat s jinou rezervací ve stavu Pending nebo Approved
        bool collision = await _db.Reservations.AnyAsync(r =>
            r.EquipmentID == equipmentId &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) &&
            start < r.End && end > r.Start);

        if (collision)
        {
            return ReservationCheckResult.Fail(409, "Termín koliduje s jinou rezervací.");
        }

        return ReservationCheckResult.Ok();
    }
}