using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BusBooking.Web.Data;
using BusBooking.Web.ViewModels;

namespace BusBooking.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Search(string from, string to, string date)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
                return RedirectToAction("Index");

            string fromCode = ExtractCode(from);
            string toCode = ExtractCode(to);

            var sourceStation = await _context.Stations.FirstOrDefaultAsync(s => s.StationCode == fromCode);
            var destStation = await _context.Stations.FirstOrDefaultAsync(s => s.StationCode == toCode);

            if (sourceStation == null || destStation == null)
                return RedirectToAction("Index"); 

            var schedules = await _context.Schedules
                .Include(s => s.Train)
                .Include(s => s.SourceStation)
                .Include(s => s.DestinationStation)
                .Where(s => s.SourceStationId == sourceStation.StationId 
                         && s.DestinationStationId == destStation.StationId)
                .ToListAsync();

            var viewModel = new SearchViewModel
            {
                From = from,
                To = to,
                Date = DateTime.Parse(date),
                AvailableSchedules = schedules
            };

            return View("SearchResults", viewModel);
        }

        private string ExtractCode(string stationText)
        {
            var start = stationText.LastIndexOf('(');
            var end = stationText.LastIndexOf(')');
            if (start != -1 && end != -1 && end > start)
                return stationText.Substring(start + 1, end - start - 1);
            
            return stationText;
        }
    }
}