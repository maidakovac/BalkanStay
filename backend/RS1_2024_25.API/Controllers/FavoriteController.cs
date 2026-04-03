using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.ViewModel;
using RS1_2024_25.API.Services;


namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    
    public class FavoriteController : ControllerBase
    {
        private readonly ApplicationDbContext _DbContext;
        private readonly MyAuthService _authService;


        public FavoriteController(ApplicationDbContext _DbContext, MyAuthService authService)
        {
            this._DbContext = _DbContext;
            _authService = authService;
        }



        [HttpGet]

        public ActionResult<List<Favorite>> Get()
        {
            var favorites = _DbContext.Favorites
                                        .Include(x => x.Account)
                                        .Include(x => x.Apartment)
                                            .ThenInclude(y => y.City)
                                                .ThenInclude(z => z.Country)
                                        .ToList();

            if (favorites == null)
            {
                return BadRequest();
            }


            return Ok(favorites);
        }
        [HttpGet("{FavoriteID}")]

        public ActionResult<Favorite> GetById(int FavoriteID)
        {
            var favorites = _DbContext.Favorites
                                        .Include(x => x.Account)
                                        .Include(x => x.Apartment)
                                            .ThenInclude(y => y.City)
                                                .ThenInclude(z => z.Country)
                                        .FirstOrDefault(a => a.FavoriteID == FavoriteID);

            if (favorites == null)
            {
                return BadRequest();
            }

            return Ok(favorites);
        }




        [HttpDelete("{FavoriteID}")]
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Delete(int FavoriteID)
        {
            var favorite = _DbContext.Favorites.Find(FavoriteID);
            var authInfo = _authService.GetAuthInfo();

            if (favorite == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && favorite.AccountID != authInfo.UserId)
            {
                return Forbid();
            }

            _DbContext.Favorites.Remove(favorite);
            _DbContext.SaveChanges();

            return Ok();
        }




        [HttpPost] /// INSERT
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Insert(FavoriteInsertVM favorite)
        {
            var authInfo = _authService.GetAuthInfo();

            var newFavorite = new Favorite()
            {
                AccountID = authInfo.UserId,
                ApartmentId =favorite.ApartmentId
            };

            _DbContext.Favorites.Add(newFavorite);
            _DbContext.SaveChanges();


            return Ok(newFavorite);
        }




        [HttpPut] ///UPDATE
        [MyAuthorization(isAdmin: false, isOwner: false)]

        public ActionResult Update(FavoriteUpdateVM favorite)
        {
            var updatedFavorite = _DbContext.Favorites.Find(favorite.FavoriteID);
            var authInfo = _authService.GetAuthInfo();

            if (updatedFavorite == null)
            {
                return BadRequest();
            }

            if (!authInfo.IsAdmin && updatedFavorite.AccountID != authInfo.UserId)
            {
                return Forbid();
            }

            updatedFavorite.ApartmentId = favorite.ApartmentId;

            _DbContext.Favorites.Update(updatedFavorite);
            _DbContext.SaveChanges();

            return Ok(updatedFavorite);
        }
    }
}
