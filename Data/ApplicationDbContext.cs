using Microsoft.EntityFrameworkCore;
using BusBooking.Web.Models;

namespace BusBooking.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Station> Stations => Set<Station>();
        public DbSet<Train> Trains => Set<Train>();
        public DbSet<Schedule> Schedules => Set<Schedule>();
        public DbSet<User> Users => Set<User>();
        public DbSet<QueueEntry> QueueEntries => Set<QueueEntry>();
        public DbSet<AllocationRound> AllocationRounds => Set<AllocationRound>();
        public DbSet<SeatAllocation> SeatAllocations => Set<SeatAllocation>();
        public DbSet<Passenger> Passengers => Set<Passenger>();
        public DbSet<VerificationAttempt> VerificationAttempts => Set<VerificationAttempt>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<SuspiciousActivity> SuspiciousActivities => Set<SuspiciousActivity>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Station>()
                .Property(station => station.StationCode)
                .HasMaxLength(10)
                .IsRequired();

            modelBuilder.Entity<Station>()
                .Property(station => station.StationName)
                .HasMaxLength(120)
                .IsRequired();

            modelBuilder.Entity<Station>()
                .HasIndex(station => station.StationCode)
                .IsUnique();

            modelBuilder.Entity<Train>()
                .Property(train => train.TrainNumber)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<Train>()
                .Property(train => train.TrainName)
                .HasMaxLength(120)
                .IsRequired();

            modelBuilder.Entity<Train>()
                .HasIndex(train => train.TrainNumber)
                .IsUnique();

            modelBuilder.Entity<User>()
                .Property(user => user.Email)
                .HasMaxLength(256)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(user => user.PasswordHash)
                .HasMaxLength(512)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(user => user.Role)
                .HasMaxLength(40)
                .IsRequired();

            modelBuilder.Entity<Schedule>()
                .Property(schedule => schedule.RunningDays)
                .HasMaxLength(32)
                .IsRequired();

            modelBuilder.Entity<QueueEntry>()
                .Property(entry => entry.Token)
                .HasMaxLength(32)
                .IsRequired();

            modelBuilder.Entity<QueueEntry>()
                .Property(entry => entry.Status)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<Passenger>()
                .Property(passenger => passenger.FullName)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Passenger>()
                .Property(passenger => passenger.Gender)
                .HasMaxLength(16)
                .IsRequired();

            modelBuilder.Entity<Passenger>()
                .Property(passenger => passenger.IdentityDocumentLastFour)
                .HasMaxLength(4);

            modelBuilder.Entity<Passenger>()
                .Property(passenger => passenger.VerificationStatus)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<VerificationAttempt>()
                .Property(attempt => attempt.CodeHash)
                .HasMaxLength(80)
                .IsRequired();

            modelBuilder.Entity<Booking>()
                .Property(booking => booking.Status)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<Booking>()
                .Property(booking => booking.PaymentStatus)
                .HasMaxLength(24)
                .IsRequired();

            modelBuilder.Entity<Schedule>()
                .HasOne(schedule => schedule.SourceStation)
                .WithMany(station => station.SourceSchedules)
                .HasForeignKey(schedule => schedule.SourceStationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Schedule>()
                .HasOne(schedule => schedule.DestinationStation)
                .WithMany(station => station.DestinationSchedules)
                .HasForeignKey(schedule => schedule.DestinationStationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Schedule>()
                .HasOne(schedule => schedule.Train)
                .WithMany(train => train.Schedules)
                .HasForeignKey(schedule => schedule.TrainId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Email)
                .IsUnique();

            modelBuilder.Entity<QueueEntry>()
                .HasOne(entry => entry.User)
                .WithMany(user => user.QueueEntries)
                .HasForeignKey(entry => entry.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QueueEntry>()
                .HasOne(entry => entry.Schedule)
                .WithMany(schedule => schedule.QueueEntries)
                .HasForeignKey(entry => entry.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QueueEntry>()
                .HasIndex(entry => entry.Token)
                .IsUnique();

            modelBuilder.Entity<QueueEntry>()
                .HasIndex(entry => new { entry.UserId, entry.ScheduleId, entry.JourneyDate })
                .IsUnique()
                .HasFilter("[Status] IN ('Waiting', 'Allocated', 'Booked')");

            modelBuilder.Entity<Passenger>()
                .HasOne(passenger => passenger.QueueEntry)
                .WithOne(entry => entry.Passenger)
                .HasForeignKey<Passenger>(passenger => passenger.QueueEntryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Passenger>()
                .HasOne(passenger => passenger.User)
                .WithMany()
                .HasForeignKey(passenger => passenger.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QueueEntry>()
                .HasOne(entry => entry.SeatAllocation)
                .WithOne(allocation => allocation.QueueEntry)
                .HasForeignKey<SeatAllocation>(allocation => allocation.QueueEntryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SeatAllocation>()
                .HasOne(allocation => allocation.AllocationRound)
                .WithMany(round => round.SeatAllocations)
                .HasForeignKey(allocation => allocation.AllocationRoundId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SeatAllocation>()
                .HasOne(allocation => allocation.Schedule)
                .WithMany()
                .HasForeignKey(allocation => allocation.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(booking => booking.User)
                .WithMany(user => user.Bookings)
                .HasForeignKey(booking => booking.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(booking => booking.QueueEntry)
                .WithOne(entry => entry.Booking)
                .HasForeignKey<Booking>(booking => booking.QueueEntryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(booking => booking.Passenger)
                .WithOne(passenger => passenger.Booking)
                .HasForeignKey<Booking>(booking => booking.PassengerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(payment => payment.Booking)
                .WithMany(booking => booking.Payments)
                .HasForeignKey(payment => payment.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VerificationAttempt>()
                .HasOne(attempt => attempt.Passenger)
                .WithMany(passenger => passenger.VerificationAttempts)
                .HasForeignKey(attempt => attempt.PassengerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SuspiciousActivity>()
                .HasOne(activity => activity.User)
                .WithMany()
                .HasForeignKey(activity => activity.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ActivityLog>()
                .HasOne(log => log.User)
                .WithMany()
                .HasForeignKey(log => log.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QueueEntry>()
                .HasIndex(entry => new { entry.ScheduleId, entry.JourneyDate, entry.JoinedAt, entry.QueueEntryId });

            modelBuilder.Entity<SeatAllocation>()
                .HasIndex(allocation => new { allocation.ScheduleId, allocation.JourneyDate, allocation.SeatNumber })
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            modelBuilder.Entity<SeatAllocation>()
                .HasIndex(allocation => allocation.QueueEntryId)
                .IsUnique();

            modelBuilder.Entity<Booking>()
                .Property(booking => booking.Pnr)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<Booking>()
                .HasIndex(booking => booking.Pnr)
                .IsUnique();

            modelBuilder.Entity<Booking>()
                .HasIndex(booking => booking.QueueEntryId)
                .IsUnique();

            modelBuilder.Entity<Schedule>()
                .Property(schedule => schedule.BaseFare)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Booking>()
                .Property(booking => booking.Fare)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Payment>()
                .Property(payment => payment.Amount)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Payment>()
                .Property(payment => payment.Method)
                .HasMaxLength(40)
                .IsRequired();

            modelBuilder.Entity<Payment>()
                .Property(payment => payment.Result)
                .HasMaxLength(24)
                .IsRequired();

            modelBuilder.Entity<Payment>()
                .Property(payment => payment.DemoReference)
                .HasMaxLength(32);

            modelBuilder.Entity<SuspiciousActivity>()
                .Property(activity => activity.RuleId)
                .HasMaxLength(40)
                .IsRequired();

            modelBuilder.Entity<SuspiciousActivity>()
                .Property(activity => activity.ReviewStatus)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<SuspiciousActivity>()
                .Property(activity => activity.ReviewedBy)
                .HasMaxLength(256);

            modelBuilder.Entity<ActivityLog>()
                .Property(log => log.Action)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<ActivityLog>()
                .Property(log => log.ActorEmail)
                .HasMaxLength(256);

            modelBuilder.Entity<ActivityLog>()
                .Property(log => log.Details)
                .HasMaxLength(1000);
        }
    }
}