namespace BusBooking.Web.Models
{
    public class Schedule
    {
        public int ScheduleId { get; set; }
        public int TrainId { get; set; }
        public Train? Train { get; set; }

        public int SourceStationId { get; set; }
        public Station? SourceStation { get; set; }

        public int DestinationStationId { get; set; }
        public Station? DestinationStation { get; set; }

        public TimeSpan DepartureTime { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public decimal BaseFare { get; set; }
        public string RunningDays { get; set; } = "Daily";
        public bool IsActive { get; set; } = true;

        public ICollection<QueueEntry> QueueEntries { get; set; } = new List<QueueEntry>();
    }
}