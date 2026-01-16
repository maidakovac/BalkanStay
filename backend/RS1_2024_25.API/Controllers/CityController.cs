using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Services;
using Microsoft.Extensions.Configuration;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class CityController : Controller
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly IRedisCacheService _cacheService;
        private readonly IConfiguration _configuration;


        public CityController(ApplicationDbContext _DbContext, IRedisCacheService cacheService, IConfiguration configuration)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
            this._configuration = configuration;
        }



        [HttpGet]

        public async Task<ActionResult<List<City>>> Get()
        {
            const string cacheKey = "cities:all";
            
            var cachedCities = await _cacheService.GetAsync<List<City>>(cacheKey);
            if (cachedCities != null)
            {
                return Ok(cachedCities);
            }

            var cities = _DbContext.Cities.Include(x=> x.Country).ToList();

            if (cities == null)
            {
                return BadRequest();
            }

            
            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:CityExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, cities, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(cities);
        }


        [HttpGet("{CityId}")]

        public async Task<ActionResult<City>> GetById(int CityId)
        {
            var cacheKey = $"city:{CityId}";
            
            
            var cachedCity = await _cacheService.GetAsync<City>(cacheKey);
            if (cachedCity != null)
            {
                return Ok(cachedCity);
            }

            var city = _DbContext.Cities
                                .Include(x => x.Country)
                                .FirstOrDefault(a => CityId == CityId);

            if (city == null)
            {
                return BadRequest();
            }

            
            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:CityExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, city, TimeSpan.FromMinutes(expirationMinutes));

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

            await _cacheService.RemoveAsync($"city:{CityId}");
            await _cacheService.RemoveAsync("cities:all");
            await _cacheService.RemoveAsync("apartments:all"); 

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

            
            await _cacheService.RemoveAsync("cities:all");
            await _cacheService.RemoveAsync("apartments:all");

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

            
            await _cacheService.RemoveAsync($"city:{city.ID}");
            await _cacheService.RemoveAsync("cities:all");
            await _cacheService.RemoveAsync("apartments:all");

            return Ok(updatedCity);
        }

    }
}
