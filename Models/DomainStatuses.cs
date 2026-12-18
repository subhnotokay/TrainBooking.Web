namespace BusBooking.Web.Models;

public static class UserRoles
{
    public const string Customer = "Customer";
    public const string Administrator = "Administrator";
}

public static class QueueStatuses
{
    public const string Waiting = "Waiting";
    public const string Allocated = "Allocated";
    public const string Booked = "Booked";
    public const string Cancelled = "Cancelled";
    public const string Expired = "Expired";
}

public static class BookingStatuses
{
    public const string Confirmed = "Confirmed";
    public const string Cancelled = "Cancelled";
}

public static class VerificationStatuses
{
    public const string Pending = "Pending";
    public const string Verified = "Verified";
}
