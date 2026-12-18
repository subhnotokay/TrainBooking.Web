using System.Security.Claims;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using BusBooking.Web.Services;
using BusBooking.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Web.Controllers;

[Authorize]
public class QueueController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly QueueService _queueService;
    private readonly BookingWorkflowService _bookingService;

    public QueueController(
        ApplicationDbContext context,
        QueueService queueService,
        BookingWorkflowService bookingService)
    {
        _context = context;
        _queueService = queueService;
        _bookingService = bookingService;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int scheduleId, DateTime journeyDate, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _queueService.JoinAsync(GetUserId(), scheduleId, journeyDate, cancellationToken);
            return RedirectToAction(nameof(Status), new { id = entry.QueueEntryId });
        }
        catch (InvalidOperationException exception)
        {
            TempData["QueueError"] = exception.Message;
            return RedirectToAction("Index", "Home");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Status(int id, CancellationToken cancellationToken)
    {
        var entry = await _context.QueueEntries
            .Include(item => item.Schedule)!.ThenInclude(schedule => schedule!.Train)
            .Include(item => item.Schedule)!.ThenInclude(schedule => schedule!.SourceStation)
            .Include(item => item.Schedule)!.ThenInclude(schedule => schedule!.DestinationStation)
            .Include(item => item.Passenger)
            .Include(item => item.SeatAllocation)
            .Include(item => item.Booking)
            .SingleOrDefaultAsync(item => item.QueueEntryId == id && item.UserId == GetUserId(), cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        return View(new QueueStatusViewModel
        {
            Entry = entry,
            Position = await _queueService.GetPositionAsync(entry.QueueEntryId, cancellationToken),
            DemoVerificationCode = TempData["DemoVerificationCode"] as string
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPassenger(PassengerDetailsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["QueueError"] = "Review the passenger details and try again.";
            return RedirectToAction(nameof(Status), new { id = model.QueueEntryId });
        }

        try
        {
            var passenger = await _bookingService.CreatePassengerAsync(
                GetUserId(),
                model.QueueEntryId,
                model.FullName,
                model.Age,
                model.Gender,
                model.IdentityDocumentLastFour,
                cancellationToken);
            return RedirectToAction(nameof(Status), new { id = model.QueueEntryId });
        }
        catch (InvalidOperationException exception)
        {
            TempData["QueueError"] = exception.Message;
            return RedirectToAction(nameof(Status), new { id = model.QueueEntryId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueVerificationCode(int queueEntryId, int passengerId, CancellationToken cancellationToken)
    {
        try
        {
            TempData["DemoVerificationCode"] = await _bookingService.IssueVerificationCodeAsync(
                GetUserId(), passengerId, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            TempData["QueueError"] = exception.Message;
        }

        return RedirectToAction(nameof(Status), new { id = queueEntryId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPassenger(
        int queueEntryId,
        VerificationCodeViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["QueueError"] = "Enter the six-digit verification code.";
            return RedirectToAction(nameof(Status), new { id = queueEntryId });
        }

        try
        {
            var verified = await _bookingService.VerifyPassengerAsync(
                GetUserId(), model.PassengerId, model.Code, cancellationToken);
            TempData["QueueMessage"] = verified
                ? "Passenger verified successfully."
                : "That verification code is incorrect.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["QueueError"] = exception.Message;
        }

        return RedirectToAction(nameof(Status), new { id = queueEntryId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmBooking(int queueEntryId, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookingService.ConfirmBookingAsync(GetUserId(), queueEntryId, cancellationToken);
            return RedirectToAction(nameof(Status), new { id = queueEntryId });
        }
        catch (InvalidOperationException exception)
        {
            TempData["QueueError"] = exception.Message;
            return RedirectToAction(nameof(Status), new { id = queueEntryId });
        }
    }

    private int GetUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new InvalidOperationException("The current user session is invalid.");
    }
}
