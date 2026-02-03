using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Controllers;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.ViewModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RS1_2024_25.Tests.Services;

public class ReservationControllerTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void Insert_When_EndDate_Is_Before_Or_Equal_StartDate_Returns_BadRequest()
    {
        using var context = CreateContext();
        var controller = new ReservationController(context);
        var request = new ReservationInsertVM
        {
            AccountID = 5,
            ApartmentId = 1,
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(1),
            Status = true
        };

        var result = controller.Insert(request);

        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = (BadRequestObjectResult)result;
        badRequest.Value?.ToString().Should().Contain("EndDate must be after StartDate");
    }

    [Fact]
    public void Insert_When_StartDate_Is_In_The_Past_Returns_BadRequest()
    {
        using var context = CreateContext();
        var controller = new ReservationController(context);
        var request = new ReservationInsertVM
        {
            AccountID = 5,
            ApartmentId = 1,
            StartDate = DateTime.Today.AddDays(-1),
            EndDate = DateTime.Today.AddDays(2),
            Status = true
        };

        var result = controller.Insert(request);

        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = (BadRequestObjectResult)result;
        badRequest.Value?.ToString().Should().Contain("past");
    }

    [Fact]
    public void Insert_When_Valid_Request_Returns_Ok_And_Adds_Reservation()
    {
        using var context = CreateContext();
        var controller = new ReservationController(context);
        var request = new ReservationInsertVM
        {
            AccountID = 5,
            ApartmentId = 1,
            StartDate = DateTime.Today.AddDays(10),
            EndDate = DateTime.Today.AddDays(12),
            Status = true
        };

        var result = controller.Insert(request);

        result.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)result;
        okResult.Value.Should().NotBeNull();
        context.Reservations.Count().Should().Be(1);
    }
}
