using System.ComponentModel.DataAnnotations;
using BusBooking.Web.Models;

namespace BusBooking.Web.ViewModels;

public class QueueStatusViewModel
{
    public required QueueEntry Entry { get; set; }
    public int? Position { get; set; }
    public string? DemoVerificationCode { get; set; }
}

public class PassengerDetailsViewModel
{
    public int QueueEntryId { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Range(1, 120)]
    public int Age { get; set; }

    [Required]
    public string Gender { get; set; } = string.Empty;

    [StringLength(4, MinimumLength = 4)]
    [RegularExpression("^[0-9]{4}$", ErrorMessage = "Enter exactly four digits.")]
    public string? IdentityDocumentLastFour { get; set; }
}

public class VerificationCodeViewModel
{
    public int PassengerId { get; set; }

    [Required, RegularExpression("^[0-9]{6}$", ErrorMessage = "Enter the six-digit verification code.")]
    public string Code { get; set; } = string.Empty;
}

public class DemoPaymentViewModel
{
    public int BookingId { get; set; }

    [Required]
    public string Method { get; set; } = string.Empty;

    public bool Succeed { get; set; }
}
