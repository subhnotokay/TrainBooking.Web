using BusBooking.Web.Models;

namespace BusBooking.Web.ViewModels
{
    public class SearchViewModel
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string? ErrorMessage { get; set; }
        public List<Schedule> AvailableSchedules { get; set; } = new List<Schedule>();
    }
}