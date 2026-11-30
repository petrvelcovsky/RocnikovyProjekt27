using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReservationService.Data;
using ReservationService.Dtos;
using ReservationService.Models;
using ReservationService.Services;


namespace ReservationService.Controllers;

[ApiController]
[Route("reservations")]
public class ReservationsController : ControllerBase
{
    private readonly ReservationsDbContext _db;
    private readonly ReservationValidator _validator;

    public ReservationsController(ReservationsDbContext db, ReservationValidator validator)
    {
        _db = db;
        _validator = validator;
    }

    // POST /reservations – vytvoření požadavku na měření (US 4.1)
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromHeader(Name = "X-User-Id")] int? userId,
        CreateReservationRequest request)
    {
        // Identitu uživatele posílá brána Traefik v hlavičce X-User-Id
        if (userId == null)
        {
            return StatusCode(401, new { message = "Chybí identita uživatele (hlavička X-User-Id)." });
        }

        try
        {
            // Kontrola i uložení proběhnou v jedné transakci (ochrana proti souběhu)
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var check = await _validator.ValidateAsync(request.EquipmentID, request.Start, request.End);
            if (!check.IsValid)
            {
                return StatusCode(check.StatusCode, new { message = check.Message });
            }

            var reservation = new Reservation
            {
                UserID = userId.Value,
                EquipmentID = request.EquipmentID,
                Start = request.Start,
                End = request.End,
                Description = request.Description,
                Status = ReservationStatus.Pending,   // nová rezervace vždy čeká na schválení
                CreatedAt = DateTime.Now
            };

            _db.Reservations.Add(reservation);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return StatusCode(201, reservation);   // 201 Created
        }
        catch (Exception ex) when (IsSerializationFailure(ex))
        {
            // Jiná rezervace na stejný termín se uložila ve stejnou chvíli
            return StatusCode(409, new { message = "Termín mezitím obsadila jiná rezervace. Zkuste to znovu." });
        }
    }

    // PostgreSQL vrací kód 40001, když odmítne jednu ze dvou souběžných transakcí
    private static bool IsSerializationFailure(Exception ex)
    {
        var pgError = ex as PostgresException ?? ex.InnerException as PostgresException;
        return pgError != null && pgError.SqlState == PostgresErrorCodes.SerializationFailure;
    }
}