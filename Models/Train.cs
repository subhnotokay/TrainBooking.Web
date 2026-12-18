namespace BusBooking.Web.Models
{
    public class Train
    {
        public int TrainId { get; set; }
        public string TrainNumber { get; set; } = string.Empty;
        public string TrainName { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
    }
}