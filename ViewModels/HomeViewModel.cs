namespace BusBooking.Web.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<string> Stations { get; set; } = Array.Empty<string>();
    public string? SearchError { get; set; }
    public string? QueueError { get; set; }
}
