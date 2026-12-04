using System;
using System.Collections.Generic;
using BusBooking.Web.Models; // <--- CRUCIAL: This tells the ViewModel where to find Schedule

namespace BusBooking.Web.ViewModels
{
    public class SearchViewModel
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public List<Schedule> AvailableSchedules { get; set; } = new List<Schedule>();
    }
}