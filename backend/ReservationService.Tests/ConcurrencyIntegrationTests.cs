using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReservationService.Data;
using ReservationService.Models;

namespace ReservationService.Tests;

// Integrační test: skutečné API + skutečná PostgreSQL v Dockeru (samostatná testovací databáze)
public class ConcurrencyIntegrationTests
{
    private const string TestovaciDatabaze =
        "Host=localhost;Port=5432;Database=reservations_test;Username=reservations;Password=reservations";

    [Fact]
    public async Task Ze_dvou_soubeznych_pozadavku_na_stejny_termin_uspeje_jen_jeden()
    {
        // 1) Spustí celé API v paměti, napojené na testovací databázi
        await using var aplikace = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((context, config) =>
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:ReservationsDb"] = TestovaciDatabaze
                    })));

        // 2) Čistá testovací databáze (smaže se a vytvoří znovu podle migrací) + testovací data
        int equipmentId;
        using (var scope = aplikace.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ReservationsDbContext>();
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();

            var typ = new EquipmentType { Name = "3D scanner" };
            var laborator = new Laboratory { Name = "Laboratoř Ostrava", Location = "Ostrava" };
            db.AddRange(typ, laborator);
            await db.SaveChangesAsync();

            var zarizeni = new Equipment
            {
                InventoryNumber = "TEST-001", Name = "Testovací zařízení",
                TypeID = typ.ID, LaboratoryID = laborator.ID, IsActive = true, MaxAdvanceDays = 30
            };
            db.Equipments.Add(zarizeni);
            await db.SaveChangesAsync();
            equipmentId = zarizeni.ID;

            // Provoz každý den 06:00–18:00, aby test nezávisel na tom, který den se spouští
            for (int den = 1; den <= 7; den++)
            {
                db.EquipmentOperatingHours.Add(new EquipmentOperatingHours
                {
                    EquipmentID = equipmentId, DayOfWeek = den,
                    StartTime = new TimeOnly(6, 0), EndTime = new TimeOnly(18, 0), IsEnabled = true
                });
            }
            await db.SaveChangesAsync();
        }

        // 3) Dva uživatelé chtějí stejný termín (zítra 08:00–10:00) ve stejnou chvíli
        var zitra = DateTime.Today.AddDays(1);
        var pozadavek = new
        {
            equipmentID = equipmentId,
            start = zitra.AddHours(8).ToString("yyyy-MM-ddTHH:mm:ss"),
            end = zitra.AddHours(10).ToString("yyyy-MM-ddTHH:mm:ss"),
            description = "Test souběhu"
        };

        var klient1 = aplikace.CreateClient();
        klient1.DefaultRequestHeaders.Add("X-User-Id", "1");
        var klient2 = aplikace.CreateClient();
        klient2.DefaultRequestHeaders.Add("X-User-Id", "2");

        // Task.WhenAll = oba požadavky se odešlou současně a počká se na oba
        var odpovedi = await Task.WhenAll(
            klient1.PostAsJsonAsync("/reservations", pozadavek),
            klient2.PostAsJsonAsync("/reservations", pozadavek));

        // 4) Právě jeden uspěje (201), druhý dostane 409
        Assert.Equal(1, odpovedi.Count(o => o.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, odpovedi.Count(o => o.StatusCode == HttpStatusCode.Conflict));

        // 5) V databázi je jen jedna rezervace a jedna událost v Outboxu
        using (var scope = aplikace.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ReservationsDbContext>();
            Assert.Equal(1, await db.Reservations.CountAsync());
            Assert.Equal(1, await db.OutboxMessages.CountAsync());
        }
    }
}