using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using BusBooking.Web.ViewModels;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;

namespace BusBooking.Web.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var stations = await _context.Stations
                .OrderBy(station => station.StationName)
                .Select(station => $"{station.StationName} ({station.StationCode})")
                .ToListAsync(cancellationToken);
            return View(new HomeViewModel
            {
                Stations = stations,
                SearchError = TempData["SearchError"] as string,
                QueueError = TempData["QueueError"] as string
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Search(string from, string to, string date)
        {
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) ||
                !DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var journeyDate) ||
                journeyDate.Date < DateTime.Today)
            {
                TempData["SearchError"] = "Enter two stations and a valid journey date that is today or later.";
                return RedirectToAction(nameof(Index));
            }

            string fromCode = ExtractCode(from).Trim().ToUpperInvariant();
            string toCode = ExtractCode(to).Trim().ToUpperInvariant();
            if (fromCode.Equals(toCode, StringComparison.OrdinalIgnoreCase))
            {
                TempData["SearchError"] = "Source and destination stations cannot be the same.";
                return RedirectToAction(nameof(Index));
            }

            var sourceStation = await _context.Stations.FirstOrDefaultAsync(s => s.StationCode == fromCode);
            var destStation = await _context.Stations.FirstOrDefaultAsync(s => s.StationCode == toCode);

            if (sourceStation == null || destStation == null)
            {
                TempData["SearchError"] = "Select valid stations from the available station list.";
                return RedirectToAction(nameof(Index));
            }

            var schedules = await _context.Schedules
                .Include(s => s.Train)
                .Include(s => s.SourceStation)
                .Include(s => s.DestinationStation)
                .Where(s => s.SourceStationId == sourceStation.StationId 
                         && s.DestinationStationId == destStation.StationId
                         && s.IsActive
                         && s.Train!.IsActive)
                .ToListAsync();

            var dayOfWeek = journeyDate.ToString("ddd", CultureInfo.InvariantCulture);
            schedules = schedules.Where(schedule =>
                    schedule.RunningDays.Equals("Daily", StringComparison.OrdinalIgnoreCase) ||
                    schedule.RunningDays.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                        .Any(day => day.Equals(dayOfWeek, StringComparison.OrdinalIgnoreCase) ||
                            day.Equals(journeyDate.ToString("dddd", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var viewModel = new SearchViewModel
            {
                From = from,
                To = to,
                Date = journeyDate.Date,
                AvailableSchedules = schedules
            };

            return View("SearchResults", viewModel);
        }

        private static string ExtractCode(string stationText)
        {
            var start = stationText.LastIndexOf('(');
            var end = stationText.LastIndexOf(')');
            if (start != -1 && end != -1 && end > start)
                return stationText.Substring(start + 1, end - start - 1);
            
            return stationText;
        }
    }
}