using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Services;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace RS1_2024_25.API.Controllers
{

    [ApiController]
    [Route("[controller]/[action]")]
    public class ReviewController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly MyAuthService _authService;


        public ReviewController(ApplicationDbContext _DbContext, MyAuthService authService)
        {
            this._DbContext = _DbContext;
            _authService = authService;
        }



        [HttpGet]

        public ActionResult<List<Review>> Get()
        {
            var reviews = _DbContext.Reviews
                                     .Include(x => x.Apartment)
                                     .Include(x => x.Account)
                                     .ToList();

            if (reviews == null)
            {
                return BadRequest();
            }


            return Ok(reviews);
        }

        [HttpGet("{ReviewID}")]

        public ActionResult<Review> GetById(int ReviewID)
        {
            var reviews = _DbContext.Reviews
                                     .Include(x => x.Apartment)
                                     .Include(x => x.Account)
                                     .FirstOrDefault(a => a.ReviewID == ReviewID);

            if (reviews == null)
            {
                return BadRequest();
            }

            return Ok(reviews);
        }

        [HttpGet("{apartmentId}")]
        public ActionResult<List<Review>> GetByApartment (int apartmentId)
        {
            var reviews = _DbContext.Reviews
                                    .Include(x => x.Apartment)
                                    .Include(x => x.Account)                                               
                                    .Where(x => x.ApartmentId == apartmentId) // Filtriramo recenzije prema ApartmentId
                                    .ToList();

            if (reviews == null || reviews.Count == 0)
            {
                return NotFound(); // Vraća 404 ako nema recenzija za ovaj apartman
            }

            return Ok(reviews); // Vraća recenzije u odgovoru
        }



        [HttpDelete("{ReviewID}")]
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Delete(int ReviewID)
        {
            var review = _DbContext.Reviews.Find(ReviewID);
            var authInfo = _authService.GetAuthInfo();

            if (review == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && review.AccountID != authInfo.UserId)
            {
                return Forbid();
            }

            _DbContext.Reviews.Remove(review);
            _DbContext.SaveChanges();

            return Ok();
        }




        [HttpPost] /// INSERT
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Insert(ReviewInsertVM x)
        {
            var authInfo = _authService.GetAuthInfo();

            var newReview = new Review()
            {
                ApartmentId=x.ApartmentId,
                AccountID = authInfo.UserId,
                Rating =x.Rating,
                Comment=x.Comment
            };

            _DbContext.Reviews.Add(newReview);
            _DbContext.SaveChanges();


            return Ok(newReview);
        }




        [HttpPut] ///UPDATE
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Update(ReviewUpdateVM x)
        {
            var updatedReview = _DbContext.Reviews.Find(x.ReviewID);
            var authInfo = _authService.GetAuthInfo();

            if (updatedReview == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && updatedReview.AccountID != authInfo.UserId)
            {
                return Forbid();
            }

            updatedReview.ApartmentId = x.ApartmentId;
            updatedReview.Rating = x.Rating;
            updatedReview.Comment = x.Comment;

            _DbContext.Reviews.Update(updatedReview);
            _DbContext.SaveChanges();

            return Ok(updatedReview);
        }
    }
}
