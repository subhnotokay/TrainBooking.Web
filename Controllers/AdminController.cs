using BusBooking.Web.Data;
using BusBooking.Web.Models;
using BusBooking.Web.Services;
using BusBooking.Web.ViewModels;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Web.Controllers;

[Authorize(Roles = UserRoles.Administrator)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly QueueService _queueService;

    public AdminController(ApplicationDbContext context, QueueService queueService)
    {
        _context = context;
        _queueService = queueService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new AdminDashboardViewModel
        {
            Users = await _context.Users.AsNoTracking().OrderBy(user => user.Email).ToListAsync(cancellationToken),
            Stations = await _context.Stations.AsNoTracking().OrderBy(station => station.StationCode).ToListAsync(cancellationToken),
            Trains = await _context.Trains.AsNoTracking().OrderBy(train => train.TrainNumber).ToListAsync(cancellationToken),
            Schedules = await _context.Schedules.AsNoTracking()
                .Include(schedule => schedule.Train)
                .Include(schedule => schedule.SourceStation)
                .Include(schedule => schedule.DestinationStation)
                .OrderBy(schedule => schedule.Train!.TrainNumber)
                .ToListAsync(cancellationToken),
            QueueEntries = await _context.QueueEntries.AsNoTracking()
                .Include(entry => entry.User)
                .Include(entry => entry.Schedule)!.ThenInclude(schedule => schedule!.Train)
                .OrderByDescending(entry => entry.JoinedAt).Take(100).ToListAsync(cancellationToken),
            AllocationRounds = await _context.AllocationRounds.AsNoTracking()
                .Include(round => round.Schedule)!.ThenInclude(schedule => schedule!.Train)
                .OrderByDescending(round => round.StartedAt).Take(50).ToListAsync(cancellationToken),
            Bookings = await _context.Bookings.AsNoTracking()
                .Include(booking => booking.User)
                .Include(booking => booking.Passenger)
                .Include(booking => booking.QueueEntry)!.ThenInclude(entry => entry!.Schedule)!.ThenInclude(schedule => schedule!.Train)
                .OrderByDescending(booking => booking.CreatedAt).Take(100).ToListAsync(cancellationToken),
            SuspiciousActivities = await _context.SuspiciousActivities.AsNoTracking()
                .Include(activity => activity.User)
                .OrderByDescending(activity => activity.DetectedAt).Take(100).ToListAsync(cancellationToken),
            ActivityLogs = await _context.ActivityLogs.AsNoTracking()
                .OrderByDescending(log => log.CreatedAt).Take(100).ToListAsync(cancellationToken)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStation(
        [Bind("StationCode,StationName,City")] Station station,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(station.StationCode) || string.IsNullOrWhiteSpace(station.StationName))
        {
            TempData["AdminError"] = "Station code and station name are required.";
            return RedirectToAction(nameof(Index));
        }

        station.StationCode = station.StationCode.Trim().ToUpperInvariant();
        station.StationName = station.StationName.Trim();
        station.City = station.City?.Trim() ?? string.Empty;
        if (station.StationCode.Length > 10 || station.StationName.Length > 120)
        {
            TempData["AdminError"] = "Station code must be at most 10 characters and station name at most 120.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Stations.AnyAsync(item => item.StationCode == station.StationCode, cancellationToken))
        {
            TempData["AdminError"] = "That station code already exists.";
            return RedirectToAction(nameof(Index));
        }

        _context.Stations.Add(station);
        _context.ActivityLogs.Add(AdminLog("StationCreated", station.StationCode));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStation(
        [Bind("StationId,StationCode,StationName,City")] Station model,
        CancellationToken cancellationToken)
    {
        var station = await _context.Stations.FindAsync([model.StationId], cancellationToken);
        if (station is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(model.StationCode) || string.IsNullOrWhiteSpace(model.StationName))
        {
            TempData["AdminError"] = "Station code and name are required.";
            return RedirectToAction(nameof(Index));
        }

        station.StationCode = model.StationCode.Trim().ToUpperInvariant();
        station.StationName = model.StationName.Trim();
        station.City = model.City?.Trim() ?? string.Empty;
        if (station.StationCode.Length > 10 || station.StationName.Length > 120)
        {
            TempData["AdminError"] = "Station code must be at most 10 characters and station name at most 120.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Stations.AnyAsync(
            item => item.StationId != station.StationId && item.StationCode == station.StationCode,
            cancellationToken))
        {
            TempData["AdminError"] = "That station code already exists.";
            return RedirectToAction(nameof(Index));
        }

        _context.ActivityLogs.Add(AdminLog("StationUpdated", station.StationCode));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStation(int id, CancellationToken cancellationToken)
    {
        var station = await _context.Stations.FindAsync([id], cancellationToken);
        if (station is null)
        {
            return NotFound();
        }

        var usedBySchedule = await _context.Schedules.AnyAsync(
            schedule => schedule.SourceStationId == id || schedule.DestinationStationId == id,
            cancellationToken);
        if (usedBySchedule)
        {
            TempData["AdminError"] = "A station used by a schedule cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _context.Stations.Remove(station);
        _context.ActivityLogs.Add(AdminLog("StationDeleted", station.StationCode));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTrain(
        [Bind("TrainNumber,TrainName,TotalSeats")] Train train,
        CancellationToken cancellationToken)
    {
        if (train.TotalSeats <= 0 || string.IsNullOrWhiteSpace(train.TrainNumber) || string.IsNullOrWhiteSpace(train.TrainName))
        {
            TempData["AdminError"] = "Train number, name, and a positive seat count are required.";
            return RedirectToAction(nameof(Index));
        }

        train.TrainNumber = train.TrainNumber.Trim();
        train.TrainName = train.TrainName.Trim();
        if (train.TrainNumber.Length > 20 || train.TrainName.Length > 120)
        {
            TempData["AdminError"] = "Train number must be at most 20 characters and train name at most 120.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Trains.AnyAsync(item => item.TrainNumber == train.TrainNumber, cancellationToken))
        {
            TempData["AdminError"] = "That train number already exists.";
            return RedirectToAction(nameof(Index));
        }

        _context.Trains.Add(train);
        _context.ActivityLogs.Add(AdminLog("TrainCreated", train.TrainNumber));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTrain(
        [Bind("TrainId,TrainNumber,TrainName,TotalSeats,IsActive")] Train model,
        CancellationToken cancellationToken)
    {
        var train = await _context.Trains.FindAsync([model.TrainId], cancellationToken);
        if (train is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(model.TrainNumber) || string.IsNullOrWhiteSpace(model.TrainName))
        {
            TempData["AdminError"] = "Train number and name are required.";
            return RedirectToAction(nameof(Index));
        }

        model.TrainNumber = model.TrainNumber.Trim();
        model.TrainName = model.TrainName.Trim();
        if (model.TrainNumber.Length > 20 || model.TrainName.Length > 120)
        {
            TempData["AdminError"] = "Train number must be at most 20 characters and train name at most 120.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Trains.AnyAsync(
            item => item.TrainId != model.TrainId && item.TrainNumber == model.TrainNumber,
            cancellationToken))
        {
            TempData["AdminError"] = "That train number already exists.";
            return RedirectToAction(nameof(Index));
        }

        var maximumSeatsAllocatedForOneJourney = await (
                from allocation in _context.SeatAllocations
                join schedule in _context.Schedules on allocation.ScheduleId equals schedule.ScheduleId
                where schedule.TrainId == model.TrainId && allocation.IsActive
                group allocation by new { schedule.ScheduleId, allocation.JourneyDate } into journeyAllocations
                select (int?)journeyAllocations.Count())
            .MaxAsync(cancellationToken) ?? 0;
        if (model.TotalSeats <= 0 || model.TotalSeats < maximumSeatsAllocatedForOneJourney)
        {
            TempData["AdminError"] = "Seat count must be positive and cannot be reduced below allocated seats.";
            return RedirectToAction(nameof(Index));
        }

        train.TrainNumber = model.TrainNumber.Trim();
        train.TrainName = model.TrainName.Trim();
        train.TotalSeats = model.TotalSeats;
        train.IsActive = model.IsActive;
        _context.ActivityLogs.Add(AdminLog("TrainUpdated", train.TrainNumber));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTrain(int id, CancellationToken cancellationToken)
    {
        var train = await _context.Trains.FindAsync([id], cancellationToken);
        if (train is null)
        {
            return NotFound();
        }

        if (await _context.Schedules.AnyAsync(schedule => schedule.TrainId == id, cancellationToken))
        {
            TempData["AdminError"] = "A train referenced by a schedule cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _context.Trains.Remove(train);
        _context.ActivityLogs.Add(AdminLog("TrainDeleted", train.TrainNumber));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(
        [Bind("TrainId,SourceStationId,DestinationStationId,DepartureTime,ArrivalTime,BaseFare,RunningDays")] Schedule schedule,
        CancellationToken cancellationToken)
    {
        if (schedule.TrainId <= 0 || schedule.SourceStationId <= 0 ||
            schedule.DestinationStationId <= 0 || schedule.SourceStationId == schedule.DestinationStationId ||
            schedule.BaseFare < 0 || string.IsNullOrWhiteSpace(schedule.RunningDays))
        {
            TempData["AdminError"] = "Provide a valid train, distinct stations, non-negative fare, and running days.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _context.Trains.AnyAsync(train => train.TrainId == schedule.TrainId && train.IsActive, cancellationToken) ||
            !await _context.Stations.AnyAsync(station => station.StationId == schedule.SourceStationId, cancellationToken) ||
            !await _context.Stations.AnyAsync(station => station.StationId == schedule.DestinationStationId, cancellationToken))
        {
            TempData["AdminError"] = "The selected train or station is unavailable.";
            return RedirectToAction(nameof(Index));
        }

        schedule.RunningDays = NormalizeRunningDays(schedule.RunningDays);
        if (schedule.RunningDays.Length == 0)
        {
            TempData["AdminError"] = "Running days must be Daily or a comma-separated list such as Mon,Wed,Fri.";
            return RedirectToAction(nameof(Index));
        }
        _context.Schedules.Add(schedule);
        _context.ActivityLogs.Add(AdminLog("ScheduleCreated", $"Train {schedule.TrainId}; {schedule.SourceStationId} to {schedule.DestinationStationId}."));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSchedule(
        [Bind("ScheduleId,TrainId,SourceStationId,DestinationStationId,DepartureTime,ArrivalTime,BaseFare,RunningDays,IsActive")] Schedule model,
        CancellationToken cancellationToken)
    {
        var schedule = await _context.Schedules.FindAsync([model.ScheduleId], cancellationToken);
        if (schedule is null)
        {
            return NotFound();
        }

        if (model.TrainId <= 0 || model.SourceStationId <= 0 || model.DestinationStationId <= 0 ||
            model.SourceStationId == model.DestinationStationId || model.BaseFare < 0 ||
            string.IsNullOrWhiteSpace(model.RunningDays))
        {
            TempData["AdminError"] = "Select valid train and stations, different endpoints, a non-negative fare, and running days.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedDays = NormalizeRunningDays(model.RunningDays);
        if (normalizedDays.Length == 0)
        {
            TempData["AdminError"] = "Running days must be Daily or a comma-separated list such as Mon,Wed,Fri.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.QueueEntries.AnyAsync(entry => entry.ScheduleId == model.ScheduleId, cancellationToken))
        {
            var scheduleChanged = schedule.TrainId != model.TrainId ||
                schedule.SourceStationId != model.SourceStationId ||
                schedule.DestinationStationId != model.DestinationStationId ||
                schedule.DepartureTime != model.DepartureTime ||
                schedule.ArrivalTime != model.ArrivalTime ||
                schedule.BaseFare != model.BaseFare ||
                schedule.RunningDays != normalizedDays;
            if (scheduleChanged)
            {
                TempData["AdminError"] = "A schedule with queue history cannot have its train, route, times, fare, or running days changed.";
                return RedirectToAction(nameof(Index));
            }
        }

        if (!await _context.Trains.AnyAsync(train => train.TrainId == model.TrainId, cancellationToken) ||
            !await _context.Stations.AnyAsync(station => station.StationId == model.SourceStationId, cancellationToken) ||
            !await _context.Stations.AnyAsync(station => station.StationId == model.DestinationStationId, cancellationToken))
        {
            TempData["AdminError"] = "The selected train or station is unavailable.";
            return RedirectToAction(nameof(Index));
        }

        schedule.TrainId = model.TrainId;
        schedule.SourceStationId = model.SourceStationId;
        schedule.DestinationStationId = model.DestinationStationId;
        schedule.DepartureTime = model.DepartureTime;
        schedule.ArrivalTime = model.ArrivalTime;
        schedule.BaseFare = model.BaseFare;
        schedule.RunningDays = normalizedDays;
        schedule.IsActive = model.IsActive;
        _context.ActivityLogs.Add(AdminLog("ScheduleUpdated", $"Schedule {model.ScheduleId}."));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(int id, CancellationToken cancellationToken)
    {
        var schedule = await _context.Schedules.FindAsync([id], cancellationToken);
        if (schedule is null)
        {
            return NotFound();
        }

        if (await _context.QueueEntries.AnyAsync(entry => entry.ScheduleId == id, cancellationToken) ||
            await _context.AllocationRounds.AnyAsync(round => round.ScheduleId == id, cancellationToken))
        {
            TempData["AdminError"] = "A schedule with queue or booking history cannot be deleted. Deactivate it instead.";
            return RedirectToAction(nameof(Index));
        }

        _context.Schedules.Remove(schedule);
        _context.ActivityLogs.Add(AdminLog("ScheduleDeleted", $"Schedule {id}."));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Allocate(int scheduleId, DateTime journeyDate, CancellationToken cancellationToken)
    {
        try
        {
            var round = await _queueService.AllocateAsync(scheduleId, journeyDate, User.Identity?.Name, cancellationToken);
            TempData["AdminMessage"] = $"Allocation round {round.AllocationRoundId} assigned {round.AllocatedCount} seat(s).";
        }
        catch (InvalidOperationException exception)
        {
            TempData["AdminError"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSuspiciousActivity(
        int id,
        string reviewStatus,
        CancellationToken cancellationToken)
    {
        if (reviewStatus is not ("Reviewed" or "Dismissed"))
        {
            return BadRequest();
        }

        var activity = await _context.SuspiciousActivities.FindAsync([id], cancellationToken);
        if (activity is null)
        {
            return NotFound();
        }

        activity.ReviewStatus = reviewStatus;
        activity.ReviewedBy = User.Identity?.Name;
        activity.ReviewedAt = DateTime.UtcNow;
        _context.ActivityLogs.Add(AdminLog("SuspiciousActivityReviewed", $"Activity {id}; status {reviewStatus}."));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUserActive(int id, bool isActive, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync([id], cancellationToken);
        if (user is null)
        {
            return NotFound();
        }
        if (user.Role == UserRoles.Administrator && !isActive)
        {
            TempData["AdminError"] = "Administrator accounts cannot be disabled from this dashboard.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = isActive;
        _context.ActivityLogs.Add(AdminLog(isActive ? "UserActivated" : "UserDeactivated", user.Email));
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private ActivityLog AdminLog(string action, string details) => new()
    {
        ActorEmail = User.Identity?.Name,
        Action = action,
        Details = details
    };

    private static string NormalizeRunningDays(string days)
    {
        if (days.Trim().Equals("Daily", StringComparison.OrdinalIgnoreCase))
        {
            return "Daily";
        }

        var allowed = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        var normalizedDays = days.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(day => allowed.FirstOrDefault(item =>
                item.Equals(day, StringComparison.OrdinalIgnoreCase) ||
                DateTime.TryParseExact(day, "dddd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) &&
                item.Equals(parsed.ToString("ddd"), StringComparison.OrdinalIgnoreCase)))
            .Where(day => day is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return string.Join(',', normalizedDays);
    }
}