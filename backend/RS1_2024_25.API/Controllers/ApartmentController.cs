using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.DataTransferObjects;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Services;
using Microsoft.Extensions.Configuration;



namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class ApartmentController : ControllerBase
    {

        private readonly ApplicationDbContext _DbContext;
        private readonly IRedisCacheService _cacheService;
        private readonly IConfiguration _configuration;
        private readonly MyAuthService _authService;


        public ApartmentController(ApplicationDbContext _DbContext, IRedisCacheService cacheService, IConfiguration configuration, MyAuthService authService)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
            this._configuration = configuration;
            _authService = authService;
        }

        //[HttpGet]

        //public ActionResult<List<Apartment>> Get()
        //{
        //    var apartments = _DbContext.Apartments
        //                        .Include(x => x.City)
        //                            .ThenInclude(x => x.Country)
        //                        .Include(y => y.ApartmentImages)
        //                            .ThenInclude(y => y.Image)
        //                        .ToList();

        //    if (apartments == null)
        //    {
        //        return BadRequest();
        //    }


        //    return Ok(apartments);
        //}


        [HttpGet]
        public async Task<ActionResult<List<ApartmentDTO>>> Get()
        {
            const string cacheKey = "apartments:all";
            
            // pokusaj da izvuces iz cache-a
            var cachedApartments = await _cacheService.GetAsync<List<ApartmentDTO>>(cacheKey);
            if (cachedApartments != null)
            {
                return Ok(cachedApartments);
            }

            // ako nema u cache-u ucitaj iz baze
            var baseUrl = $"{Request.Scheme}://{Request.Host}"; 

            var apartments = _DbContext.Apartments
                                       .Include(x => x.City)
                                           .ThenInclude(y => y.Country)
                                       .Include(x => x.ApartmentImages)
                                           .ThenInclude(z => z.Image)
                                       .Include(x => x.Account)
                                       .Include(x => x.Reservations)
                                           .ThenInclude(a => a.Account)
                                       .Include(x => x.ApartmentRules)
                                       .Include(x => x.ApartmentAmenities)
                                       .Include(x => x.ApartmentToiletries)
                                       .ToList();

           
            var apartmentDtos = apartments.Select(apartment => new ApartmentDTO
            {
                ApartmentId = apartment.ApartmentId,
                Name = apartment.Name,
                Description = apartment.Description,
                Adress = apartment.Adress, 
                PricePerNight = apartment.PricePerNight,
                CityName = apartment.City?.Name,
                CountryName = apartment.City?.Country?.Name,
                Amenities = apartment.ApartmentAmenities
                             .Where(aa => aa.Amenity != null) 
                             .Select(aa => aa.Amenity.AmenityText)
                             .ToList(),
                Toiletries = apartment.ApartmentToiletries
                              .Where(at => at.Toiletry != null)
                              .Select(at => at.Toiletry.Name)
                              .ToList(),
                Rules = apartment.ApartmentRules
                               .Where(ar => ar.Rule != null)
                               .Select(r => r.Rule.RuleText)
                               .ToList(),
                ImagePaths = apartment.ApartmentImages
                    .Where(image => !string.IsNullOrEmpty(image.Image?.ImagePath))
                    .Select(image => $"http://localhost:8000/images/{Path.GetFileName(image.Image.ImagePath)}")
                    .ToList()
            }).ToList();

            // sacuvaj u cache u background (ne ceka se)
            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:ApartmentExpirationMinutes", 15);
            _cacheService.SetAsyncFireAndForget(cacheKey, apartmentDtos, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(apartmentDtos);
        }



        [HttpGet("{ApartmentId}")]
        public async Task<ActionResult<ApartmentDTO>> GetById(int ApartmentId)
        {
            var cacheKey = $"apartment:{ApartmentId}";
            
            // pokusaj iz cache-a
            var cachedApartment = await _cacheService.GetAsync<ApartmentDTO>(cacheKey);
            if (cachedApartment != null)
            {
                return Ok(cachedApartment);
            }

            var apartment = _DbContext.Apartments
                                      .Include(x => x.City)
                                          .ThenInclude(y => y.Country)
                                      .Include(x => x.ApartmentImages)
                                          .ThenInclude(z => z.Image)
                                      .Include(x => x.Account)
                                      .Include(x => x.Reservations)
                                          .ThenInclude(a => a.Account)
                                      .Include(x => x.ApartmentRules)
                                          .ThenInclude(r => r.Rule)
                                      .Include(x => x.ApartmentAmenities)
                                          .ThenInclude(aa => aa.Amenity)
                                      .Include(x => x.ApartmentToiletries)
                                          .ThenInclude(t => t.Toiletry)
                                      .FirstOrDefault(a => a.ApartmentId == ApartmentId);

            if (apartment == null)
            {
                return NotFound();
            }
            var apartmentDto = new ApartmentDTO
            {
                ApartmentId = apartment.ApartmentId,
                Name=apartment.Name,
                Description=apartment.Description,
                Adress=apartment.Adress,
                PricePerNight=apartment.PricePerNight,
                CityName = apartment.City?.Name,
                CountryName = apartment.City?.Country?.Name,
                Amenities = apartment.ApartmentAmenities.Select(aa => aa.Amenity.AmenityText).ToList(),
                Toiletries = apartment.ApartmentToiletries.Select(t => t.Toiletry.Name).ToList(),
                Rules = apartment.ApartmentRules.Select(r => r.Rule.RuleText).ToList(),
                ImagePaths = apartment.ApartmentImages
                    .Where(image => !string.IsNullOrEmpty(image.Image?.ImagePath))
                    .Select(image => $"http://localhost:8000/images/{Path.GetFileName(image.Image.ImagePath)}")
                    .ToList()
            };

            
            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:ApartmentExpirationMinutes", 15);
            _cacheService.SetAsyncFireAndForget(cacheKey, apartmentDto, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(apartmentDto);
        }



        [HttpDelete("{ApartmentId}")]
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public async Task<ActionResult> Delete(int ApartmentId)
        {
            var apartment = _DbContext.Apartments.Find(ApartmentId);
            var authInfo = _authService.GetAuthInfo();

            if (apartment == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && (!authInfo.isOwner || apartment.AccountID != authInfo.UserId))
            {
                return Forbid();
            }

            _DbContext.Apartments.Remove(apartment);
            _DbContext.SaveChanges();

            // obrisi iz cache-a
            await _cacheService.RemoveAsync($"apartment:{ApartmentId}");
            await _cacheService.RemoveAsync("apartments:all");

            return Ok();
        }

        [HttpPost] /// INSERT
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public async Task<ActionResult> Insert(ApartmentInsertVM apartment)
        {
            var authInfo = _authService.GetAuthInfo();

            if (!authInfo.isOwner)
            {
                return Forbid();
            }

            var newApartment = new Apartment()
            {
                Name = apartment.Name,
                Description = apartment.Description,
                Adress = apartment.Adress,
                PricePerNight = apartment.PricePerNight,
                CityId = apartment.CityId,
                AccountID = authInfo.UserId
            };

            _DbContext.Apartments.Add(newApartment);
            _DbContext.SaveChanges();

            // Obriši cache za sve apartmane
            await _cacheService.RemoveAsync("apartments:all");

            return Ok(newApartment);
        }



        [HttpPut] ///UPDATE
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public async Task<ActionResult> Update(ApartmentUpdateVM apartment)
        {
            var updatedApartment = _DbContext.Apartments.Find(apartment.ApartmentId);
            var authInfo = _authService.GetAuthInfo();

            if(updatedApartment == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && (!authInfo.isOwner || updatedApartment.AccountID != authInfo.UserId))
            {
                return Forbid();
            }

            updatedApartment.Name = apartment.Name;
            updatedApartment.Description = apartment.Description;
            updatedApartment.Adress = apartment.Address;
            updatedApartment.PricePerNight = apartment.PricePerNight;
            updatedApartment.CityId = apartment.CityId;

            _DbContext.Apartments.Update(updatedApartment);
            _DbContext.SaveChanges();

            // obrisi iz cache-a
            await _cacheService.RemoveAsync($"apartment:{apartment.ApartmentId}");
            await _cacheService.RemoveAsync("apartments:all");

            return Ok();
        }
    }
}
