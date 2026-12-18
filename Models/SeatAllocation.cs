namespace BusBooking.Web.Models;

public class SeatAllocation
{
    public int SeatAllocationId { get; set; }
    public int AllocationRoundId { get; set; }
    public AllocationRound? AllocationRound { get; set; }
    public int QueueEntryId { get; set; }
    public QueueEntry? QueueEntry { get; set; }
    public int ScheduleId { get; set; }
    public Schedule? Schedule { get; set; }
    public DateTime JourneyDate { get; set; }
    public int SeatNumber { get; set; }
    public bool IsActive { get; set; } = true;
}
