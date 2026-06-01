using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TruckVisitApi.Controllers;
using TruckVisitApi.Data;
using TruckVisitApi.Models;
using Xunit;

namespace TruckVisitApi.Tests;

public class VisitTests
{
    // Below is a template that is used in multiple tests
    private static TruckVisit CreateVisit(string plate = "KN20CXE") =>
        new(
            Guid.NewGuid(),
            plate,
            new Driver("Elliot", "Hoggard"),
            [new Activity(ActivityType.Collection, "DFDS12345")],
            "system"
        );

    // Isolates tests by creating a new in-memory database
    private static DbContextOptions<AppDbContext> InMemoryOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    // Checks a new visit is created as PreRegistered
    [Fact]
    public void NewVisit_ShouldDefaultToPreRegistered()
    {
        Assert.Equal(VisitStatus.PreRegistered, CreateVisit().Status);
    }

    // Checks license plate is capitalized and spaces are removed
    [Theory]
    [InlineData("kn20cxe", "KN20CXE")]
    [InlineData("KN 20 CXE", "KN20CXE")]
    public void LicensePlate_ShouldBeNormalised(string input, string expected)
    {
        Assert.Equal(expected, CreateVisit(input).TruckLicensePlate);
    }

    // Checks unit number is capitalized and spaces are removed
    [Theory]
    [InlineData("dfds 12345", "DFDS12345")]
    [InlineData("DFDS 12345", "DFDS12345")]
    public void UnitNumber_ShouldBeNormalised(string input, string expected)
    {
        Assert.Equal(expected, new Activity(ActivityType.Delivery, input).UnitNumber);
    }

    // Checks status can update to the next logical step
    [Fact]
    public void UpdateStatus_ShouldAdvanceToNextStatus()
    {
        var visit = CreateVisit();

        visit.UpdateStatus(VisitStatus.AtGate, "operator");

        Assert.Equal(VisitStatus.AtGate, visit.Status);
    }

    // Checks status can move back one stage if needed
    [Fact]
    public void UpdateStatus_ShouldMoveBackOneStage()
    {
        var visit = CreateVisit();

        visit.UpdateStatus(VisitStatus.AtGate, "operator");
        visit.UpdateStatus(VisitStatus.PreRegistered, "operator");

        Assert.Equal(VisitStatus.PreRegistered, visit.Status);
    }

    // Checks status cannot skip stages
    [Theory]
    [InlineData(VisitStatus.OnSite)]
    [InlineData(VisitStatus.Completed)]
    public void UpdateStatus_ShouldNotBeAbleToSkipStages(VisitStatus invalid)
    {
        Assert.Throws<InvalidOperationException>(() =>
            CreateVisit().UpdateStatus(invalid, "operator"));
    }

    // Checks UpdatedBy is changed when the status changes
    [Fact]
    public void UpdateStatus_ShouldUpdateUpdatedBy()
    {
        var visit = CreateVisit();

        visit.UpdateStatus(VisitStatus.AtGate, "gate-operator");

        Assert.Equal("gate-operator", visit.UpdatedBy);
    }

    // Checks a visit cannot be created without any activities
    [Fact]
    public void NewVisit_ShouldRequireAtLeastOneActivity()
    {
        Assert.Throws<ArgumentException>(() =>
            new TruckVisit(
                Guid.NewGuid(),
                "KN20CXE",
                new Driver("Elliot", "Hoggard"),
                [],
                "system"));
    }

    // NSubstitute is used to verify the controller saves the new visit to the database
    [Fact]
    public async Task Create_ShouldCallSaveChangesAsync()
    {
        var db = Substitute.ForPartsOf<AppDbContext>(InMemoryOptions());
        var controller = new VisitsController(db);

        await controller.Create(
            new CreateVisitRequest(
                "KN20CXE",
                new DriverRequest("Elliot", "Hoggard"),
                [new ActivityRequest("Delivery", "DFDS12345")],
                "system"),
            CancellationToken.None);

        await db.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // NSubstitute is used to verify the controller saves the status update to the database
    [Fact]
    public async Task UpdateStatus_ShouldCallSaveChangesAsync()
    {
        var options = InMemoryOptions();
        var visit = CreateVisit();

        await using (var seed = new AppDbContext(options))
        {
            seed.Visits.Add(visit);
            await seed.SaveChangesAsync();
        }

        var db = Substitute.ForPartsOf<AppDbContext>(options);
        var controller = new VisitsController(db);

        await controller.UpdateStatus(
            visit.Id,
            new UpdateStatusRequest("AtGate", "operator"),
            CancellationToken.None);

        await db.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}