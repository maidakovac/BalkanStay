using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Services;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class CountryController : Controller
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly ICacheService _cacheService;
        private const string COUNTRY_LIST_CACHE_KEY = "countries_list";
        private const string COUNTRY_DETAIL_CACHE_KEY = "country_detail_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);


        public CountryController(ApplicationDbContext _DbContext, ICacheService cacheService)
        {

            this._DbContext = _DbContext;
            this._cacheService = cacheService;
        }

        [HttpGet]

        public async Task<ActionResult<List<Country>>> Get()
        {
            // Try to get from cache
            var cachedData = await _cacheService.GetDataAsync<List<Country>>(COUNTRY_LIST_CACHE_KEY);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine("Countries data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine("Countries data retrieved from database");
            var countries = _DbContext.Countries.ToList();

            if (countries == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(COUNTRY_LIST_CACHE_KEY, countries, _cacheExpiration);

            return Ok(countries);
        }




        [HttpGet("{CountryId}")]

        public async Task<ActionResult<Country>> GetById(int CountryId)
        {
            // Try to get from cache
            var cacheKey = $"{COUNTRY_DETAIL_CACHE_KEY}{CountryId}";
            var cachedData = await _cacheService.GetDataAsync<Country>(cacheKey);
            
            if (cachedData != null)
            {
                Console.WriteLine($"Country {CountryId} data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Country {CountryId} data retrieved from database");
            var country = _DbContext.Countries.Find(CountryId);

            if (country == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, country, _cacheExpiration);

            return Ok(country);
        }


    }
}
