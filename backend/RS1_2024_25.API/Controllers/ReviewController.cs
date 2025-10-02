using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace RS1_2024_25.API.Controllers
{

    [ApiController]
    [Route("[controller]/[action]")]
    public class ReviewController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly ICacheService _cacheService;
        private const string REVIEW_LIST_CACHE_KEY = "reviews_list";
        private const string REVIEW_DETAIL_CACHE_KEY = "review_detail_";
        private const string REVIEW_BY_APARTMENT_CACHE_KEY = "reviews_apartment_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);


        public ReviewController(ApplicationDbContext _DbContext, ICacheService cacheService)
        {
            this._DbContext = _DbContext;
            this._cacheService = cacheService;
        }



        [HttpGet]

        public async Task<ActionResult<List<Review>>> Get()
        {
            // Try to get from cache
            var cachedData = await _cacheService.GetDataAsync<List<Review>>(REVIEW_LIST_CACHE_KEY);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine("Reviews data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine("Reviews data retrieved from database");
            var reviews = _DbContext.Reviews
                                     .Include(x => x.Apartment)
                                     .Include(x => x.Account)
                                     .ToList();

            if (reviews == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(REVIEW_LIST_CACHE_KEY, reviews, _cacheExpiration);

            return Ok(reviews);
        }

        [HttpGet("{ReviewID}")]

        public async Task<ActionResult<Review>> GetById(int ReviewID)
        {
            // Try to get from cache
            var cacheKey = $"{REVIEW_DETAIL_CACHE_KEY}{ReviewID}";
            var cachedData = await _cacheService.GetDataAsync<Review>(cacheKey);
            
            if (cachedData != null)
            {
                Console.WriteLine($"Review {ReviewID} data retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Review {ReviewID} data retrieved from database");
            var reviews = _DbContext.Reviews
                                     .Include(x => x.Apartment)
                                     .Include(x => x.Account)
                                     .FirstOrDefault(a => a.ReviewID == ReviewID);

            if (reviews == null)
            {
                return BadRequest();
            }

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, reviews, _cacheExpiration);

            return Ok(reviews);
        }

        [HttpGet("{apartmentId}")]
        public async Task<ActionResult<List<Review>>> GetByApartment (int apartmentId)
        {
            // Try to get from cache
            var cacheKey = $"{REVIEW_BY_APARTMENT_CACHE_KEY}{apartmentId}";
            var cachedData = await _cacheService.GetDataAsync<List<Review>>(cacheKey);
            
            if (cachedData != null && cachedData.Any())
            {
                Console.WriteLine($"Reviews for apartment {apartmentId} retrieved from cache");
                return Ok(cachedData);
            }

            // If not in cache, get from database
            Console.WriteLine($"Reviews for apartment {apartmentId} retrieved from database");
            var reviews = _DbContext.Reviews
                                    .Include(x => x.Apartment)
                                    .Include(x => x.Account)                                               
                                    .Where(x => x.ApartmentId == apartmentId) // Filtriramo recenzije prema ApartmentId
                                    .ToList();

            if (reviews == null || reviews.Count == 0)
            {
                return NotFound(); // Vraća 404 ako nema recenzija za ovaj apartman
            }

            // Cache the data
            await _cacheService.SetDataAsync(cacheKey, reviews, _cacheExpiration);

            return Ok(reviews); // Vraća recenzije u odgovoru
        }



        [HttpDelete("{ReviewID}")]

        public async Task<ActionResult> Delete(int ReviewID)
        {
            var review = _DbContext.Reviews.Find(ReviewID);

            if (review == null)
            {
                return BadRequest();
            }

            var apartmentId = review.ApartmentId;
            _DbContext.Reviews.Remove(review);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(REVIEW_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{REVIEW_DETAIL_CACHE_KEY}{ReviewID}");
            await _cacheService.RemoveDataAsync($"{REVIEW_BY_APARTMENT_CACHE_KEY}{apartmentId}");
            Console.WriteLine($"Cache invalidated after deleting review {ReviewID}");

            return Ok();
        }




        [HttpPost] /// INSERT

        public async Task<ActionResult> Insert(ReviewInsertVM x)
        {
            var newReview = new Review()
            {
                ApartmentId=x.ApartmentId,
                AccountID = x.AccountID,
                Rating =x.Rating,
                Comment=x.Comment
            };

            _DbContext.Reviews.Add(newReview);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(REVIEW_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{REVIEW_BY_APARTMENT_CACHE_KEY}{x.ApartmentId}");
            Console.WriteLine("Cache invalidated after inserting new review");

            return Ok(newReview);
        }




        [HttpPut] ///UPDATE

        public async Task<ActionResult> Update(ReviewUpdateVM x)
        {
            var updatedReview = _DbContext.Reviews.Find(x.ReviewID);

            if (updatedReview == null)
            {
                return BadRequest();
            }

            var oldApartmentId = updatedReview.ApartmentId;
            updatedReview.ApartmentId = x.ApartmentId;

            updatedReview.Rating = x.Rating;
            updatedReview.Comment = x.Comment;

            _DbContext.Reviews.Update(updatedReview);
            _DbContext.SaveChanges();

            // Invalidate cache
            await _cacheService.RemoveDataAsync(REVIEW_LIST_CACHE_KEY);
            await _cacheService.RemoveDataAsync($"{REVIEW_DETAIL_CACHE_KEY}{x.ReviewID}");
            await _cacheService.RemoveDataAsync($"{REVIEW_BY_APARTMENT_CACHE_KEY}{oldApartmentId}");
            await _cacheService.RemoveDataAsync($"{REVIEW_BY_APARTMENT_CACHE_KEY}{x.ApartmentId}");
            Console.WriteLine($"Cache invalidated after updating review {x.ReviewID}");

            return Ok(updatedReview);
        }
    }
}
