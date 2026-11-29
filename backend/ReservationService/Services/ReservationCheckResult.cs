namespace ReservationService.Services;

public class ReservationCheckResult
{
    public bool IsValid { get; set; }
    public int StatusCode { get; set; }
    public string Message { get; set; } = "";

    public static ReservationCheckResult Ok()
    {
        return new ReservationCheckResult { IsValid = true };
    }

    public static ReservationCheckResult Fail(int statusCode, string message)
    {
        return new ReservationCheckResult { IsValid = false, StatusCode = statusCode, Message = message };
    }
}