using System.Data;
using System.Text.Json;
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
            return Chyba(401, "MISSING_USER_IDENTITY", "Chybí identita uživatele (hlavička X-User-Id).");
        }

        try
        {
            // Kontrola, uložení rezervace i zápis události proběhnou v jedné transakci
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var check = await _validator.ValidateAsync(request.EquipmentID, request.Start, request.End, DateTime.Now);
            if (!check.IsValid)
            {
                return Chyba(check.StatusCode, check.Code, check.Message);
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
            await _db.SaveChangesAsync();   // tady rezervace dostane své ID

            // Událost ReservationCreated do Outboxu (payload podle wiki)
            var equipmentName = await _db.Equipments
                .Where(e => e.ID == reservation.EquipmentID)
                .Select(e => e.Name)
                .FirstAsync();

            var approverIds = await _db.EquipmentApprovers
                .Where(a => a.EquipmentID == reservation.EquipmentID)
                .Select(a => a.UserID)
                .ToListAsync();

            var payload = new
            {
                ReservationID = reservation.ID,
                reservation.UserID,
                reservation.EquipmentID,
                EquipmentName = equipmentName,
                ApproverIDs = approverIds,
                reservation.Start,
                reservation.End
            };

            _db.OutboxMessages.Add(new OutboxMessage
            {
                EventType = "ReservationCreated",
                Payload = JsonSerializer.Serialize(payload),
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();

            // Teprve teď se vše potvrdí najednou – buď rezervace i událost, nebo nic
            await transaction.CommitAsync();

            return StatusCode(201, reservation);   // 201 Created
        }
        catch (Exception ex) when (IsSerializationFailure(ex))
        {
            // Jiná rezervace na stejný termín se uložila ve stejnou chvíli
            return Chyba(409, "RESERVATION_CONFLICT", "Termín mezitím obsadila jiná rezervace. Zkuste to znovu.");
        }
    }

    // Chybová odpověď ve formátu Problem Details + kód důvodu (formát podle wiki Rules)
    private ObjectResult Chyba(int statusCode, string code, string message)
    {
        var result = Problem(title: message, statusCode: statusCode);
        ((ProblemDetails)result.Value!).Extensions["code"] = code;
        return result;
    }

    // PostgreSQL vrací kód 40001, když odmítne jednu ze dvou souběžných transakcí
    private static bool IsSerializationFailure(Exception ex)
    {
        var pgError = ex as PostgresException ?? ex.InnerException as PostgresException;
        return pgError != null && pgError.SqlState == PostgresErrorCodes.SerializationFailure;
    }
}