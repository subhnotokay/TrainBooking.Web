namespace BusBooking.Web.Models;

public class Booking
{
    public int BookingId { get; set; }
    public string Pnr { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User? User { get; set; }
    public int QueueEntryId { get; set; }
    public QueueEntry? QueueEntry { get; set; }
    public int PassengerId { get; set; }
    public Passenger? Passenger { get; set; }
    public decimal Fare { get; set; }
    public string Status { get; set; } = BookingStatuses.Confirmed;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
    public string PaymentStatus { get; set; } = "Pending";
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
