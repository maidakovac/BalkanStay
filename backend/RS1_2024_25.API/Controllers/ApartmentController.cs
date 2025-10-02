using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.DataTransferObjects;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class ApartmentController : ControllerBase
    {

        private readonly ApplicationDbContext _DbContext;
        private readonly ICacheService _cacheService;
        private const string APARTMENT_LIST_CACHE_KEY = "apartments_list";
        private const string APARTMENT_DETAIL_CACHE_KEY = "apartment_detail_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);


        public ApartmentController(ApplicationDbContext _DbContext, ICacheService cacheService)
        {

            this._DbContext = _DbContext;
            this._cacheService = cacheService;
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
            // Try to get data from cache
            var cachedData = await _cacheService.GetDataAsync<List<ApartmentDTO>>(APARTMENT_LIST_CACHE_KEY);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine("Apartments data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine("Apartments data retrieved from database");
            var baseUrl = $"{Request.Scheme}://{Request.Host}"; // Generiše bazni URL, npr. http://localhost:8000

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

            // Cache the data
            await _cacheService.SetDataAsync(APARTMENT_LIST_CACHE_KEY, apartmentDtos, _cacheExpiration);

            return Ok(apartmentDtos);
        }



        [HttpGet("{ApartmentId}")]
        public async Task<ActionResult<ApartmentDTO>> GetById(int ApartmentId)
        {
            // Try to get data from cache
            var cacheKey = $"{APARTMENT_DETAIL_CACHE_KEY}{ApartmentId}";
            var cachedData = await _cacheService.GetDataAsync<ApartmentDTO>(cacheKey);
            
            if (cachedData != null)
            {
                Console.WriteLine($"Apartment {ApartmentId} data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Apartment {ApartmentId} data retrieved from database");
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

            // Pripremite DTO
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

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, apartmentDto, _cacheExpiration);

            return Ok(apartmentDto);
        }



        [HttpDelete("{ApartmentId}")]

        public async Task<ActionResult> Delete(int ApartmentId)
        {
            var apartment = _DbContext.Apartments.Find(ApartmentId);

            if (apartment == null)
            {
                return BadRequest();
            }

            _DbContext.Apartments.Remove(apartment);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(APARTMENT_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{APARTMENT_DETAIL_CACHE_KEY}{ApartmentId}");
            Console.WriteLine($"Cache invalidated after deleting apartment {ApartmentId}");

            return Ok();
        }




        [HttpPost] /// INSERT

        public async Task<ActionResult> Insert(ApartmentInsertVM apartment)
        {
            var newApartment = new Apartment()
            {
                Name = apartment.Name,
                Description = apartment.Description,
                Adress = apartment.Adress,
                PricePerNight = apartment.PricePerNight,
                CityId = apartment.CityId,
                AccountID = apartment.AccountID
            };

            _DbContext.Apartments.Add(newApartment);
            _DbContext.SaveChanges();

            // Invalidate list cache
            await _cacheService.RemoveDataAsync(APARTMENT_LIST_CACHE_KEY);
            Console.WriteLine("Cache invalidated after inserting new apartment");

            return Ok(newApartment);
        }



        [HttpPut] ///UPDATE

        public async Task<ActionResult> Update(ApartmentUpdateVM apartment)
        {
            var updatedApartment = _DbContext.Apartments.Find(apartment.ApartmentId);

            if(updatedApartment == null)
            {
                return BadRequest();
            }

            updatedApartment.Name = apartment.Name;
            updatedApartment.Description = apartment.Description;
            updatedApartment.Adress = apartment.Address;
            updatedApartment.PricePerNight = apartment.PricePerNight;
            updatedApartment.CityId = apartment.CityId;
            updatedApartment.AccountID = apartment.AccountID;

            _DbContext.Apartments.Update(updatedApartment);
            _DbContext.SaveChanges();

            // Invalidate both list and specific apartment cache
            await _cacheService.RemoveDataAsync(APARTMENT_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{APARTMENT_DETAIL_CACHE_KEY}{apartment.ApartmentId}");
            Console.WriteLine($"Cache invalidated after updating apartment {apartment.ApartmentId}");

            return Ok();
        }
    }
}
