namespace BusBooking.Web.Models;

public class SuspiciousActivity
{
    public int SuspiciousActivityId { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string RuleId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
    public string ReviewStatus { get; set; } = "Open";
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
