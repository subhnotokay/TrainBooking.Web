namespace BusBooking.Web.Models;

public class VerificationAttempt
{
    public int VerificationAttemptId { get; set; }
    public int PassengerId { get; set; }
    public Passenger? Passenger { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
