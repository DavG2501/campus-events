using System.ComponentModel.DataAnnotations;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using CampusEvents.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cems.Tests;

public class CemsRegressionTests
{
    [Theory]
    [InlineData(1, 2, true)]
    [InlineData(2, 2, false)]
    [InlineData(3, 2, false)]
    public void EventInputModel_ValidatesStartBeforeEnd(int startHour, int endHour, bool valid)
    {
        var model = new EventInputModel
        {
            Title = "Test Event",
            Description = "Description",
            Location = "Auditorium",
            CategoryId = 1,
            Capacity = 10,
            StartDateTime = new DateTime(2027, 1, 1, startHour, 0, 0),
            EndDateTime = new DateTime(2027, 1, 1, endHour, 0, 0)
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(model, new ValidationContext(model), results, true);

        Assert.Equal(valid, isValid);
    }

    [Fact]
    public void EventInputModel_RejectsNonPositiveCapacity()
    {
        var model = new EventInputModel
        {
            Title = "Test",
            Description = "Description",
            Location = "Auditorium",
            CategoryId = 1,
            Capacity = 0,
            StartDateTime = new DateTime(2027, 1, 1, 10, 0, 0),
            EndDateTime = new DateTime(2027, 1, 1, 11, 0, 0)
        };

        var results = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(model, new ValidationContext(model), results, true));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(EventInputModel.Capacity)));
    }

    [Fact]
    public void AccountPostActionsRequireAntiForgeryAndRateLimiting()
    {
        var loginMethod = typeof(AccountController).GetMethod("Login", new[] { typeof(LoginViewModel) });
        var registerMethod = typeof(AccountController).GetMethod("Register", new[] { typeof(RegisterViewModel) });

        Assert.NotNull(loginMethod);
        Assert.NotNull(registerMethod);
        Assert.True(loginMethod!.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), true));
        Assert.True(registerMethod!.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), true));
        Assert.True(loginMethod.IsDefined(typeof(EnableRateLimitingAttribute), true));
        Assert.True(registerMethod.IsDefined(typeof(EnableRateLimitingAttribute), true));
    }

    [Fact]
    public void ProtectedRoutesRequireAuthenticationOrAuthorizedRole()
    {
        var registrationsController = typeof(RegistrationsController);
        var adminController = typeof(AdminController);

        Assert.True(registrationsController.IsDefined(typeof(AuthorizeAttribute), true));
        Assert.True(adminController.IsDefined(typeof(AuthorizeAttribute), true));

        var adminAuthorize = adminController.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RoleNames.Administrator, adminAuthorize.Roles?.Split(',') ?? Array.Empty<string>());
    }

    [Fact]
    public void PostgreSqlSchemaUsesProviderCompatibleCollationAndConstraints()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=CemsTests;Username=test;Password=test")
            .Options;
        using var context = new ApplicationDbContext(options);

        var createScript = context.Database.GenerateCreateScript();

        Assert.DoesNotContain(ApplicationDbContext.CategoryNameCollation, createScript);
        Assert.Contains("\"StartDateTime\" < \"EndDateTime\"", createScript);
        Assert.Contains("\"Capacity\" > 0", createScript);
        Assert.DoesNotContain("[StartDateTime]", createScript);
        Assert.Equal("timestamp without time zone", context.Model.FindEntityType(typeof(Event))!
            .FindProperty(nameof(Event.StartDateTime))!.GetColumnType());
        Assert.Equal("timestamp without time zone", context.Model.FindEntityType(typeof(Event))!
            .FindProperty(nameof(Event.EndDateTime))!.GetColumnType());
        Assert.Equal("timestamp without time zone", context.Model.FindEntityType(typeof(Event))!
            .FindProperty(nameof(Event.CreatedAt))!.GetColumnType());
        Assert.Equal("timestamp without time zone", context.Model.FindEntityType(typeof(Registration))!
            .FindProperty(nameof(Registration.CreatedAt))!.GetColumnType());
    }

    [Fact]
    public async Task DatabaseRejectsDuplicateUserRegistration()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var category = new Category { Name = "Technology" };
        var organizer = new ApplicationUser { Id = "organizer", UserName = "organizer@example.test", DisplayName = "Organizer" };
        var participant = new ApplicationUser { Id = "participant", UserName = "participant@example.test", DisplayName = "Participant" };
        var eventItem = new Event
        {
            Title = "Future Event",
            Description = "Description",
            Location = "Room 1",
            StartDateTime = new DateTime(2027, 1, 1, 10, 0, 0),
            EndDateTime = new DateTime(2027, 1, 1, 11, 0, 0),
            Capacity = 1,
            Status = EventStatus.Published,
            CreatedAt = new DateTime(2026, 1, 1),
            Category = category,
            Organizer = organizer
        };

        context.AddRange(category, organizer, participant, eventItem);
        await context.SaveChangesAsync();

        context.Registrations.Add(new Registration
        {
            UserId = participant.Id,
            EventId = eventItem.Id,
            CreatedAt = new DateTime(2026, 12, 1)
        });
        await context.SaveChangesAsync();

        context.Registrations.Add(new Registration
        {
            UserId = participant.Id,
            EventId = eventItem.Id,
            CreatedAt = new DateTime(2026, 12, 2)
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task PublicQueryReturnsOnlyPublishedUpcomingEvents()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var category = new Category { Name = "Technology" };
        var organizer = new ApplicationUser { Id = "organizer", UserName = "organizer@example.test", DisplayName = "Organizer" };
        context.AddRange(category, organizer);
        await context.SaveChangesAsync();

        context.Events.AddRange(
            CreateEvent(category.Id, organizer.Id, "Future Published", EventStatus.Published, new DateTime(2027, 1, 2)),
            CreateEvent(category.Id, organizer.Id, "Past Published", EventStatus.Published, new DateTime(2025, 1, 2)),
            CreateEvent(category.Id, organizer.Id, "Future Draft", EventStatus.Draft, new DateTime(2027, 1, 3)));
        await context.SaveChangesAsync();

        var now = new DateTime(2026, 12, 8);
        var publicEvents = await context.Events
            .AsNoTracking()
            .Where(item => item.Status == EventStatus.Published && item.StartDateTime > now)
            .ToListAsync();

        var publicEvent = Assert.Single(publicEvents);
        Assert.Equal("Future Published", publicEvent.Title);
    }

    [Fact]
    public async Task DatabaseRejectsZeroCapacity()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var category = new Category { Name = "Technology" };
        var organizer = new ApplicationUser { Id = "organizer", UserName = "organizer@example.test", DisplayName = "Organizer" };
        context.AddRange(category, organizer);
        await context.SaveChangesAsync();

        context.Events.Add(CreateEvent(category.Id, organizer.Id, "Zero Capacity", EventStatus.Draft, new DateTime(2027, 1, 2), capacity: 0));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task ConfiguredAdministratorBootstrapPromotesExistingAccountWithoutChangingPassword()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        connection.CreateCollation(
            ApplicationDbContext.CategoryNameCollation,
            (left, right) => string.Compare(left, right, StringComparison.OrdinalIgnoreCase));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = "admin@example.test",
            Email = "admin@example.test",
            DisplayName = "Administrator"
        };
        var createResult = await userManager.CreateAsync(user, "CampusAdmin123!");
        Assert.True(createResult.Succeeded, string.Join("; ", createResult.Errors.Select(error => error.Description)));

        await IdentitySeedData.EnsureRolesAsync(scope.ServiceProvider);
        var organizerResult = await userManager.AddToRoleAsync(user, RoleNames.Organizer);
        Assert.True(organizerResult.Succeeded, string.Join("; ", organizerResult.Errors.Select(error => error.Description)));

        await IdentitySeedData.PromoteExistingAdministratorAsync(
            scope.ServiceProvider,
            "admin@example.test");

        Assert.True(await userManager.IsInRoleAsync(user, RoleNames.Administrator));
        Assert.True(await userManager.IsInRoleAsync(user, RoleNames.Organizer));
        Assert.True(await userManager.CheckPasswordAsync(user, "CampusAdmin123!"));
    }

    [Fact]
    public async Task ConfiguredAdministratorBootstrapFailsWhenAccountDoesNotExist()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        connection.CreateCollation(
            ApplicationDbContext.CategoryNameCollation,
            (left, right) => string.Compare(left, right, StringComparison.OrdinalIgnoreCase));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            IdentitySeedData.PromoteExistingAdministratorAsync(
                scope.ServiceProvider,
                "missing@example.test"));

        Assert.Contains("no existing account matches", exception.Message);
    }

    private static ApplicationDbContext CreateContext(SqliteConnection connection)
    {
        connection.CreateCollation(
            ApplicationDbContext.CategoryNameCollation,
            (left, right) => string.Compare(left, right, StringComparison.OrdinalIgnoreCase));

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Event CreateEvent(int categoryId, string organizerId, string title, EventStatus status,
        DateTime startDateTime, int capacity = 10)
    {
        return new Event
        {
            Title = title,
            Description = "Description",
            Location = "Room 1",
            StartDateTime = startDateTime,
            EndDateTime = startDateTime.AddHours(1),
            Capacity = capacity,
            Status = status,
            CreatedAt = new DateTime(2026, 12, 1),
            CategoryId = categoryId,
            OrganizerId = organizerId
        };
    }
}
