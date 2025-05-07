using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.Helper.Api;
using RS1_2024_25.API.Services;
using System.Threading;
using System.Threading.Tasks;
using static RS1_2024_25.API.Endpoints.Auth.AuthRegisterEndpoint;

namespace RS1_2024_25.API.Endpoints.Auth
{
    [Route("auth")]
    public class AuthRegisterEndpoint(ApplicationDbContext db, MyAuthService authService) : MyEndpointBaseAsync
        .WithRequest<RegisterRequest>
        .WithActionResult<RegisterResponse>
    {
        [HttpPost("register")]
        public override async Task<ActionResult<RegisterResponse>> HandleAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            var existingUser = await db.Accounts.AnyAsync(u => u.Email == request.Email, cancellationToken);
            if (existingUser)
            {
                return BadRequest(new { Message = "Email is already in use." });
            }

            Account newUser;

            if (request.IsAdmin)
            {
                newUser = new Administrator();
            }
            else if (request.IsOwner)
            {
                newUser = new Owner
                {
                    CreatedAt = DateTime.UtcNow
                };
            }
            else
            {
                newUser = new User
                {
                    CreatedAt = DateTime.UtcNow
                };
            }

            newUser.Username = request.UserName;
            newUser.Email = request.Email;
            newUser.Password = authService.HashPassword(request.Password);
            newUser.FirstName = request.FirstName;
            newUser.LastName = request.LastName;

            var twoFactorAuth = new TwoFactorAuth
            {
                AccountId = newUser.AccountID,
                AuthTokenHash = "",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5)
            };

            newUser.TwoFactorAuth = twoFactorAuth;

            db.Accounts.Add(newUser);
            db.TwoFactorAuths.Add(twoFactorAuth);
            await db.SaveChangesAsync(cancellationToken);

            return new RegisterResponse
            {
                Account = newUser
            };
        }

        public class RegisterRequest
        {
            public required string Email { get; set; }
            public required string Password { get; set; }
            public required string FirstName { get; set; }
            public required string LastName { get; set; }
            public required string UserName { get; set; }

            public bool IsAdmin { get; set; }
            public bool IsOwner { get; set; }
            public bool IsUser { get; set; }
        }

        public class RegisterResponse
        {
            public Account Account { get; set; }
        }
    }
}
