using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Web.Services;

public class QueueService
{
    private readonly ApplicationDbContext _context;

    public QueueService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QueueEntry> JoinAsync(int userId, int scheduleId, DateTime journeyDate, CancellationToken cancellationToken = default)
    {
        var date = journeyDate.Date;
        if (date < DateTime.Today)
        {
            throw new InvalidOperationException("Journey date cannot be in the past.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var schedule = await _context.Schedules
            .Include(item => item.Train)
            .SingleOrDefaultAsync(item => item.ScheduleId == scheduleId && item.IsActive && item.Train!.IsActive, cancellationToken)
            ?? throw new InvalidOperationException("The selected train schedule is unavailable.");

        if (!RunsOnDate(schedule, date))
        {
            throw new InvalidOperationException("The selected train does not run on this journey date.");
        }

        var existingEntry = await _context.QueueEntries.SingleOrDefaultAsync(entry =>
            entry.UserId == userId &&
            entry.ScheduleId == scheduleId &&
            entry.JourneyDate == date &&
            (entry.Status == QueueStatuses.Waiting || entry.Status == QueueStatuses.Allocated || entry.Status == QueueStatuses.Booked),
            cancellationToken);
        if (existingEntry is not null)
        {
            if (existingEntry.JoinedAt >= DateTime.UtcNow.AddMinutes(-5))
            {
                _context.SuspiciousActivities.Add(new SuspiciousActivity
                {
                    UserId = userId,
                    RuleId = "REPEATED_QUEUE_JOIN",
                    Description = $"Repeated queue join attempt for schedule {scheduleId} on {date:yyyy-MM-dd}."
                });
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserId = userId,
                    Action = "RepeatedQueueJoinBlocked",
                    Details = $"Existing queue entry {existingEntry.QueueEntryId} returned."
                });
                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return existingEntry;
        }

        var entry = new QueueEntry
        {
            UserId = userId,
            ScheduleId = scheduleId,
            JourneyDate = date,
            JoinedAt = DateTime.UtcNow,
            Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(12))
        };
        _context.QueueEntries.Add(entry);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "QueueJoined",
            Details = $"Schedule {scheduleId}; journey date {date:yyyy-MM-dd}."
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entry;
    }

    public async Task<int?> GetPositionAsync(int queueEntryId, CancellationToken cancellationToken = default)
    {
        var entry = await _context.QueueEntries.AsNoTracking()
            .SingleOrDefaultAsync(item => item.QueueEntryId == queueEntryId, cancellationToken);
        if (entry is null || entry.Status != QueueStatuses.Waiting)
        {
            return null;
        }

        var entriesAheadOrAt = await _context.QueueEntries.CountAsync(other =>
            other.ScheduleId == entry.ScheduleId &&
            other.JourneyDate == entry.JourneyDate &&
            other.Status == QueueStatuses.Waiting &&
            (other.JoinedAt < entry.JoinedAt ||
             (other.JoinedAt == entry.JoinedAt && other.QueueEntryId <= entry.QueueEntryId)),
            cancellationToken);

        return entriesAheadOrAt;
    }

    public async Task<AllocationRound> AllocateAsync(
        int scheduleId,
        DateTime journeyDate,
        string? administratorEmail,
        CancellationToken cancellationToken = default)
    {
        var date = journeyDate.Date;
        if (date < DateTime.Today)
        {
            throw new InvalidOperationException("Journey date cannot be in the past.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var schedule = await _context.Schedules
            .Include(item => item.Train)
            .SingleOrDefaultAsync(item => item.ScheduleId == scheduleId && item.IsActive && item.Train!.IsActive, cancellationToken)
            ?? throw new InvalidOperationException("The selected train schedule is unavailable.");
        if (!RunsOnDate(schedule, date))
        {
            throw new InvalidOperationException("The selected train does not run on this journey date.");
        }

        var occupiedSeats = await _context.SeatAllocations
            .Where(item => item.ScheduleId == scheduleId && item.JourneyDate == date && item.IsActive)
            .Select(item => item.SeatNumber)
            .ToListAsync(cancellationToken);
        var occupied = occupiedSeats.ToHashSet();
        var freeSeats = Enumerable.Range(1, schedule.Train!.TotalSeats)
            .Where(seat => !occupied.Contains(seat))
            .ToArray();
        var waitingEntries = await _context.QueueEntries
            .Where(entry => entry.ScheduleId == scheduleId &&
                entry.JourneyDate == date &&
                entry.Status == QueueStatuses.Waiting)
            .OrderBy(entry => entry.JoinedAt)
            .ThenBy(entry => entry.QueueEntryId)
            .Take(freeSeats.Length)
            .ToListAsync(cancellationToken);

        var round = new AllocationRound
        {
            ScheduleId = scheduleId,
            JourneyDate = date,
            StartedAt = DateTime.UtcNow,
            InitiatedBy = administratorEmail
        };
        _context.AllocationRounds.Add(round);
        await _context.SaveChangesAsync(cancellationToken);

        for (var index = 0; index < waitingEntries.Count; index++)
        {
            var entry = waitingEntries[index];
            entry.Status = QueueStatuses.Allocated;
            _context.SeatAllocations.Add(new SeatAllocation
            {
                AllocationRoundId = round.AllocationRoundId,
                QueueEntryId = entry.QueueEntryId,
                ScheduleId = scheduleId,
                JourneyDate = date,
                SeatNumber = freeSeats[index]
            });
        }

        round.AllocatedCount = waitingEntries.Count;
        round.CompletedAt = DateTime.UtcNow;
        _context.ActivityLogs.Add(new ActivityLog
        {
            ActorEmail = administratorEmail,
            Action = "AllocationRoundCompleted",
            Details = $"Schedule {scheduleId}; journey date {date:yyyy-MM-dd}; allocated {waitingEntries.Count} seat(s)."
        });
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return round;
    }

    private static bool RunsOnDate(Schedule schedule, DateTime date)
    {
        return schedule.RunningDays.Equals("Daily", StringComparison.OrdinalIgnoreCase)
            || schedule.RunningDays.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Any(day => day.Equals(date.ToString("ddd", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                    || day.Equals(date.ToString("dddd", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase));
    }
}
