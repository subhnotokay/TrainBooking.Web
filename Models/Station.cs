namespace BusBooking.Web.Models
{
    public class Station
    {
        public int StationId { get; set; }
        public string StationCode { get; set; } = string.Empty;
        public string StationName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;

        public ICollection<Schedule> SourceSchedules { get; set; } = new List<Schedule>();
        public ICollection<Schedule> DestinationSchedules { get; set; } = new List<Schedule>();
    }
}