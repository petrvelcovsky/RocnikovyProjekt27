using Microsoft.EntityFrameworkCore;
using ReservationService.Data;
using ReservationService.Models;
using ReservationService.Services;

namespace ReservationService.Tests;

public class ReservationValidatorTests
{
    // Pevně daný "aktuální čas" – testy tak nezávisí na dni, kdy se spouští
    private static readonly DateTime Nyni = new DateTime(2026, 11, 30, 10, 0, 0);

    // Úterý 1. 12. 2026 (pracovní den)
    private static readonly DateTime Utery = new DateTime(2026, 12, 1);

    // Pro každý test vytvoří novou databázi v paměti s testovacími daty
    private static ReservationsDbContext VytvorDatabazi()
    {
        var options = new DbContextOptionsBuilder<ReservationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new ReservationsDbContext(options);

        db.EquipmentTypes.Add(new EquipmentType { ID = 1, Name = "3D scanner" });
        db.Laboratories.Add(new Laboratory { ID = 1, Name = "Laboratoř Ostrava", Location = "Ostrava" });

        // Zařízení 1 = aktivní, zařízení 2 = deaktivované; obě lze rezervovat 30 dní dopředu
        db.Equipments.Add(new Equipment { ID = 1, InventoryNumber = "COMET-001", Name = "COMET", TypeID = 1, LaboratoryID = 1, IsActive = true, MaxAdvanceDays = 30 });
        db.Equipments.Add(new Equipment { ID = 2, InventoryNumber = "COMET-002", Name = "COMET staré", TypeID = 1, LaboratoryID = 1, IsActive = false, MaxAdvanceDays = 30 });

        // Provozní doba zařízení 1: pondělí až pátek 06:00–18:00
        for (int den = 1; den <= 5; den++)
        {
            db.EquipmentOperatingHours.Add(new EquipmentOperatingHours
            {
                EquipmentID = 1, DayOfWeek = den,
                StartTime = new TimeOnly(6, 0), EndTime = new TimeOnly(18, 0), IsEnabled = true
            });
        }

        // Odstávka: středa 9. 12. 2026, 08:00–12:00
        db.EquipmentUnavailabilities.Add(new EquipmentUnavailability
        {
            EquipmentID = 1, Start = new DateTime(2026, 12, 9, 8, 0, 0), End = new DateTime(2026, 12, 9, 12, 0, 0), Reason = "Servis"
        });

        // Existující rezervace v úterý 08:00–12:00 (Pending = blokuje)
        db.Reservations.Add(new Reservation
        {
            UserID = 1, EquipmentID = 1, Start = Utery.AddHours(8), End = Utery.AddHours(12),
            Status = ReservationStatus.Pending, CreatedAt = Nyni
        });

        // Zrušená rezervace v úterý 14:00–16:00 (Cancelled = neblokuje)
        db.Reservations.Add(new Reservation
        {
            UserID = 1, EquipmentID = 1, Start = Utery.AddHours(14), End = Utery.AddHours(16),
            Status = ReservationStatus.Cancelled, CreatedAt = Nyni
        });

        db.SaveChanges();
        return db;
    }

    // ---------- Překryvy intervalů (StartA < EndB && EndA > StartB) ----------

    [Theory]
    [InlineData(10, 14, 409)]  // přesahuje konec existující rezervace (příklad z backlogu)
    [InlineData(6, 10, 409)]   // přesahuje začátek existující rezervace
    [InlineData(9, 11, 409)]   // celá uvnitř existující rezervace
    [InlineData(6, 14, 409)]   // obklopuje existující rezervaci
    [InlineData(8, 12, 409)]   // přesně stejný termín
    [InlineData(12, 14, 0)]    // navazuje hned po (12:00 = 12:00) → povoleno
    [InlineData(6, 8, 0)]      // navazuje hned před → povoleno
    [InlineData(14, 16, 0)]    // stejný termín jako zrušená rezervace → povoleno
    public async Task Prekryv_s_existujici_rezervaci(int odHodin, int doHodin, int ocekavanyKod)
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, Utery.AddHours(odHodin), Utery.AddHours(doHodin), Nyni);

        if (ocekavanyKod == 0)
        {
            Assert.True(vysledek.IsValid);
        }
        else
        {
            Assert.False(vysledek.IsValid);
            Assert.Equal(ocekavanyKod, vysledek.StatusCode);
        }
    }

    // ---------- Ostatní pravidla ----------

    [Fact]
    public async Task Platna_rezervace_projde()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 3, 8, 0, 0), new DateTime(2026, 12, 3, 10, 0, 0), Nyni);

        Assert.True(vysledek.IsValid);
    }

    [Fact]
    public async Task Konec_pred_zacatkem_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, Utery.AddHours(10), Utery.AddHours(9), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Rezervace_pres_vice_dni_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 3, 16, 0, 0), new DateTime(2026, 12, 4, 8, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Rezervace_ne_na_celou_hodinu_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 3, 8, 30, 0), new DateTime(2026, 12, 3, 10, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Rezervace_v_minulosti_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        // dnes 08:00–09:00, ale "teď" je 10:00
        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 11, 30, 8, 0, 0), new DateTime(2026, 11, 30, 9, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Rezervace_presne_na_hranici_predstihu_projde()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        // 30. 11. + 30 dní = středa 30. 12. 2026 → ještě povoleno
        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 30, 8, 0, 0), new DateTime(2026, 12, 30, 10, 0, 0), Nyni);

        Assert.True(vysledek.IsValid);
    }

    [Fact]
    public async Task Rezervace_za_hranici_predstihu_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        // čtvrtek 31. 12. 2026 = 31 dní dopředu → už nepovoleno
        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 31, 8, 0, 0), new DateTime(2026, 12, 31, 10, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Neexistujici_zarizeni_vrati_404()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(99, Utery.AddHours(8), Utery.AddHours(9), Nyni);

        Assert.Equal(404, vysledek.StatusCode);
    }

    [Fact]
    public async Task Deaktivovane_zarizeni_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(2, Utery.AddHours(8), Utery.AddHours(9), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Vikend_bez_provozni_doby_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        // sobota 5. 12. 2026
        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 5, 8, 0, 0), new DateTime(2026, 12, 5, 10, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Mimo_provozni_dobu_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 2, 17, 0, 0), new DateTime(2026, 12, 2, 19, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }

    [Fact]
    public async Task Zasah_do_odstavky_vrati_422()
    {
        using var db = VytvorDatabazi();
        var validator = new ReservationValidator(db);

        var vysledek = await validator.ValidateAsync(1, new DateTime(2026, 12, 9, 10, 0, 0), new DateTime(2026, 12, 9, 11, 0, 0), Nyni);

        Assert.Equal(422, vysledek.StatusCode);
    }
}