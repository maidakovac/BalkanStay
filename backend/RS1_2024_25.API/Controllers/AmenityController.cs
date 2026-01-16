using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Services;
using Microsoft.Extensions.Configuration;
using RS1_2024_25.API.Data.Models;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class AmenityController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly IRedisCacheService _cacheService;
        private readonly IConfiguration _configuration;

        public AmenityController(ApplicationDbContext _DbContext, IRedisCacheService cacheService, IConfiguration configuration)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
            this._configuration = configuration;
        }

        [HttpGet]
        public async Task<ActionResult<List<Amenity>>> Get()
        {
            const string cacheKey = "amenities:all";
            
            var cachedAmenities = await _cacheService.GetAsync<List<Amenity>>(cacheKey);
            if (cachedAmenities != null)
            {
                return Ok(cachedAmenities);
            }

            var amenities = _DbContext.Amenities
                                        .Include(x=>x.ApartmentAmenities)
                                        .ToList();

            if (amenities == null)
            {
                return BadRequest();
            }

            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:AmenityExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, amenities, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(amenities);
        }

        [HttpGet("{AmenityId}")]
        public async Task<ActionResult<Amenity>> GetById(int AmenityId)
        {
            var cacheKey = $"amenity:{AmenityId}";
            
            var cachedAmenity = await _cacheService.GetAsync<Amenity>(cacheKey);
            if (cachedAmenity != null)
            {
                return Ok(cachedAmenity);
            }

            var amenity = _DbContext.Amenities.Find(AmenityId);

            if (amenity == null)
            {
                return BadRequest();
            }

            var expirationMinutes = _configuration.GetValue<int>("CacheSettings:AmenityExpirationMinutes", 60);
            _cacheService.SetAsyncFireAndForget(cacheKey, amenity, TimeSpan.FromMinutes(expirationMinutes));

            return Ok(amenity);
        }

        [HttpDelete("{AmenityId}")]
        public async Task<ActionResult> Delete(int AmenityId)
        {
            var amenity = _DbContext.Amenities.Find(AmenityId);

            if (amenity == null)
            {
                return BadRequest();
            }

            _DbContext.Amenities.Remove(amenity);
            _DbContext.SaveChanges();

            await _cacheService.RemoveAsync($"amenity:{AmenityId}");
            await _cacheService.RemoveAsync("amenities:all");
            await _cacheService.RemoveAsync("apartments:all"); 

            return Ok();
        }

        [HttpPost] /// INSERT
        public async Task<ActionResult> Insert(AmenityInsertVM amenity)
        {
            var newAmenity = new Amenity()
            {
                AmenityText = amenity.AmenityText,
            };

            _DbContext.Amenities.Add(newAmenity);
            _DbContext.SaveChanges();

            await _cacheService.RemoveAsync("amenities:all");
            await _cacheService.RemoveAsync("apartments:all");

            return Ok(newAmenity);
        }

        [HttpPut] ///UPDATE
        public async Task<ActionResult> Update(AmenityUpdateVM amenity)
        {
            var updatedAmenity = _DbContext.Amenities.Find(amenity.AmenityID);

            if (updatedAmenity == null)
            {
                return BadRequest();
            }

            updatedAmenity.AmenityID = amenity.AmenityID;
            updatedAmenity.AmenityText = amenity.AmenityText;

            _DbContext.Amenities.Update(updatedAmenity);
            _DbContext.SaveChanges();

           
            await _cacheService.RemoveAsync($"amenity:{amenity.AmenityID}");
            await _cacheService.RemoveAsync("amenities:all");
            await _cacheService.RemoveAsync("apartments:all");

            return Ok();
        }

    }
}
