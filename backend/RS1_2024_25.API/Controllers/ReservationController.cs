using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.DataTransferObjects;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;
using System.Net.NetworkInformation;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ReservationController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly ICacheService _cacheService;
        private const string RESERVATION_LIST_CACHE_KEY = "reservations_list";
        private const string RESERVATION_DETAIL_CACHE_KEY = "reservation_detail_";
        private const string OCCUPIED_DATES_CACHE_KEY = "occupied_dates_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);


        public ReservationController(ApplicationDbContext _DbContext, ICacheService cacheService)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
        }



				[HttpGet("Get")]

		public async Task<ActionResult<List<ReservationDTO>>> Get()
        {
            // Try to get from cache
            var cachedData = await _cacheService.GetDataAsync<List<ReservationDTO>>(RESERVATION_LIST_CACHE_KEY);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine("Reservations data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine("Reservations data retrieved from database");
            var reservations = _DbContext.Reservations
                                 .Include(r => r.Account) // Učitaj Account povezane sa rezervacijom
                                 .Select(r => new ReservationDTO
                                 {
                                     ReservationID = r.ReservationID,
                                     AccountID = r.AccountID,
                                     ApartmentId = r.ApartmentId,
                                     StartDate = r.StartDate,
                                     EndDate = r.EndDate,
                                     Status = r.Status,

                                     // Dodaj podatke o korisniku
                                     Username = r.Account.Username,
                                     Email = r.Account.Email,
                                     FirstName = r.Account.FirstName,
                                     LastName = r.Account.LastName
                                 })
                                 .ToList();

            if (reservations == null || reservations.Count == 0)
            {
                return Ok(new List<ReservationDTO>());
            }

            // Cache the data
            await _cacheService.SetDataAsync(RESERVATION_LIST_CACHE_KEY, reservations, _cacheExpiration);

            return Ok(reservations);
        }

		   [HttpGet("Get/{ReservationID}")]

		public async Task<ActionResult<Reservation>> GetById(int ReservationID)
        {
            // Try to get from cache
            var cacheKey = $"{RESERVATION_DETAIL_CACHE_KEY}{ReservationID}";
            var cachedData = await _cacheService.GetDataAsync<Reservation>(cacheKey);
            
            if (cachedData != null)
            {
                Console.WriteLine($"Reservation {ReservationID} data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Reservation {ReservationID} data retrieved from database");
            var reservations = _DbContext.Reservations
                                .Include(x => x.Apartment)
                                .FirstOrDefault(a => a.ReservationID == ReservationID);

            if (reservations == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, reservations, _cacheExpiration);

            return Ok(reservations);
        }


		[HttpDelete("Delete/{ReservationID}")]

		public async Task<ActionResult> Delete(int ReservationID)
        {
            var reservation = _DbContext.Reservations.Find(ReservationID);

            if (reservation == null)
            {
                return BadRequest();
            }

            var apartmentId = reservation.ApartmentId;
            _DbContext.Reservations.Remove(reservation);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(RESERVATION_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{RESERVATION_DETAIL_CACHE_KEY}{ReservationID}");
            await _cacheService.RemoveDataAsync($"{OCCUPIED_DATES_CACHE_KEY}{apartmentId}");
            Console.WriteLine($"Cache invalidated after deleting reservation {ReservationID}");

            return Ok();
        }




		[HttpPost("Insert")] /// INSERT
		public async Task<ActionResult> Insert(ReservationInsertVM x)
        {

            bool isOverlapping = _DbContext.Reservations.Any(r =>
                r.ApartmentId == x.ApartmentId &&
                r.Status &&
                !(r.EndDate <= x.StartDate || r.StartDate >= x.EndDate) &&
                !(r.EndDate == x.StartDate || r.StartDate == x.EndDate) // iskljucujemo prvi i posljednji dan rezervacije
            );

            if (isOverlapping)
            {
                return BadRequest("Unavailable for these dates!");
            }

            var newReservation = new Reservation()
            {
                AccountID = x.AccountID,
                ApartmentId = x.ApartmentId,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                Status = x.Status
            };

            _DbContext.Reservations.Add(newReservation);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(RESERVATION_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{OCCUPIED_DATES_CACHE_KEY}{x.ApartmentId}");
            Console.WriteLine("Cache invalidated after inserting new reservation");

            return Ok(newReservation);
        }



		[HttpPut("Update")] ///UPDATE

		public async Task<ActionResult> Update(ReservationUpdateVM x)
        {
            var updatedReservation = _DbContext.Reservations.Find(x.ReservationID);

            if (updatedReservation == null)
            {
                return BadRequest();
            }

            var oldApartmentId = updatedReservation.ApartmentId;
            updatedReservation.AccountID = x.AccountID;
            updatedReservation.ApartmentId = x.ApartmentId;
            updatedReservation.StartDate = x.StartDate;
            updatedReservation.EndDate = x.EndDate;
            updatedReservation.Status = x.Status;

            _DbContext.Reservations.Update(updatedReservation);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(RESERVATION_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{RESERVATION_DETAIL_CACHE_KEY}{x.ReservationID}");
            await _cacheService.RemoveDataAsync($"{OCCUPIED_DATES_CACHE_KEY}{oldApartmentId}");
            await _cacheService.RemoveDataAsync($"{OCCUPIED_DATES_CACHE_KEY}{x.ApartmentId}");
            Console.WriteLine($"Cache invalidated after updating reservation {x.ReservationID}");

            return Ok(updatedReservation);
        }


		[HttpGet("GetOccupiedDates/{apartmentId}")]
        public async Task<IActionResult> GetOccupiedDates(int apartmentId)
        {
            // Try to get from cache
            var cacheKey = $"{OCCUPIED_DATES_CACHE_KEY}{apartmentId}";
            var cachedData = await _cacheService.GetDataAsync<List<object>>(cacheKey);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine($"Occupied dates for apartment {apartmentId} retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Occupied dates for apartment {apartmentId} retrieved from database");
            var occupiedDates = _DbContext.Reservations
                .Where(r => r.ApartmentId == apartmentId && r.Status)
                .Select(r => new { r.StartDate, r.EndDate })
                .ToList();

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, occupiedDates, _cacheExpiration);

            return Ok(occupiedDates);
        }


		[HttpPut("Cancel")]
		public async Task<ActionResult> Cancel(int ReservationID)
        {
            var reservation = _DbContext.Reservations.Find(ReservationID);
            if (reservation == null)
                return NotFound("Reservation not found");

            reservation.Status = false;
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(RESERVATION_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{RESERVATION_DETAIL_CACHE_KEY}{ReservationID}");
            await _cacheService.RemoveDataAsync($"{OCCUPIED_DATES_CACHE_KEY}{reservation.ApartmentId}");
            Console.WriteLine($"Cache invalidated after cancelling reservation {ReservationID}");

            return Ok(new { message = "Reservation cancelled." });
        }






    }
}
