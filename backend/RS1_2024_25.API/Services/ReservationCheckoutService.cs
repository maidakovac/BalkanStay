using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;

namespace RS1_2024_25.API.Services
{
    public class ReservationCheckoutService
    {
        private readonly ApplicationDbContext _dbContext;

        public ReservationCheckoutService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Apartment> GetApartmentOrThrowAsync(int apartmentId, CancellationToken cancellationToken = default)
        {
            var apartment = await _dbContext.Apartments
                .FirstOrDefaultAsync(x => x.ApartmentId == apartmentId, cancellationToken);

            if (apartment == null)
            {
                throw new InvalidOperationException("Apartment does not exist.");
            }

            return apartment;
        }

        public static (DateTime startDate, DateTime endDate, int nights) NormalizeStay(DateTime startDate, DateTime endDate)
        {
            var normalizedStart = startDate.Date;
            var normalizedEnd = endDate.Date;

            if (normalizedEnd <= normalizedStart)
            {
                throw new InvalidOperationException("EndDate must be after StartDate.");
            }

            if (normalizedStart < DateTime.UtcNow.Date)
            {
                throw new InvalidOperationException("StartDate cannot be in the past.");
            }

            var nights = (normalizedEnd - normalizedStart).Days;
            if (nights <= 0)
            {
                throw new InvalidOperationException("Reservation must include at least one night.");
            }

            return (normalizedStart, normalizedEnd, nights);
        }

        public async Task EnsureAvailabilityAsync(int apartmentId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var isOverlapping = await _dbContext.Reservations.AnyAsync(r =>
                r.ApartmentId == apartmentId &&
                r.Status &&
                !(r.EndDate <= startDate || r.StartDate >= endDate) &&
                !(r.EndDate == startDate || r.StartDate == endDate), cancellationToken);

            if (isOverlapping)
            {
                throw new InvalidOperationException("Unavailable for these dates!");
            }
        }

        public static long CalculateTotalAmountInCents(decimal pricePerNight, int nights)
        {
            if (pricePerNight <= 0)
            {
                throw new InvalidOperationException("Apartment price is invalid.");
            }

            var totalAmountInCents = decimal.Round(pricePerNight * nights * 100m, 0, MidpointRounding.AwayFromZero);
            return decimal.ToInt64(totalAmountInCents);
        }
    }
}
