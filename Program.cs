using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpLogging;
using Npgsql.EntityFrameworkCore.PostgreSQL;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString =
    builder.Configuration["NEON_CONNECTION_STRING"]
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "No Neon or SQL Server connection string was configured.");

var isNeon = !string.IsNullOrWhiteSpace(builder.Configuration["NEON_CONNECTION_STRING"])
    || builder.Configuration["DatabaseProvider"]?.Equals("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

if (isNeon)
{
    connectionString = connectionString.Trim().Trim('"', '\'');
    if (connectionString.StartsWith("psql ", StringComparison.OrdinalIgnoreCase))
    {
        connectionString = connectionString["psql ".Length..].Trim().Trim('"', '\'');
    }
    if (connectionString.StartsWith("jdbc:", StringComparison.OrdinalIgnoreCase))
    {
        connectionString = connectionString["jdbc:".Length..];
    }

    if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
    {
        connectionString = "postgresql://" + connectionString["postgres://".Length..];
    }

    if (connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        var uri = new Uri(connectionString);
        var userInfo = Uri.UnescapeDataString(uri.UserInfo).Split(':', 2);
        var builderPostgres = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.Trim('/'),
            Username = userInfo.First(),
            Password = userInfo.Length > 1 ? userInfo[1] : string.Empty,
            SslMode = Npgsql.SslMode.Require
        };
        connectionString = builderPostgres.ConnectionString;
    }
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (isNeon)
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<RegistrationService>();

// --- Lesson 9: Rate Limiting ---
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account-post", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"{context.Request.Path.Value?.ToLowerInvariant()}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers["Retry-After"] = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }
        await context.HttpContext.Response.WriteAsync("Too many attempts. Please try again later.", cancellationToken);
    };
});

// --- Lesson 9: HTTP Logging ---
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        HttpLoggingFields.RequestMethod |
        HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode |
        HttpLoggingFields.Duration;
    options.CombineLogs = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseHttpLogging();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (!string.IsNullOrWhiteSpace(builder.Configuration["NEON_CONNECTION_STRING"]))
{
    using var neonScope = app.Services.CreateScope();
    var neonContext = neonScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await neonContext.Database.EnsureCreatedAsync();
    await neonContext.Database.ExecuteSqlRawAsync(
        """
        DO $$
        DECLARE
            date_column record;
        BEGIN
            FOR date_column IN
                SELECT table_name, column_name
                FROM information_schema.columns
                WHERE table_schema = current_schema()
                  AND data_type = 'timestamp with time zone'
                  AND (
                      (table_name = 'Events' AND column_name IN ('StartDateTime', 'EndDateTime', 'CreatedAt'))
                      OR (table_name = 'Registrations' AND column_name = 'CreatedAt')
                  )
            LOOP
                EXECUTE format(
                    'ALTER TABLE %I.%I ALTER COLUMN %I TYPE timestamp without time zone USING %I AT TIME ZONE %L',
                    current_schema(),
                    date_column.table_name,
                    date_column.column_name,
                    date_column.column_name,
                    'America/Puerto_Rico');
            END LOOP;
        END
        $$;
        """);
    await neonContext.Database.ExecuteSqlRawAsync(
        """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Categories_Name_CaseInsensitive" ON "Categories" (LOWER("Name"));""");
}

if (!app.Environment.IsDevelopment())
{
    using var roleScope = app.Services.CreateScope();
    await IdentitySeedData.EnsureRolesAsync(roleScope.ServiceProvider);
}

var bootstrapAdministratorEmail = builder.Configuration["BootstrapAdmin:Email"];
if (app.Environment.IsProduction() && !string.IsNullOrWhiteSpace(bootstrapAdministratorEmail))
{
    using var bootstrapScope = app.Services.CreateScope();
    await IdentitySeedData.PromoteExistingAdministratorAsync(
        bootstrapScope.ServiceProvider,
        bootstrapAdministratorEmail);
}

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();

    await DbInitializer.SeedAsync(context);
    await IdentitySeedData.SeedAsync(services, builder.Configuration);
}

app.Run();