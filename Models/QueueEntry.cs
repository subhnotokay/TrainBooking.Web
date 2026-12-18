namespace BusBooking.Web.Models;

public class QueueEntry
{
    public int QueueEntryId { get; set; }
    public string Token { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User? User { get; set; }
    public int ScheduleId { get; set; }
    public Schedule? Schedule { get; set; }
    public DateTime JourneyDate { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = QueueStatuses.Waiting;
    public SeatAllocation? SeatAllocation { get; set; }
    public Booking? Booking { get; set; }
    public Passenger? Passenger { get; set; }
}
