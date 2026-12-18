namespace BusBooking.Web.Models;

public class AllocationRound
{
    public int AllocationRoundId { get; set; }
    public int ScheduleId { get; set; }
    public Schedule? Schedule { get; set; }
    public DateTime JourneyDate { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int AllocatedCount { get; set; }
    public string Status { get; set; } = "Completed";
    public string? InitiatedBy { get; set; }
    public ICollection<SeatAllocation> SeatAllocations { get; set; } = new List<SeatAllocation>();
}
