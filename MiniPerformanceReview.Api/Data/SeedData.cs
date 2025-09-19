using MiniPerformanceReview.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MiniPerformanceReview.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        // Ensure database is created/migrated
        await db.Database.MigrateAsync();

        // Seed roles
        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(
                new Role { RoleName = "Admin" },
                new Role { RoleName = "HR" },
                new Role { RoleName = "Manager" },
                new Role { RoleName = "Employee" }
            );
            await db.SaveChangesAsync();
        }

        // Get Admin role id
        var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == "Admin");

        // Seed default admin user if not exists
        if (adminRole != null && !await db.Users.AnyAsync(u => u.RoleId == adminRole.RoleId))
        {
            var adminUser = new User
            {
                FullName = "System Administrator",
                Email = "admin@mprdashboard.com",
                RoleId = adminRole.RoleId,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"), // default password
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(adminUser);
            await db.SaveChangesAsync();
        }
    }
}
