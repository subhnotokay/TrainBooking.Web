using Microsoft.EntityFrameworkCore;
using BusBooking.Web.Models;

namespace BusBooking.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Station> Stations { get; set; }
        public DbSet<Train> Trains { get; set; }
        public DbSet<Schedule> Schedules { get; set; }
    }
}