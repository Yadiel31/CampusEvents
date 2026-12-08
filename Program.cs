using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<EventCatalog>();
var connection = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddSingleton(new CampusDatabaseState(!string.IsNullOrWhiteSpace(connection)));
builder.Services.AddDbContext<CampusDbContext>(options => options.UseSqlServer(connection ??
    "Server=(localdb)\\MSSQLLocalDB;Database=CampusEventsDevelopment;Integrated Security=true;TrustServerCertificate=true"));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<CampusDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.HttpOnly = true;
});
builder.Services.AddScoped<RegistrationService>();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
var app = builder.Build();
if (args.Contains("--bootstrap", StringComparer.Ordinal)) { await Bootstrap.RunAsync(app.Services); return; }
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler(handler => handler.Run(async context => { context.Response.StatusCode = 500; await context.Response.WriteAsync("An unexpected error occurred."); }));
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Events}/{action=Index}/{id?}");
app.Run();

public sealed record CampusDatabaseState(bool Configured);
public partial class Program;

