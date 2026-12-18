using System.Security.Cryptography;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Web.Services;

public class BookingWorkflowService
{
    private const int MaximumVerificationAttempts = 5;
    private readonly ApplicationDbContext _context;

    public BookingWorkflowService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Passenger> CreatePassengerAsync(
        int userId,
        int queueEntryId,
        string fullName,
        int age,
        string gender,
        string? identityDocumentLastFour,
        CancellationToken cancellationToken = default)
    {
        var entry = await _context.QueueEntries
            .Include(item => item.Passenger)
            .Include(item => item.SeatAllocation)
            .SingleOrDefaultAsync(item => item.QueueEntryId == queueEntryId && item.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Queue entry was not found.");
        if (entry.Status != QueueStatuses.Allocated || entry.SeatAllocation is not { IsActive: true } || entry.Passenger is not null)
        {
            throw new InvalidOperationException("Passenger details can only be submitted once a seat has been allocated.");
        }

        var passenger = new Passenger
        {
            UserId = userId,
            QueueEntryId = queueEntryId,
            FullName = fullName.Trim(),
            Age = age,
            Gender = gender,
            IdentityDocumentLastFour = string.IsNullOrWhiteSpace(identityDocumentLastFour)
                ? null
                : identityDocumentLastFour.Trim()
        };
        _context.Passengers.Add(passenger);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "PassengerDetailsSubmitted",
            Details = $"Queue entry {queueEntryId}."
        });
        await _context.SaveChangesAsync(cancellationToken);
        return passenger;
    }

    public async Task<string> IssueVerificationCodeAsync(
        int userId,
        int passengerId,
        CancellationToken cancellationToken = default)
    {
        var passenger = await _context.Passengers.SingleOrDefaultAsync(
            item => item.PassengerId == passengerId && item.UserId == userId,
            cancellationToken) ?? throw new InvalidOperationException("Passenger was not found.");
        if (await _context.VerificationAttempts.AnyAsync(
            attempt => attempt.PassengerId == passengerId && attempt.CreatedAt >= DateTime.UtcNow.AddMinutes(-1),
            cancellationToken))
        {
            throw new InvalidOperationException("Wait one minute before requesting another verification code.");
        }

        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
        _context.VerificationAttempts.Add(new VerificationAttempt
        {
            PassengerId = passengerId,
            CodeHash = HashCode(code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "PassengerVerificationCodeIssued",
            Details = $"Passenger {passengerId}; demo verification code expires in 10 minutes."
        });
        await _context.SaveChangesAsync(cancellationToken);
        return code;
    }

    public async Task<bool> VerifyPassengerAsync(
        int userId,
        int passengerId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var passenger = await _context.Passengers
            .Include(item => item.VerificationAttempts)
            .SingleOrDefaultAsync(item => item.PassengerId == passengerId && item.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Passenger was not found.");

        var attempt = passenger.VerificationAttempts
            .Where(item => item.VerifiedAt is null && item.ExpiresAt >= DateTime.UtcNow)
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefault();
        if (attempt is null || attempt.FailedAttempts >= MaximumVerificationAttempts)
        {
            throw new InvalidOperationException("Request a new verification code before trying again.");
        }

        if (!VerifyCodeHash(code.Trim(), attempt.CodeHash))
        {
            attempt.FailedAttempts++;
            _context.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Action = "PassengerVerificationFailed",
                Details = $"Passenger {passengerId}; failed attempt {attempt.FailedAttempts}."
            });
            if (attempt.FailedAttempts == 3)
            {
                _context.SuspiciousActivities.Add(new SuspiciousActivity
                {
                    UserId = userId,
                    RuleId = "VERIFY_FAILURES",
                    Description = $"Three failed verification code attempts for passenger {passengerId}."
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            return false;
        }

        attempt.VerifiedAt = DateTime.UtcNow;
        passenger.VerificationStatus = VerificationStatuses.Verified;
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "PassengerVerified",
            Details = $"Passenger {passengerId}."
        });
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Booking> ConfirmBookingAsync(
        int userId,
        int queueEntryId,
        CancellationToken cancellationToken = default)
    {
        var existingBooking = await _context.Bookings
            .SingleOrDefaultAsync(item => item.QueueEntryId == queueEntryId && item.UserId == userId, cancellationToken);
        if (existingBooking is not null)
        {
            return existingBooking;
        }

        var entry = await _context.QueueEntries
            .Include(item => item.Schedule)
            .Include(item => item.SeatAllocation)
            .Include(item => item.Passenger)
            .SingleOrDefaultAsync(item => item.QueueEntryId == queueEntryId && item.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Queue entry was not found.");
        if (entry.Status != QueueStatuses.Allocated ||
            entry.SeatAllocation is not { IsActive: true } ||
            entry.Passenger?.VerificationStatus != VerificationStatuses.Verified)
        {
            throw new InvalidOperationException("An allocated seat and verified passenger are required to confirm a booking.");
        }

        var booking = new Booking
        {
            Pnr = await GeneratePnrAsync(cancellationToken),
            UserId = userId,
            QueueEntryId = queueEntryId,
            PassengerId = entry.Passenger.PassengerId,
            Fare = entry.Schedule!.BaseFare,
            Status = BookingStatuses.Confirmed
        };
        entry.Status = QueueStatuses.Booked;
        _context.Bookings.Add(booking);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "BookingConfirmed",
            Details = $"PNR {booking.Pnr}; queue entry {queueEntryId}."
        });
        await _context.SaveChangesAsync(cancellationToken);
        return booking;
    }

    public async Task<Payment> ProcessDemoPaymentAsync(
        int userId,
        int bookingId,
        string method,
        bool succeed,
        CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings.SingleOrDefaultAsync(
            item => item.BookingId == bookingId && item.UserId == userId,
            cancellationToken) ?? throw new InvalidOperationException("Booking was not found.");
        if (booking.Status != BookingStatuses.Confirmed)
        {
            throw new InvalidOperationException("Payment is only available for confirmed bookings.");
        }
        if (booking.PaymentStatus == "Paid")
        {
            throw new InvalidOperationException("This booking has already been paid.");
        }

        var allowedMethods = new[] { "UPI", "Debit/Credit Card", "Net Banking" };
        if (!allowedMethods.Contains(method, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Select a supported demo payment method.");
        }

        var payment = new Payment
        {
            BookingId = bookingId,
            Amount = booking.Fare,
            Method = method,
            Result = succeed ? "Succeeded" : "Failed",
            DemoReference = $"DEMO-{Convert.ToHexString(RandomNumberGenerator.GetBytes(6))}"
        };
        if (succeed)
        {
            booking.PaymentStatus = "Paid";
        }

        _context.Payments.Add(payment);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = succeed ? "DemoPaymentSucceeded" : "DemoPaymentFailed",
            Details = $"Booking {bookingId}; method {method}; amount {booking.Fare:0.00}."
        });
        await _context.SaveChangesAsync(cancellationToken);
        return payment;
    }

    public async Task CancelBookingAsync(
        int userId,
        int bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings
            .Include(item => item.QueueEntry)
            .SingleOrDefaultAsync(item => item.BookingId == bookingId && item.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Booking was not found.");
        if (booking.Status != BookingStatuses.Confirmed || booking.QueueEntry!.JourneyDate <= DateTime.Today)
        {
            throw new InvalidOperationException("This booking can no longer be cancelled.");
        }

        booking.Status = BookingStatuses.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;
        booking.QueueEntry.Status = QueueStatuses.Cancelled;
        var seat = await _context.SeatAllocations.SingleOrDefaultAsync(
            item => item.QueueEntryId == booking.QueueEntryId && item.IsActive,
            cancellationToken);
        if (seat is not null)
        {
            seat.IsActive = false;
        }

        if (booking.PaymentStatus == "Paid")
        {
            booking.PaymentStatus = "Refunded (demo)";
            _context.Payments.Add(new Payment
            {
                BookingId = bookingId,
                Amount = booking.Fare,
                Method = "Demo refund",
                Result = "Refunded"
            });
        }

        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = "BookingCancelled",
            Details = $"Booking {bookingId}; PNR {booking.Pnr}."
        });
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> GeneratePnrAsync(CancellationToken cancellationToken)
    {
        const string characters = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = new string(Enumerable.Range(0, 10)
                .Select(_ => characters[RandomNumberGenerator.GetInt32(characters.Length)])
                .ToArray());
            if (!await _context.Bookings.AnyAsync(booking => booking.Pnr == candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Unable to generate a unique PNR. Please retry.");
    }

    private static string HashCode(string value)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var derivedKey = Rfc2898DeriveBytes.Pbkdf2(value, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(derivedKey)}";
    }

    private static bool VerifyCodeHash(string code, string storedValue)
    {
        var parts = storedValue.Split('.', 2);
        if (parts.Length != 2)
        {
            throw new InvalidOperationException("Stored verification data is invalid.");
        }

        var salt = Convert.FromBase64String(parts[0]);
        var expectedHash = Convert.FromBase64String(parts[1]);
        var suppliedHash = Rfc2898DeriveBytes.Pbkdf2(code, salt, 100_000, HashAlgorithmName.SHA256, expectedHash.Length);
        return CryptographicOperations.FixedTimeEquals(suppliedHash, expectedHash);
    }
}
