namespace BusBooking.Web.Models;

public class Passenger
{
    public int PassengerId { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int QueueEntryId { get; set; }
    public QueueEntry? QueueEntry { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? IdentityDocumentLastFour { get; set; }
    public string VerificationStatus { get; set; } = VerificationStatuses.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Booking? Booking { get; set; }
    public ICollection<VerificationAttempt> VerificationAttempts { get; set; } = new List<VerificationAttempt>();
}
