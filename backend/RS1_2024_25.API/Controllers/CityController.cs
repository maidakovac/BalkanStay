using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class CityController : Controller
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly ICacheService _cacheService;
        private const string CITY_LIST_CACHE_KEY = "cities_list";
        private const string CITY_DETAIL_CACHE_KEY = "city_detail_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);


        public CityController(ApplicationDbContext _DbContext, ICacheService cacheService)
        {

            this._DbContext = _DbContext;
            this._cacheService = cacheService;
        }



        [HttpGet]

        public async Task<ActionResult<List<City>>> Get()
        {
            // Try to get from cache
            var cachedData = await _cacheService.GetDataAsync<List<City>>(CITY_LIST_CACHE_KEY);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine("Cities data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine("Cities data retrieved from database");
            var cities = _DbContext.Cities.Include(x=> x.Country).ToList();

            if (cities == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(CITY_LIST_CACHE_KEY, cities, _cacheExpiration);

            return Ok(cities);
        }


        [HttpGet("{CityId}")]

        public async Task<ActionResult<City>> GetById(int CityId)
        {
            // Try to get from cache
            var cacheKey = $"{CITY_DETAIL_CACHE_KEY}{CityId}";
            var cachedData = await _cacheService.GetDataAsync<City>(cacheKey);
            
            if (cachedData != null)
            {
                Console.WriteLine($"City {CityId} data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"City {CityId} data retrieved from database");
            var city = _DbContext.Cities
                                .Include(x => x.Country)
                                .FirstOrDefault(a => a.ID == CityId);

            if (city == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, city, _cacheExpiration);

            return Ok(city);
        }




        [HttpDelete("{CityId}")]

        public async Task<ActionResult> Delete(int CityId)
        {
            var city = _DbContext.Cities.Find(CityId);

            if (city == null)
            {
                return BadRequest();
            }

            _DbContext.Cities.Remove(city);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(CITY_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{CITY_DETAIL_CACHE_KEY}{CityId}");
            Console.WriteLine($"Cache invalidated after deleting city {CityId}");

            return Ok();
        }




        [HttpPost] /// INSERT

        public async Task<ActionResult> Insert(CityInsertVM city)
        {
            var newCity = new City()
            {
                Name = city.Name,
                CountryId = city.CountryId,
            };

            _DbContext.Cities.Add(newCity);
            _DbContext.SaveChanges();

            // Invalidate list cache
            await _cacheService.RemoveDataAsync(CITY_LIST_CACHE_KEY);
            Console.WriteLine("Cache invalidated after inserting new city");

            return Ok(newCity);
        }




        [HttpPut] ///UPDATE

        public async Task<ActionResult> Update(City city)
        {
            var updatedCity = _DbContext.Cities.Find(city.ID);

            if (updatedCity == null)
            {
                return BadRequest();
            }

            updatedCity.Name = city.Name;
            updatedCity.CountryId = city.CountryId;
            updatedCity.Apartments = city.Apartments;

            _DbContext.Cities.Update(updatedCity);
            _DbContext.SaveChanges();

            // Invalidate both list and specific city cache
            await _cacheService.RemoveDataAsync(CITY_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{CITY_DETAIL_CACHE_KEY}{city.ID}");
            Console.WriteLine($"Cache invalidated after updating city {city.ID}");

            return Ok(updatedCity);
        }

    }
}
