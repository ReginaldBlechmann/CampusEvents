using Xunit;
using System.Net;
using System.Text.RegularExpressions;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public class Lesson9HardeningTests
{
    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _messages;
        private readonly string? _categoryFilter;

        public CapturingLoggerProvider(List<string> messages, string? categoryFilter = null)
        {
            _messages = messages;
            _categoryFilter = categoryFilter;
        }

        public ILogger CreateLogger(string categoryName)
        {
            if (_categoryFilter is not null &&
                !string.Equals(categoryName, _categoryFilter, StringComparison.Ordinal))
            {
                return NullLoggerInstance.Instance;
            }

            return new CapturingLogger(_messages);
        }

        public void Dispose() { }

        private sealed class CapturingLogger : ILogger
        {
            private readonly List<string> _messages;

            public CapturingLogger(List<string> messages)
            {
                _messages = messages;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var rendered = formatter(state, exception);
                lock (_messages)
                {
                    _messages.Add(rendered);
                }
            }
        }

        private sealed class NullLoggerInstance : ILogger
        {
            public static readonly NullLoggerInstance Instance = new();
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => false;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }
        }
    }

    private sealed class Lesson9TestHost : IAsyncDisposable
    {
        public IsolatedSqlServerDatabase Database { get; }
        public FakeTimeProvider Clock { get; }
        public List<string> HttpLogMessages { get; } = new();
        public List<string> SecurityLogMessages { get; } = new();
        public WebApplicationFactory<Program> Factory { get; }

        private Lesson9TestHost(IsolatedSqlServerDatabase database, FakeTimeProvider clock, int permitLimit, int windowSeconds, string environmentName)
        {
            Database = database;
            Clock = clock;

            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = database.ConnectionString,
                ["RateLimiting:AccountPost:PermitLimit"] = permitLimit.ToString(),
                ["RateLimiting:AccountPost:WindowSeconds"] = windowSeconds.ToString(),
                ["Logging:LogLevel:Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware"] = "Information",
                ["Logging:LogLevel:CampusEvents.Controllers.AdminUsersController"] = "Information",
                ["Logging:LogLevel:CampusEvents.Controllers.AdminController"] = "Information",
                ["Logging:LogLevel:CampusEvents.Controllers.EventsController"] = "Information"
            };

            string solutionRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(environmentName);
                builder.UseContentRoot(Path.Combine(solutionRoot, "src", "CampusEvents"));
                builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
                builder.UseSetting("RateLimiting:AccountPost:PermitLimit", permitLimit.ToString());
                builder.UseSetting("RateLimiting:AccountPost:WindowSeconds", windowSeconds.ToString());

                builder.ConfigureAppConfiguration((_, configBuilder) =>
                {
                    configBuilder.AddInMemoryCollection(settings);
                });

                builder.ConfigureServices(services =>
                {
                    var existingTime = services.SingleOrDefault(d => d.ServiceType == typeof(TimeProvider));
                    if (existingTime is not null)
                    {
                        services.Remove(existingTime);
                    }
                    services.AddSingleton<TimeProvider>(Clock);
                    services.AddSingleton<ILoggerProvider>(_ => new CapturingLoggerProvider(HttpLogMessages, "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware"));
                    services.AddSingleton<ILoggerProvider>(_ => new CapturingLoggerProvider(SecurityLogMessages));
                });
            });
        }

        public static async Task<Lesson9TestHost> CreateAsync(int permitLimit = 2, int windowSeconds = 60, string environmentName = "Development")
        {
            var db = await IsolatedSqlServerDatabase.CreateAsync();
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.FromHours(-4)));
            clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Lesson9UtcMinus4", TimeSpan.FromHours(-4),
                "CEMS Lesson 9 UTC-04", "CEMS Lesson 9 UTC-04"));
            return new Lesson9TestHost(db, clock, permitLimit, windowSeconds, environmentName);
        }

        public HttpClient CreateClient(bool allowAutoRedirect = false)
        {
            return Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = allowAutoRedirect,
                HandleCookies = true,
                BaseAddress = new Uri("https://localhost")
            });
        }

        public async Task SeedRolesAndUsersAsync()
        {
            using var scope = Factory.Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var roleName in new[] { RoleNames.Organizer, RoleNames.Administrator })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            async Task EnsureUser(string email, string displayName, string password, params string[] roles)
            {
                var existing = await userManager.FindByEmailAsync(email);
                if (existing is null)
                {
                    var user = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        DisplayName = displayName
                    };
                    var created = await userManager.CreateAsync(user, password);
                    Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
                    existing = user;
                }

                foreach (var role in roles)
                {
                    if (!await userManager.IsInRoleAsync(existing, role))
                    {
                        await userManager.AddToRoleAsync(existing, role);
                    }
                }
            }

            await EnsureUser("admin.l9@example.edu", "Admin L9", "AdminPass123!", RoleNames.Administrator);
            await EnsureUser("org1.l9@example.edu", "Organizer One", "OrgPass123!", RoleNames.Organizer);
            await EnsureUser("org2.l9@example.edu", "Organizer Two", "OrgPass123!", RoleNames.Organizer);
            await EnsureUser("part.l9@example.edu", "Participant L9", "PartPass123!");
        }

        public async Task<int> SeedEventAsync(string title, string organizerEmail, EventStatus status, DateTime startDateTime, DateTime endDateTime, int capacity = 10)
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.MigrateAsync();

            var organizer = await context.Users.SingleAsync(u => u.Email == organizerEmail);
            var category = await context.Categories.FirstOrDefaultAsync();
            if (category is null)
            {
                category = new Category { Name = "Workshop" };
                context.Categories.Add(category);
                await context.SaveChangesAsync();
            }

            var ev = new Event
            {
                Title = title,
                Description = "Lesson 9 test event description.",
                CategoryId = category.Id,
                Location = "Student Center",
                StartDateTime = startDateTime,
                EndDateTime = endDateTime,
                Capacity = capacity,
                OrganizerId = organizer.Id,
                Status = status,
                CreatedAt = Clock.GetLocalNow().DateTime
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();
            return ev.Id;
        }

        public async ValueTask DisposeAsync()
        {
            Factory.Dispose();
            await Database.DisposeAsync();
        }
    }

    private static string ExtractTokenFromHtml(string html)
    {
        var match = Regex.Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase);
        Assert.True(match.Success, "Could not locate __RequestVerificationToken in HTML.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static async Task<(string Token, string Html)> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        return (ExtractTokenFromHtml(html), html);
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var (token, _) = await GetAntiForgeryTokenAsync(client, "/Account/Login");
        var form = new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = token
        };
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task AccountPostRateLimiter_EnforcesLimitReturns429AndDoesNotCreateUserOnRejectedRegister()
    {
        await using var host = await Lesson9TestHost.CreateAsync(permitLimit: 1, windowSeconds: 1);
        await host.SeedRolesAndUsersAsync();

        var client = host.CreateClient(allowAutoRedirect: false);
        var (loginToken, _) = await GetAntiForgeryTokenAsync(client, "/Account/Login");

        var firstLogin = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "part.l9@example.edu",
            ["Password"] = "WrongPassword123!",
            ["__RequestVerificationToken"] = loginToken
        }));
        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var secondLogin = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "part.l9@example.edu",
            ["Password"] = "WrongPassword123!",
            ["__RequestVerificationToken"] = loginToken
        }));
        Assert.Equal(HttpStatusCode.TooManyRequests, secondLogin.StatusCode);

        var (regToken, _) = await GetAntiForgeryTokenAsync(client, "/Account/Register");
        var rejectedEmail = "rejected.user.l9@example.edu";

        var allowedReg = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DisplayName"] = "First Reg",
            ["Email"] = "first.reg.l9@example.edu",
            ["Password"] = "StrongPass123!",
            ["ConfirmPassword"] = "StrongPass123!",
            ["__RequestVerificationToken"] = regToken
        }));
        Assert.NotEqual(HttpStatusCode.TooManyRequests, allowedReg.StatusCode);

        var rejectedReg = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DisplayName"] = "Rejected Reg",
            ["Email"] = rejectedEmail,
            ["Password"] = "StrongPass123!",
            ["ConfirmPassword"] = "StrongPass123!",
            ["__RequestVerificationToken"] = regToken
        }));
        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedReg.StatusCode);

        using var scope = host.Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await context.Users.AnyAsync(u => u.Email == rejectedEmail));

        await Task.Delay(TimeSpan.FromMilliseconds(1100));
        var replenishedLogin = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "part.l9@example.edu",
            ["Password"] = "PartPass123!",
            ["__RequestVerificationToken"] = loginToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, replenishedLogin.StatusCode);
    }

    [Fact]
    public async Task HttpLoggingAndSecurityEvents_CaptureMetadataAndRedactSensitiveValues()
    {
        await using var host = await Lesson9TestHost.CreateAsync(permitLimit: 1, windowSeconds: 1, environmentName: "Production");
        await host.SeedRolesAndUsersAsync();

        var secretPassword = "SuperSecretTestPassword_998877";
        var leakedRosterEmail = "protected.participant.l9@example.edu";

        var eventId = await host.SeedEventAsync(
            "Roster Privacy Seminar",
            "org1.l9@example.edu",
            EventStatus.Published,
            new DateTime(2026, 10, 5, 14, 0, 0),
            new DateTime(2026, 10, 5, 16, 0, 0),
            capacity: 5);

        using (var scope = host.Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var participant = new ApplicationUser
            {
                UserName = leakedRosterEmail,
                Email = leakedRosterEmail,
                EmailConfirmed = true,
                DisplayName = "Secret Attendee Name"
            };
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await userManager.CreateAsync(participant, "AttendeePass123!");
            context.Registrations.Add(new Registration
            {
                UserId = participant.Id,
                EventId = eventId,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var publicClient = host.CreateClient(allowAutoRedirect: false);
        var getRes = await publicClient.GetAsync("/Events?search=RosterSecretQueryToken");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var (loginToken, _) = await GetAntiForgeryTokenAsync(publicClient, "/Account/Login");
        _ = await publicClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "part.l9@example.edu",
            ["Password"] = secretPassword,
            ["__RequestVerificationToken"] = loginToken
        }));
        var rateLimitedRes = await publicClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "part.l9@example.edu",
            ["Password"] = secretPassword,
            ["__RequestVerificationToken"] = loginToken
        }));
        Assert.Equal(HttpStatusCode.TooManyRequests, rateLimitedRes.StatusCode);

        await Task.Delay(TimeSpan.FromMilliseconds(1100));
        var org2Client = host.CreateClient(allowAutoRedirect: false);
        await SignInAsync(org2Client, "org2.l9@example.edu", "OrgPass123!");
        var deniedRosterRes = await org2Client.GetAsync($"/Events/Registrations/{eventId}");
        Assert.Equal(HttpStatusCode.NotFound, deniedRosterRes.StatusCode);

        await Task.Delay(TimeSpan.FromMilliseconds(1100));
        var adminClient = host.CreateClient(allowAutoRedirect: false);
        await SignInAsync(adminClient, "admin.l9@example.edu", "AdminPass123!");
        var (grantToken, _) = await GetAntiForgeryTokenAsync(adminClient, "/AdminUsers");
        using var lookupScope = host.Factory.Services.CreateScope();
        var lookupContext = lookupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var participantUser = await lookupContext.Users.SingleAsync(u => u.Email == leakedRosterEmail);

        var grantRes = await adminClient.PostAsync("/AdminUsers/GrantOrganizer", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = participantUser.Id,
            ["__RequestVerificationToken"] = grantToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, grantRes.StatusCode);

        Assert.NotEmpty(host.HttpLogMessages);
        var combinedHttpLogs = string.Join(Environment.NewLine, host.HttpLogMessages);
        Assert.Contains("429", combinedHttpLogs);
        Assert.DoesNotContain(secretPassword, combinedHttpLogs);
        Assert.DoesNotContain(loginToken, combinedHttpLogs);
        Assert.DoesNotContain("RosterSecretQueryToken", combinedHttpLogs);
        Assert.DoesNotContain(leakedRosterEmail, combinedHttpLogs);

        var combinedSecurityLogs = string.Join(Environment.NewLine, host.SecurityLogMessages);
        Assert.Contains("ForeignRosterRead", combinedSecurityLogs);
        Assert.Contains("OrganizerGrant", combinedSecurityLogs);
        Assert.DoesNotContain(secretPassword, combinedSecurityLogs);
        Assert.DoesNotContain(leakedRosterEmail, combinedSecurityLogs);
    }

    [Fact]
    public async Task OrderedWrites_EditMoveStartToPastBlocksSubsequentPublishAndCancel()
    {
        await using var host = await Lesson9TestHost.CreateAsync();
        await host.SeedRolesAndUsersAsync();

        var draftEventId = await host.SeedEventAsync(
            "Draft Concurrency Event",
            "org1.l9@example.edu",
            EventStatus.Draft,
            new DateTime(2026, 10, 10, 10, 0, 0),
            new DateTime(2026, 10, 10, 12, 0, 0));

        var publishedEventId = await host.SeedEventAsync(
            "Published Concurrency Event",
            "org1.l9@example.edu",
            EventStatus.Published,
            new DateTime(2026, 10, 10, 14, 0, 0),
            new DateTime(2026, 10, 10, 16, 0, 0));

        var orgClient = host.CreateClient(allowAutoRedirect: false);
        await SignInAsync(orgClient, "org1.l9@example.edu", "OrgPass123!");

        var (editDraftToken, _) = await GetAntiForgeryTokenAsync(orgClient, $"/Events/Edit/{draftEventId}");
        var editDraftRes = await orgClient.PostAsync($"/Events/Edit/{draftEventId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Title"] = "Draft Concurrency Event",
            ["Description"] = "Moved to past.",
            ["CategoryId"] = "1",
            ["Location"] = "Student Center",
            ["StartDateTime"] = "2026-09-30T09:00",
            ["EndDateTime"] = "2026-09-30T11:00",
            ["Capacity"] = "10",
            ["__RequestVerificationToken"] = editDraftToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, editDraftRes.StatusCode);

        var (_, manageHtml) = await GetAntiForgeryTokenAsync(orgClient, "/Events/Manage");
        var manageToken = ExtractTokenFromHtml(manageHtml);
        var publishRes = await orgClient.PostAsync($"/Events/Publish/{draftEventId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = manageToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, publishRes.StatusCode);

        var (editPubToken, _) = await GetAntiForgeryTokenAsync(orgClient, $"/Events/Edit/{publishedEventId}");
        await orgClient.PostAsync($"/Events/Edit/{publishedEventId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Title"] = "Published Concurrency Event",
            ["Description"] = "Moved to past.",
            ["CategoryId"] = "1",
            ["Location"] = "Student Center",
            ["StartDateTime"] = "2026-09-30T13:00",
            ["EndDateTime"] = "2026-09-30T15:00",
            ["Capacity"] = "10",
            ["__RequestVerificationToken"] = editPubToken
        }));

        var cancelRes = await orgClient.PostAsync($"/Events/Cancel/{publishedEventId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = manageToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, cancelRes.StatusCode);

        using var scope = host.Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var draftRow = await context.Events.AsNoTracking().SingleAsync(e => e.Id == draftEventId);
        var pubRow = await context.Events.AsNoTracking().SingleAsync(e => e.Id == publishedEventId);
        Assert.Equal(EventStatus.Draft, draftRow.Status);
        Assert.Equal(EventStatus.Published, pubRow.Status);
    }

    [Fact]
    public async Task OrderedWrites_RegistrationCancellationRespectsUpdatedEventStartTime()
    {
        await using var host = await Lesson9TestHost.CreateAsync();
        await host.SeedRolesAndUsersAsync();

        var eventId = await host.SeedEventAsync(
            "Cancellation Cutoff Event",
            "org1.l9@example.edu",
            EventStatus.Published,
            new DateTime(2026, 10, 10, 10, 0, 0),
            new DateTime(2026, 10, 10, 12, 0, 0));

        int registrationId;
        using (var scope = host.Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var participant = await context.Users.SingleAsync(u => u.Email == "part.l9@example.edu");
            var reg = new Registration
            {
                UserId = participant.Id,
                EventId = eventId,
                CreatedAt = DateTime.UtcNow
            };
            context.Registrations.Add(reg);
            await context.SaveChangesAsync();
            registrationId = reg.Id;
        }

        var orgClient = host.CreateClient(allowAutoRedirect: false);
        await SignInAsync(orgClient, "org1.l9@example.edu", "OrgPass123!");
        var (editToken, _) = await GetAntiForgeryTokenAsync(orgClient, $"/Events/Edit/{eventId}");
        await orgClient.PostAsync($"/Events/Edit/{eventId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Title"] = "Cancellation Cutoff Event",
            ["Description"] = "Started earlier.",
            ["CategoryId"] = "1",
            ["Location"] = "Student Center",
            ["StartDateTime"] = "2026-09-30T08:00",
            ["EndDateTime"] = "2026-09-30T10:00",
            ["Capacity"] = "10",
            ["__RequestVerificationToken"] = editToken
        }));

        var partClient = host.CreateClient(allowAutoRedirect: false);
        await SignInAsync(partClient, "part.l9@example.edu", "PartPass123!");
        var (mineToken, _) = await GetAntiForgeryTokenAsync(partClient, "/Registrations/Mine");
        var cancelRes = await partClient.PostAsync($"/Registrations/Cancel/{registrationId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = mineToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, cancelRes.StatusCode);

        using var verifyScope = host.Factory.Services.CreateScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await verifyContext.Registrations.AnyAsync(r => r.Id == registrationId));
    }
}
