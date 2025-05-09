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
            try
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
                else if (request.IsUser)
                {
                    newUser = new User
                    {
                        CreatedAt = DateTime.UtcNow
                    };
                }
                else
                {
                    return BadRequest(new { Message = "Invalid role selected." });
                }

                newUser.Username = request.UserName;
                newUser.Email = request.Email;
                newUser.Password = authService.HashPassword(request.Password);
                newUser.FirstName = request.FirstName;
                newUser.LastName = request.LastName;

                // 1. Save user to get AccountID
                db.Accounts.Add(newUser);
                await db.SaveChangesAsync(cancellationToken);

                // 2. Now that ID exists, create 2FA
                var twoFactorAuth = new TwoFactorAuth
                {
                    AccountId = newUser.AccountID,
                    AuthTokenHash = "",
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(5)
                };

                newUser.TwoFactorAuth = twoFactorAuth;
                db.TwoFactorAuths.Add(twoFactorAuth);

                // 3. Save 2FA
                await db.SaveChangesAsync(cancellationToken);

                return new RegisterResponse
                {
                    Account = newUser
                };
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Server error: " + ex.Message });
            }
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
