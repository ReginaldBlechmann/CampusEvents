using System.Security.Claims;
using CampusEvents.Controllers;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace CampusEvents.Tests;

public class EventsControllerTests
{
    private static FakeTimeProvider FixedClock()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("CemsFixedUtcMinus4", TimeSpan.FromHours(-4),
            "CEMS fixed UTC-04 test zone", "CEMS fixed UTC-04 test zone"));
        return clock;
    }

    private static EventsController CreateController(
        ApplicationDbContext context,
        TimeProvider clock,
        Dictionary<string, string>? query = null)
    {
        var httpContext = new DefaultHttpContext();
        if (query is not null)
        {
            httpContext.Request.QueryString = QueryString.Create(query);
        }

        return new EventsController(NullLogger<EventsController>.Instance, context, clock, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }

    private static Event MakeEvent(
        string title,
        EventStatus status,
        DateTime start,
        int categoryId,
        string organizerId,
        string location = "Campus Auditorium")
    {
        return new Event
        {
            Title = title,
            Description = "Official campus event description.",
            CategoryId = categoryId,
            Location = location,
            StartDateTime = start,
            EndDateTime = start.AddHours(2),
            Capacity = 50,
            Status = status,
            OrganizerId = organizerId,
            CreatedAt = start.AddDays(-7)
        };
    }

    [Fact]
    public async Task Index_ReturnsOnlyPublishedUpcomingEventsInChronologicalOrder()
    {
        var clock = FixedClock();
        var now = clock.GetLocalNow().DateTime;
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();

        await using (var arrange = database.CreateContext())
        {
            var category = new Category { Name = "Academic" };
            var organizer = new ApplicationUser { Id = "organizer-1", DisplayName = "Faculty Organizer" };
            arrange.Categories.Add(category);
            arrange.Users.Add(organizer);
            await arrange.SaveChangesAsync();

            arrange.Events.AddRange(
                MakeEvent("Later Published", EventStatus.Published, now.AddDays(3), category.Id, organizer.Id),
                MakeEvent("Sooner Published", EventStatus.Published, now.AddDays(1), category.Id, organizer.Id),
                MakeEvent("Draft Event", EventStatus.Draft, now.AddDays(2), category.Id, organizer.Id),
                MakeEvent("Cancelled Event", EventStatus.Cancelled, now.AddDays(2), category.Id, organizer.Id),
                MakeEvent("Past Published", EventStatus.Published, now.AddMinutes(-1), category.Id, organizer.Id));
            await arrange.SaveChangesAsync();
        }

        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock);
        var view = Assert.IsType<ViewResult>(await controller.Index(null, null, null, null));
        var model = Assert.IsType<EventSearchViewModel>(view.Model);

        Assert.Equal(new[] { "Sooner Published", "Later Published" }, model.Events.Select(e => e.Title).ToArray());
    }

    [Fact]
    public async Task Index_FiltersBySearchAndCategory()
    {
        var clock = FixedClock();
        var now = clock.GetLocalNow().DateTime;
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        int academicId;

        await using (var arrange = database.CreateContext())
        {
            var academic = new Category { Name = "Academic" };
            var arts = new Category { Name = "Arts" };
            var organizer = new ApplicationUser { Id = "organizer-2", DisplayName = "Campus Organizer" };
            arrange.Categories.AddRange(academic, arts);
            arrange.Users.Add(organizer);
            await arrange.SaveChangesAsync();
            academicId = academic.Id;

            arrange.Events.AddRange(
                MakeEvent("Robotics Lab", EventStatus.Published, now.AddDays(2), academic.Id, organizer.Id, "North Hall"),
                MakeEvent("Robotics Showcase", EventStatus.Published, now.AddDays(3), arts.Id, organizer.Id, "Gallery"),
                MakeEvent("Poetry Night", EventStatus.Published, now.AddDays(4), academic.Id, organizer.Id, "Robotics Room"));
            await arrange.SaveChangesAsync();
        }

        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock);
        var view = Assert.IsType<ViewResult>(await controller.Index("Robotics", academicId, null, null));
        var model = Assert.IsType<EventSearchViewModel>(view.Model);

        Assert.Equal(new[] { "Robotics Lab", "Poetry Night" }, model.Events.Select(e => e.Title).ToArray());
    }

    [Theory]
    [InlineData(10, 3)]
    [InlineData(25, 2)]
    [InlineData(50, 1)]
    public async Task Index_SupportsAllowedPageSizes(int pageSize, int expectedPages)
    {
        var clock = FixedClock();
        var now = clock.GetLocalNow().DateTime;
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();

        await using (var arrange = database.CreateContext())
        {
            var category = new Category { Name = "Workshops" };
            var organizer = new ApplicationUser { Id = "organizer-3", DisplayName = "Workshop Team" };
            arrange.Categories.Add(category);
            arrange.Users.Add(organizer);
            await arrange.SaveChangesAsync();

            for (var i = 1; i <= 26; i++)
            {
                arrange.Events.Add(MakeEvent($"Workshop {i:D2}", EventStatus.Published, now.AddHours(i), category.Id, organizer.Id));
            }

            await arrange.SaveChangesAsync();
        }

        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock, new Dictionary<string, string> { ["pageSize"] = pageSize.ToString() });
        var view = Assert.IsType<ViewResult>(await controller.Index(null, null, 1, pageSize));
        var model = Assert.IsType<EventSearchViewModel>(view.Model);

        Assert.Equal(pageSize, model.PageSize);
        Assert.Equal(26, model.TotalCount);
        Assert.Equal(expectedPages, model.TotalPages);
        Assert.Equal(Math.Min(pageSize, 26), model.Events.Count);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("15")]
    [InlineData("-5")]
    [InlineData("")]
    public async Task Index_RejectsInvalidSuppliedPageSizeWith400(string rawPageSize)
    {
        var clock = FixedClock();
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock, new Dictionary<string, string> { ["pageSize"] = rawPageSize });
        int? parsed = int.TryParse(rawPageSize, out var value) ? value : null;

        var view = Assert.IsType<ViewResult>(await controller.Index(null, null, 1, parsed));
        Assert.Equal("BadRequest", view.ViewName);
        Assert.Equal(StatusCodes.Status400BadRequest, controller.Response.StatusCode);
    }

    [Fact]
    public async Task Details_PublishedEvent_ProvidesCurrentAvailabilityModel()
    {
        var clock = FixedClock();
        var now = clock.GetLocalNow().DateTime;
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        int publishedId;

        await using (var arrange = database.CreateContext())
        {
            var category = new Category { Name = "Details Capacity" };
            var organizer = new ApplicationUser { Id = "details-capacity-owner", DisplayName = "Events Team" };
            var participant = new ApplicationUser { Id = "details-capacity-participant", DisplayName = "Participant" };
            arrange.Categories.Add(category);
            arrange.Users.AddRange(organizer, participant);
            await arrange.SaveChangesAsync();

            var eventItem = MakeEvent("Capacity Workshop", EventStatus.Published, now.AddDays(5),
                category.Id, organizer.Id);
            eventItem.Capacity = 2;
            arrange.Events.Add(eventItem);
            await arrange.SaveChangesAsync();
            publishedId = eventItem.Id;

            arrange.Registrations.Add(new Registration
            {
                UserId = participant.Id,
                EventId = publishedId,
                CreatedAt = now.AddHours(-1)
            });
            await arrange.SaveChangesAsync();
        }

        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock);
        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        var view = Assert.IsType<ViewResult>(await controller.Details(publishedId));
        var model = Assert.IsType<EventDetailsViewModel>(view.Model);

        Assert.Equal(publishedId, model.EventItem.Id);
        Assert.Equal(EventStatus.Published, model.EventItem.Status);
        Assert.Equal(1, model.CurrentRegistrationCount);
        Assert.Equal(1, model.RemainingCapacity);
        Assert.False(model.IsCurrentUserRegistered);
    }

    [Fact]
    public async Task Details_DraftOrMissing_ReturnsEventNotFoundWith404()
    {
        var clock = FixedClock();
        var now = clock.GetLocalNow().DateTime;
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        int draftId;

        await using (var arrange = database.CreateContext())
        {
            var category = new Category { Name = "Private" };
            var organizer = new ApplicationUser { Id = "organizer-4", DisplayName = "Private Organizer" };
            arrange.Categories.Add(category);
            arrange.Users.Add(organizer);
            await arrange.SaveChangesAsync();

            var draft = MakeEvent("Secret Draft", EventStatus.Draft, now.AddDays(5), category.Id, organizer.Id);
            arrange.Events.Add(draft);
            await arrange.SaveChangesAsync();
            draftId = draft.Id;
        }

        await using var verify = database.CreateContext();
        var controller = CreateController(verify, clock);

        var draftResult = Assert.IsType<ViewResult>(await controller.Details(draftId));
        Assert.Equal("EventNotFound", draftResult.ViewName);
        Assert.Equal(StatusCodes.Status404NotFound, controller.Response.StatusCode);

        var missingResult = Assert.IsType<ViewResult>(await controller.Details(999999));
        Assert.Equal("EventNotFound", missingResult.ViewName);
        Assert.Equal(StatusCodes.Status404NotFound, controller.Response.StatusCode);
    }
}
