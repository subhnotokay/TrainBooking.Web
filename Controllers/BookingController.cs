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
public class BookingController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly BookingWorkflowService _bookingService;

    public BookingController(ApplicationDbContext context, BookingWorkflowService bookingService)
    {
        _context = context;
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<IActionResult> History(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(booking => booking.QueueEntry)!.ThenInclude(entry => entry!.Schedule)!.ThenInclude(schedule => schedule!.Train)
            .Include(booking => booking.Passenger)
            .Include(booking => booking.Payments)
            .Where(booking => booking.UserId == userId)
            .OrderByDescending(booking => booking.CreatedAt)
            .ToListAsync(cancellationToken);
        return View(bookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(DemoPaymentViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["PaymentError"] = "Select a payment method.";
            return RedirectToAction(nameof(History));
        }

        try
        {
            var payment = await _bookingService.ProcessDemoPaymentAsync(
                GetUserId(), model.BookingId, model.Method, model.Succeed, cancellationToken);
            TempData["PaymentMessage"] = payment.Result == "Succeeded"
                ? "Demo payment succeeded. No real payment was processed."
                : "Demo payment failed. The booking remains unpaid.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["PaymentError"] = exception.Message;
        }

        return RedirectToAction(nameof(History));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _bookingService.CancelBookingAsync(GetUserId(), id, cancellationToken);
            TempData["PaymentMessage"] = "Booking cancelled.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["PaymentError"] = exception.Message;
        }

        return RedirectToAction(nameof(History));
    }

    private int GetUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new InvalidOperationException("The current user session is invalid.");
    }
}