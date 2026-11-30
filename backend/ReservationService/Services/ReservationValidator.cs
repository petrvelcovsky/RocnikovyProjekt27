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

    // now = aktuální čas. Předává se zvenku, aby šly testy psát s pevným datem.
    public async Task<ReservationCheckResult> ValidateAsync(int equipmentId, DateTime start, DateTime end, DateTime now)
    {
        // 1) Začátek musí být před koncem
        if (start >= end)
        {
            return ReservationCheckResult.Fail(422, "INVALID_TIME_RANGE", "Začátek rezervace musí být před jejím koncem.");
        }

        // 2) Rezervace musí začínat i končit ve stejný den
        if (start.Date != end.Date)
        {
            return ReservationCheckResult.Fail(422, "MULTI_DAY_RESERVATION", "Rezervace musí začínat i končit ve stejný den.");
        }

        // 3) Krok slotu 1 hodina: začátek i konec na celou hodinu
        //    (spolu s bodem 1 tím je zaručena i minimální délka 1 hodina)
        if (!JeCelaHodina(start) || !JeCelaHodina(end))
        {
            return ReservationCheckResult.Fail(422, "NOT_WHOLE_HOUR", "Rezervace musí začínat i končit na celou hodinu.");
        }

        // 4) Rezervaci nelze vytvořit v minulosti
        if (start < now)
        {
            return ReservationCheckResult.Fail(422, "RESERVATION_IN_PAST", "Rezervaci nelze vytvořit v minulosti.");
        }

        // 5) Zařízení musí existovat
        var equipment = await _db.Equipments.FirstOrDefaultAsync(e => e.ID == equipmentId);
        if (equipment == null)
        {
            return ReservationCheckResult.Fail(404, "EQUIPMENT_NOT_FOUND", "Zařízení neexistuje.");
        }

        // 6) Deaktivované zařízení nelze rezervovat
        if (!equipment.IsActive)
        {
            return ReservationCheckResult.Fail(422, "EQUIPMENT_INACTIVE", "Zařízení je deaktivované a nelze ho rezervovat.");
        }

        // 7) Předstih: nejvýše MaxAdvanceDays dní dopředu
        if (start.Date > now.Date.AddDays(equipment.MaxAdvanceDays))
        {
            return ReservationCheckResult.Fail(422, "ADVANCE_LIMIT_EXCEEDED",
                $"Zařízení lze rezervovat nejvýše {equipment.MaxAdvanceDays} dní dopředu.");
        }

        // 8) Provozní doba pro daný den (wiki: 1 = pondělí … 7 = neděle)
        int day = start.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)start.DayOfWeek;

        var hours = await _db.EquipmentOperatingHours
            .FirstOrDefaultAsync(h => h.EquipmentID == equipmentId && h.DayOfWeek == day);

        if (hours == null || !hours.IsEnabled)
        {
            return ReservationCheckResult.Fail(422, "NOT_OPERATING_DAY", "Zařízení v tento den není v provozu.");
        }

        if (TimeOnly.FromDateTime(start) < hours.StartTime || TimeOnly.FromDateTime(end) > hours.EndTime)
        {
            return ReservationCheckResult.Fail(422, "OUTSIDE_OPERATING_HOURS",
                $"Rezervace musí být v provozní době {hours.StartTime:HH:mm}–{hours.EndTime:HH:mm}.");
        }

        // 9) Nesmí zasahovat do odstávky (překryv: StartA < EndB && EndA > StartB)
        bool inUnavailability = await _db.EquipmentUnavailabilities.AnyAsync(u =>
            u.EquipmentID == equipmentId &&
            start < u.End && end > u.Start);

        if (inUnavailability)
        {
            return ReservationCheckResult.Fail(422, "EQUIPMENT_UNAVAILABLE", "Zařízení má v tomto čase odstávku.");
        }

        // 10) Nesmí se překrývat s jinou rezervací ve stavu Pending nebo Approved
        bool collision = await _db.Reservations.AnyAsync(r =>
            r.EquipmentID == equipmentId &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) &&
            start < r.End && end > r.Start);

        if (collision)
        {
            return ReservationCheckResult.Fail(409, "RESERVATION_CONFLICT", "Termín koliduje s jinou rezervací.");
        }

        return ReservationCheckResult.Ok();
    }

    private static bool JeCelaHodina(DateTime cas)
    {
        return cas.Minute == 0 && cas.Second == 0 && cas.Millisecond == 0;
    }
}