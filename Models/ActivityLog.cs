namespace BusBooking.Web.Models;

public class ActivityLog
{
    public int ActivityLogId { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string? ActorEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
