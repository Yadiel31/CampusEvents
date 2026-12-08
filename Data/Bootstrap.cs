using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

public static class Bootstrap
{
    public static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<CampusDbContext>();
        var options = sp.GetRequiredService<CampusDatabaseState>();
        if (!options.Configured) throw new InvalidOperationException("Set the approved database connection first.");
        var accounts = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Participant", "Organizer", "Administrator" })
            if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new IdentityRole(role)));
        foreach (var name in new[] { "Arts", "Career", "Student Life", "Technology" })
        {
            var normalized = name.ToUpperInvariant();
            if (!await db.Categories.AnyAsync(c => c.NormalizedName == normalized))
                db.Categories.Add(new Category { Name = name, NormalizedName = normalized });
        }
        await db.SaveChangesAsync();
        var email = Environment.GetEnvironmentVariable("CEMS_BOOTSTRAP_ADMIN_EMAIL")?.Trim();
        var password = Environment.GetEnvironmentVariable("CEMS_BOOTSTRAP_ADMIN_PASSWORD");
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password)) return;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException("Provide both bootstrap administrator settings, or neither.");
        if (await accounts.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException("The bootstrap administrator must be a new account.");
        var admin = new ApplicationUser { Email = email, UserName = email };
        Ensure(await accounts.CreateAsync(admin, password));
        var roleResult = await accounts.AddToRoleAsync(admin, "Administrator");
        if (!roleResult.Succeeded)
        {
            await accounts.DeleteAsync(admin);
            Ensure(roleResult);
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("An account setup step failed: " + string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
