using BusBooking.Web.Models;

namespace BusBooking.Web.ViewModels;

public class AdminDashboardViewModel
{
    public IReadOnlyList<User> Users { get; set; } = Array.Empty<User>();
    public IReadOnlyList<Station> Stations { get; set; } = Array.Empty<Station>();
    public IReadOnlyList<Train> Trains { get; set; } = Array.Empty<Train>();
    public IReadOnlyList<Schedule> Schedules { get; set; } = Array.Empty<Schedule>();
    public IReadOnlyList<QueueEntry> QueueEntries { get; set; } = Array.Empty<QueueEntry>();
    public IReadOnlyList<AllocationRound> AllocationRounds { get; set; } = Array.Empty<AllocationRound>();
    public IReadOnlyList<Booking> Bookings { get; set; } = Array.Empty<Booking>();
    public IReadOnlyList<SuspiciousActivity> SuspiciousActivities { get; set; } = Array.Empty<SuspiciousActivity>();
    public IReadOnlyList<ActivityLog> ActivityLogs { get; set; } = Array.Empty<ActivityLog>();
}
