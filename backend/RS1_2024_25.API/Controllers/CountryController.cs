using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Services;
using Microsoft.Extensions.Configuration;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class CountryController : Controller
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly IRedisCacheService _cacheService;
        private readonly IConfiguration _configuration;


        public CountryController(ApplicationDbContext _DbContext, IRedisCacheService cacheService, IConfiguration configuration)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
            this._configuration = configuration;
        }

        [HttpGet]

        public async Task<ActionResult<List<Country>>> Get()
        {
            const string cacheKey = "countries:all";
            
            var cachedCountries = await _cacheService.GetAsync<List<Country>>(cacheKey);
            if (cachedCountries != null)
            {
                return Ok(cachedCountries);
            }

            var countries = _DbContext.Countries.ToList();

            if (countries == null)
            {
                return BadRequest();
            }

            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:CountryExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, countries, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(countries);
        }




        [HttpGet("{CountryId}")]

        public async Task<ActionResult<Country>> GetById(int CountryId)
        {
            var cacheKey = $"country:{CountryId}";
            
            var cachedCountry = await _cacheService.GetAsync<Country>(cacheKey);
            if (cachedCountry != null)
            {
                return Ok(cachedCountry);
            }

            var country = _DbContext.Countries.Find(CountryId);

            if (country == null)
            {
                return BadRequest();
            }

            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:CountryExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, country, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(country);
        }


    }
}
