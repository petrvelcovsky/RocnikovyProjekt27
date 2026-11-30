namespace ReservationService.Services;

public class ReservationCheckResult
{
    public bool IsValid { get; set; }
    public int StatusCode { get; set; }
    public string Code { get; set; } = "";      // strojový kód důvodu, např. RESERVATION_CONFLICT
    public string Message { get; set; } = "";   // text pro uživatele

    public static ReservationCheckResult Ok()
    {
        return new ReservationCheckResult { IsValid = true };
    }

    public static ReservationCheckResult Fail(int statusCode, string code, string message)
    {
        return new ReservationCheckResult { IsValid = false, StatusCode = statusCode, Code = code, Message = message };
    }
}