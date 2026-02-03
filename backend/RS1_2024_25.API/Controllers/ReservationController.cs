using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.DataTransferObjects;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Helper;
using System.Net.NetworkInformation;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class ReservationController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;


        public ReservationController(ApplicationDbContext _DbContext)
        {
            this._DbContext = _DbContext;
        }



        [HttpGet]
        public ActionResult<List<ReservationDTO>> Get()
        {
            var reservationsData = _DbContext.Reservations
                .Include(r => r.Account)
                .Include(r => r.Apartment)
                    .ThenInclude(a => a.City)
                .AsSplitQuery()
                .ToList();

            var reservations = reservationsData.Select(r =>
            {
                var apartmentName = string.Empty;
                var cityName = string.Empty;
                if (r.Apartment != null)
                {
                    apartmentName = r.Apartment.Name ?? string.Empty;
                    if (r.Apartment.City != null)
                    {
                        cityName = r.Apartment.City.Name ?? string.Empty;
                    }
                }

                return new ReservationDTO
                {
                    ReservationID = r.ReservationID,
                    AccountID = r.AccountID,
                    ApartmentId = r.ApartmentId,
                    StartDate = r.StartDate,
                    EndDate = r.EndDate,
                    Status = r.Status,
                    Username = r.Account != null ? r.Account.Username : string.Empty,
                    Email = r.Account != null ? r.Account.Email : string.Empty,
                    FirstName = r.Account != null ? r.Account.FirstName : string.Empty,
                    LastName = r.Account != null ? r.Account.LastName : string.Empty,
                    ApartmentName = apartmentName,
                    CityName = cityName
                };
            }).ToList();

            if (reservations == null || reservations.Count == 0)
            {
                return NotFound("No reservations found.");
            }

            return Ok(reservations);
        }

        [HttpGet("paged")]
        public async Task<ActionResult<MyPagedList<ReservationDTO>>> GetPaged([FromQuery] ReservationFilterRequest request, CancellationToken cancellationToken = default)
        {
            var query = _DbContext.Reservations
                .Include(r => r.Account)
                .Include(r => r.Apartment)
                    .ThenInclude(a => a.City)
                .AsSplitQuery()
                .AsQueryable();

            if (request.FilterAccountID.HasValue)
            {
                query = query.Where(r => r.AccountID == request.FilterAccountID.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.FilterApartmentName))
            {
                query = query.Where(r => r.Apartment != null && r.Apartment.Name == request.FilterApartmentName);
            }

            if (!string.IsNullOrWhiteSpace(request.FilterCityName))
            {
                query = query.Where(r => r.Apartment != null && r.Apartment.City != null && r.Apartment.City.Name == request.FilterCityName);
            }

            if (request.FilterStatus.HasValue)
            {
                query = query.Where(r => r.Status == request.FilterStatus.Value);
            }
            
            if (request.FilterStartDateFrom.HasValue)
            {
                query = query.Where(r => r.StartDate >= request.FilterStartDateFrom.Value);
            }
            
            if (request.FilterStartDateTo.HasValue)
            {
                query = query.Where(r => r.StartDate <= request.FilterStartDateTo.Value);
            }
            
            if (request.FilterEndDateFrom.HasValue)
            {
                query = query.Where(r => r.EndDate >= request.FilterEndDateFrom.Value);
            }
            
            if (request.FilterEndDateTo.HasValue)
            {
                query = query.Where(r => r.EndDate <= request.FilterEndDateTo.Value);
            }
            
            if (!string.IsNullOrWhiteSpace(request.FilterUsername))
            {
                query = query.Where(r => r.Account != null && r.Account.Username.Contains(request.FilterUsername));
            }
            
            if (!string.IsNullOrWhiteSpace(request.FilterEmail))
            {
                query = query.Where(r => r.Account != null && r.Account.Email.Contains(request.FilterEmail));
            }

            if (!string.IsNullOrWhiteSpace(request.FilterFirstName))
            {
                query = query.Where(r => r.Account != null && r.Account.FirstName != null && r.Account.FirstName.Contains(request.FilterFirstName));
            }
            
            if (!string.IsNullOrWhiteSpace(request.FilterLastName))
            {
                query = query.Where(r => r.Account != null && r.Account.LastName != null && r.Account.LastName.Contains(request.FilterLastName));
            }
            
            var reservationsList = await query.ToListAsync(cancellationToken);
            
            var projectedList = reservationsList.Select(r => 
            {
                var apartmentName = string.Empty;
                var cityName = string.Empty;
                
                if (r.Apartment != null)
                {
                    apartmentName = r.Apartment.Name ?? string.Empty;
                    
                    if (r.Apartment.City != null)
                    {
                        cityName = r.Apartment.City.Name ?? string.Empty;
                    }
                }

                return new ReservationDTO
                {
                    ReservationID = r.ReservationID,
                    AccountID = r.AccountID,
                    ApartmentId = r.ApartmentId,
                    StartDate = r.StartDate,
                    EndDate = r.EndDate,
                    Status = r.Status,
                    Username = r.Account != null ? r.Account.Username : string.Empty,
                    Email = r.Account != null ? r.Account.Email : string.Empty,
                    FirstName = r.Account != null ? r.Account.FirstName : string.Empty,
                    LastName = r.Account != null ? r.Account.LastName : string.Empty,
                    ApartmentName = apartmentName,
                    CityName = cityName
                };
            }).ToList();

            // kreiranje paginiranog odgovora
            var totalCount = projectedList.Count;
            var pageNumber = request.PageNumber;
            var pageSize = request.PageSize;
            var items = projectedList
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToArray();

            var result = new MyPagedList<ReservationDTO>
            {
                DataItems = items,
                TotalCount = totalCount,
                CurrentPage = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };

            return Ok(result);
        }

        public class ReservationFilterRequest : MyPagedRequest
        {
            public int? FilterAccountID { get; set; }
            public string FilterApartmentName { get; set; } = string.Empty;
            public string FilterCityName { get; set; } = string.Empty;
            public bool? FilterStatus { get; set; }
            public DateTime? FilterStartDateFrom { get; set; }
            public DateTime? FilterStartDateTo { get; set; }
            public DateTime? FilterEndDateFrom { get; set; }
            public DateTime? FilterEndDateTo { get; set; }
            public string FilterUsername { get; set; } = string.Empty;
            public string FilterEmail { get; set; } = string.Empty;
            public string FilterFirstName { get; set; } = string.Empty;
            public string FilterLastName { get; set; } = string.Empty;
        }

        [HttpGet("{AccountID}")]
      
        public ActionResult<object> GetFilterOptions(int accountId)
        {
            var reservations = _DbContext.Reservations
                .Where(r => r.AccountID == accountId)
                .Include(r => r.Apartment)
                    .ThenInclude(a => a.City)
                .ToList();

            var apartmentNames = reservations
                .Where(r => r.Apartment != null && !string.IsNullOrEmpty(r.Apartment.Name))
                .Select(r => r.Apartment.Name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            var cityNames = reservations
                .Where(r => r.Apartment != null && r.Apartment.City != null && !string.IsNullOrEmpty(r.Apartment.City.Name))
                .Select(r => r.Apartment.City.Name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            return Ok(new
            {
                apartmentNames = apartmentNames,
                cityNames = cityNames
            });
        }

        [HttpGet("{ReservationID}")]
        public ActionResult<Reservation> GetById(int ReservationID)
        {
            var reservations = _DbContext.Reservations
                                .Include(x => x.Apartment)
                                .FirstOrDefault(a => ReservationID == ReservationID);

            if (reservations == null)
            {
                return BadRequest();
            }

            return Ok(reservations);
        }




        [HttpDelete("{ReservationID}")]

        public ActionResult Delete(int ReservationID)
        {
            var reservation = _DbContext.Reservations.Find(ReservationID);

            if (reservation == null)
            {
                return BadRequest();
            }

            _DbContext.Reservations.Remove(reservation);
            _DbContext.SaveChanges();

            return Ok();
        }




        [HttpPost]
        public ActionResult Insert(ReservationInsertVM x)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            if (x.EndDate <= x.StartDate)
            {
                return BadRequest("EndDate must be after StartDate");
            }
            if (x.StartDate < DateTime.Today)
            {
                return BadRequest("StartDate cannot be in the past");
            }
            bool isOverlapping = _DbContext.Reservations.Any(r =>
                r.ApartmentId == x.ApartmentId &&
                r.Status &&
                !(r.EndDate <= x.StartDate || r.StartDate >= x.EndDate) &&
                !(r.EndDate == x.StartDate || r.StartDate == x.EndDate)
            );

            if (isOverlapping)
            {
                return BadRequest("Unavailable for these dates!");
            }

            // Provjera da AccountID postoji
            if (!_DbContext.Accounts.Any(a => a.AccountID == x.AccountID))
            {
                return BadRequest("AccountID does not exist");
            }
            if (!_DbContext.Apartments.Any(a => a.ApartmentId == x.ApartmentId))
            {
                return BadRequest("ApartmentId does not exist");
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

            return Ok(newReservation);
        }



        [Route("/Reservation/Update")]
        [HttpPut]
        public ActionResult Update(ReservationUpdateVM x)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var updatedReservation = _DbContext.Reservations.Find(x.ReservationID);
            if (updatedReservation == null)
            {
                return BadRequest("Reservation not found");
            }
            if (x.EndDate <= x.StartDate)
            {
                return BadRequest("EndDate must be after StartDate");
            }
            bool isOverlapping = _DbContext.Reservations.Any(r =>
                r.ReservationID != x.ReservationID &&
                r.ApartmentId == x.ApartmentId &&
                r.Status &&
                !(r.EndDate <= x.StartDate || r.StartDate >= x.EndDate) &&
                !(r.EndDate == x.StartDate || r.StartDate == x.EndDate)
            );

            if (isOverlapping)
            {
                return BadRequest("Unavailable for these dates!");
            }

            // Provjera da AccountID postoji
            if (!_DbContext.Accounts.Any(a => a.AccountID == x.AccountID))
            {
                return BadRequest("AccountID does not exist");
            }

            // Provjera da ApartmentId postoji
            if (!_DbContext.Apartments.Any(a => a.ApartmentId == x.ApartmentId))
            {
                return BadRequest("ApartmentId does not exist");
            }
            updatedReservation.AccountID = x.AccountID;
            updatedReservation.ApartmentId = x.ApartmentId;
            updatedReservation.StartDate = x.StartDate;
            updatedReservation.EndDate = x.EndDate;
            updatedReservation.Status = x.Status;

            _DbContext.Reservations.Update(updatedReservation);
            _DbContext.SaveChanges();

            return Ok(updatedReservation);
        }


        [HttpGet("{apartmentId}")]
        
        public IActionResult GetOccupiedDates(int apartmentId)
        {
            var occupiedDates = _DbContext.Reservations
                .Where(r => r.ApartmentId == apartmentId && r.Status)
                .Select(r => new { r.StartDate, r.EndDate })
                .ToList();

            return Ok(occupiedDates);
        }


        [Route("/Reservation/Cancel")]
        [HttpPut]
        public ActionResult Cancel([FromQuery] int ReservationID)
        {
            var reservation = _DbContext.Reservations.Find(ReservationID);
            if (reservation == null)
                return NotFound("Reservation not found");

            reservation.Status = false;
            _DbContext.SaveChanges();

            return Ok(new { message = "Reservation cancelled." });
        }






    }
}
