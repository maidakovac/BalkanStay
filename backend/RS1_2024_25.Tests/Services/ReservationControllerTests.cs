using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Controllers;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.DataTransferObjects;
using RS1_2024_25.API.Helper;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;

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

    private static ReservationController CreateController(ApplicationDbContext context, Account account)
    {
        var tokenValue = $"token-{account.AccountID}";
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["my-auth-token"] = tokenValue;

        context.MyAuthenticationTokens.Add(new MyAuthenticationToken
        {
            Value = tokenValue,
            IpAddress = "127.0.0.1",
            RecordedAt = DateTime.UtcNow,
            AccountId = account.AccountID,
            Account = account
        });
        context.SaveChanges();

        var authService = new MyAuthService(
            context,
            new HttpContextAccessor { HttpContext = httpContext },
            new MyTokenGenerator());

        var cacheInvalidationService = new ApartmentCacheInvalidationService(new RedisCacheService(new MemoryDistributedCache(new Microsoft.Extensions.Options.OptionsWrapper<MemoryDistributedCacheOptions>(new MemoryDistributedCacheOptions())), new Microsoft.Extensions.Logging.Abstractions.NullLogger<RedisCacheService>()));

        return new ReservationController(context, authService, cacheInvalidationService);
    }

    private static User CreateUser(int accountId)
    {
        return new User
        {
            AccountID = accountId,
            Username = $"user{accountId}",
            Email = $"user{accountId}@example.com",
            Password = "hashed",
            FirstName = "Test",
            LastName = "User",
            CreatedAt = DateTime.UtcNow,
            UserImages = new List<UserImage>()
        };
    }

    private static Apartment CreateApartment(int apartmentId)
    {
        return new Apartment
        {
            ApartmentId = apartmentId,
            Name = $"Apartment {apartmentId}",
            Description = "Desc",
            Adress = "Address",
            PricePerNight = 100,
            Reservations = new List<Reservation>(),
            ApartmentImages = new List<ApartmentImage>(),
            ApartmentRules = new List<ApartmentRule>(),
            ApartmentAmenities = new List<ApartmentAmenity>(),
            ApartmentToiletries = new List<ApartmentToiletry>()
        };
    }

    [Fact]
    public void Get_Returns_Only_Reservations_For_Authenticated_User()
    {
        using var context = CreateContext();
        var authenticatedUser = CreateUser(1001);
        var otherUser = CreateUser(1002);
        var apartment = CreateApartment(2001);

        context.Users.AddRange(authenticatedUser, otherUser);
        context.Apartments.Add(apartment);
        context.Reservations.AddRange(
            new Reservation
            {
                ReservationID = 3001,
                AccountID = authenticatedUser.AccountID,
                Account = authenticatedUser,
                ApartmentId = apartment.ApartmentId,
                Apartment = apartment,
                StartDate = DateTime.Today.AddDays(5),
                EndDate = DateTime.Today.AddDays(7),
                Status = true
            },
            new Reservation
            {
                ReservationID = 3002,
                AccountID = otherUser.AccountID,
                Account = otherUser,
                ApartmentId = apartment.ApartmentId,
                Apartment = apartment,
                StartDate = DateTime.Today.AddDays(8),
                EndDate = DateTime.Today.AddDays(10),
                Status = true
            });
        context.SaveChanges();

        var controller = CreateController(context, authenticatedUser);

        var result = controller.Get();

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var reservations = okResult.Value.Should().BeAssignableTo<List<ReservationDTO>>().Subject;
        reservations.Should().HaveCount(1);
        reservations.Single().AccountID.Should().Be(authenticatedUser.AccountID);
    }

    [Fact]
    public async Task Insert_When_EndDate_Is_Before_Or_Equal_StartDate_Returns_BadRequest()
    {
        using var context = CreateContext();
        var authenticatedUser = CreateUser(1001);
        var apartment = CreateApartment(2001);
        context.Users.Add(authenticatedUser);
        context.Apartments.Add(apartment);
        context.SaveChanges();

        var controller = CreateController(context, authenticatedUser);
        var request = new ReservationInsertVM
        {
            AccountID = 9999,
            ApartmentId = apartment.ApartmentId,
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(1),
            Status = true
        };

        var result = await controller.Insert(request);

        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = (BadRequestObjectResult)result;
        badRequest.Value?.ToString().Should().Contain("EndDate must be after StartDate");
    }

    [Fact]
    public async Task Insert_When_StartDate_Is_In_The_Past_Returns_BadRequest()
    {
        using var context = CreateContext();
        var authenticatedUser = CreateUser(1001);
        var apartment = CreateApartment(2001);
        context.Users.Add(authenticatedUser);
        context.Apartments.Add(apartment);
        context.SaveChanges();

        var controller = CreateController(context, authenticatedUser);
        var request = new ReservationInsertVM
        {
            AccountID = 9999,
            ApartmentId = apartment.ApartmentId,
            StartDate = DateTime.Today.AddDays(-1),
            EndDate = DateTime.Today.AddDays(2),
            Status = true
        };

        var result = await controller.Insert(request);

        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = (BadRequestObjectResult)result;
        badRequest.Value?.ToString().Should().Contain("past");
    }

    [Fact]
    public async Task Insert_When_Valid_Request_Returns_Ok_And_Adds_Reservation_For_Authenticated_User()
    {
        using var context = CreateContext();
        var authenticatedUser = CreateUser(1001);
        var apartment = CreateApartment(2001);
        context.Users.Add(authenticatedUser);
        context.Apartments.Add(apartment);
        context.SaveChanges();

        var controller = CreateController(context, authenticatedUser);
        var request = new ReservationInsertVM
        {
            AccountID = 9999,
            ApartmentId = apartment.ApartmentId,
            StartDate = DateTime.Today.AddDays(10),
            EndDate = DateTime.Today.AddDays(12),
            Status = true
        };

        var result = await controller.Insert(request);

        result.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)result;
        okResult.Value.Should().NotBeNull();
        context.Reservations.Should().ContainSingle();
        context.Reservations.Single().AccountID.Should().Be(authenticatedUser.AccountID);
    }
}
