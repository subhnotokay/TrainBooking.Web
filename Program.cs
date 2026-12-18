using Microsoft.EntityFrameworkCore;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using BusBooking.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Set the ConnectionStrings__DefaultConnection environment variable before starting the application.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);
            if (!int.TryParse(userIdClaim, out var userId) || string.IsNullOrEmpty(roleClaim))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var isActive = await dbContext.Users.AsNoTracking()
                .AnyAsync(user => user.UserId == userId && user.IsActive && user.Role == roleClaim);
            if (!isActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<QueueService>();
builder.Services.AddScoped<BookingWorkflowService>();

var app = builder.Build();

if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    var email = builder.Configuration["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
    var password = builder.Configuration["BootstrapAdmin:Password"];
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
    {
        throw new InvalidOperationException(
            "Set BootstrapAdmin__Email and a BootstrapAdmin__Password of at least 12 characters to bootstrap the first admin.");
    }

    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (await dbContext.Users.AnyAsync(user => user.Email == email))
    {
        throw new InvalidOperationException("An account already exists for the configured bootstrap email.");
    }

    var administrator = new User
    {
        FullName = "TatkalFair Administrator",
        Email = email,
        Role = UserRoles.Administrator
    };
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    administrator.PasswordHash = passwordHasher.HashPassword(administrator, password);
    dbContext.Users.Add(administrator);
    dbContext.ActivityLogs.Add(new ActivityLog
    {
        ActorEmail = email,
        Action = "AdministratorBootstrapped"
    });
    await dbContext.SaveChangesAsync();
    Console.WriteLine("The administrator account has been created.");
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();