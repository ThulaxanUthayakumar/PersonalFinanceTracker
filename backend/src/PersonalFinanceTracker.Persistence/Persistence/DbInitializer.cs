using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PersonalFinanceTracker.Domain.Entities;
using PersonalFinanceTracker.Domain.Enums;
using PersonalFinanceTracker.Persistence.Identity;

namespace PersonalFinanceTracker.Persistence.Persistence;

public sealed class DbInitializer(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var useEnsureCreated = configuration.GetValue<bool>("Database:UseEnsureCreated");
        if (useEnsureCreated)
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        foreach (var role in new[] { "User", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) logger.LogError("Could not create role {Role}: {Errors}", role, string.Join("; ", result.Errors.Select(x => x.Description)));
            }
        }

        if (!await dbContext.Categories.AnyAsync(x => x.IsSystem, cancellationToken))
        {
            var income = new[] { "Salary", "Freelancing", "Investment", "Bonus", "Gift" };
            var expenses = new[] { "Food", "Shopping", "Fuel", "Bills", "Education", "Entertainment", "Travel", "Healthcare" };
            await dbContext.Categories.AddRangeAsync(income.Select(name => new Category { Name = name, Type = TransactionType.Income, IsSystem = true, Color = "emerald" }), cancellationToken);
            await dbContext.Categories.AddRangeAsync(expenses.Select(name => new Category { Name = name, Type = TransactionType.Expense, IsSystem = true, Color = "rose" }), cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var adminEmail = configuration["SeedAdmin:Email"];
        var adminPassword = configuration["SeedAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var user = await userManager.FindByEmailAsync(adminEmail);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    DisplayName = "Administrator",
                    IsActive = true
                };
                var result = await userManager.CreateAsync(user, adminPassword);
                if (!result.Succeeded)
                {
                    logger.LogError("Could not seed admin: {Errors}", string.Join("; ", result.Errors.Select(x => x.Description)));
                    return;
                }
                await userManager.AddToRolesAsync(user, new[] { "User", "Admin" });
                await dbContext.UserPreferences.AddAsync(new UserPreference { UserId = user.Id }, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
