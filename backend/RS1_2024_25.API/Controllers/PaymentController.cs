using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Data.Models;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;
using Stripe;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class PaymentController : ControllerBase
    {
        private readonly StripeService _stripeService;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _dbContext;
        private readonly MyAuthService _authService;
        private readonly ReservationCheckoutService _checkoutService;

        public PaymentController(
            StripeService stripeService,
            IConfiguration configuration,
            ApplicationDbContext dbContext,
            MyAuthService authService,
            ReservationCheckoutService checkoutService)
        {
            _stripeService = stripeService;
            _configuration = configuration;
            _dbContext = dbContext;
            _authService = authService;
            _checkoutService = checkoutService;
        }

        [HttpPost]
        [MyAuthorization(isAdmin: false, isOwner: false)]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentRequest request, CancellationToken cancellationToken)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new { error = "Request body is required." });
                }

                if (request.ApartmentId <= 0)
                {
                    return BadRequest(new { error = "ApartmentId must be greater than 0." });
                }

                var authInfo = _authService.GetAuthInfo();
                if (!authInfo.IsLoggedIn)
                {
                    return Unauthorized();
                }

                var stripeApiKey = _configuration["Stripe:SecretKey"];
                if (string.IsNullOrWhiteSpace(stripeApiKey) || stripeApiKey.Contains("YourTestKeyHere"))
                {
                    return BadRequest(new { error = "Stripe API key is not configured. Please add your Stripe secret key to appsettings.json." });
                }

                var apartment = await _checkoutService.GetApartmentOrThrowAsync(request.ApartmentId, cancellationToken);
                var (startDate, endDate, nights) = ReservationCheckoutService.NormalizeStay(request.StartDate, request.EndDate);
                await _checkoutService.EnsureAvailabilityAsync(request.ApartmentId, startDate, endDate, cancellationToken);

                var amountInCents = ReservationCheckoutService.CalculateTotalAmountInCents(apartment.PricePerNight, nights);
                if (amountInCents < 50)
                {
                    return BadRequest(new { error = "Amount is too small. Minimum payment is 0.50 EUR." });
                }

                var checkoutSession = new ReservationCheckoutSession
                {
                    ReservationCheckoutSessionId = Guid.NewGuid(),
                    AccountId = authInfo.UserId,
                    ApartmentId = apartment.ApartmentId,
                    StartDate = startDate,
                    EndDate = endDate,
                    Nights = nights,
                    PricePerNight = apartment.PricePerNight,
                    TotalAmountInCents = amountInCents,
                    Currency = "eur",
                    Status = CheckoutSessionStatus.PendingPayment,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(30)
                };

                var description = $"Reservation payment for apartment {apartment.Name} ({startDate:yyyy-MM-dd} - {endDate:yyyy-MM-dd})";
                var paymentIntent = await _stripeService.CreatePaymentIntentAsync(
                    amountInCents,
                    "eur",
                    description,
                    new Dictionary<string, string>
                    {
                        ["checkoutSessionId"] = checkoutSession.ReservationCheckoutSessionId.ToString(),
                        ["accountId"] = authInfo.UserId.ToString(),
                        ["apartmentId"] = apartment.ApartmentId.ToString(),
                        ["startDate"] = startDate.ToString("yyyy-MM-dd"),
                        ["endDate"] = endDate.ToString("yyyy-MM-dd")
                    }
                );

                checkoutSession.PaymentIntentId = paymentIntent.Id;
                checkoutSession.Status = paymentIntent.Status == "requires_payment_method"
                    ? CheckoutSessionStatus.PendingPayment
                    : CheckoutSessionStatus.PaymentProcessing;

                _dbContext.ReservationCheckoutSessions.Add(checkoutSession);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var publishableKey = _configuration["Stripe:PublishableKey"];
                if (string.IsNullOrWhiteSpace(publishableKey))
                {
                    return BadRequest(new { error = "Stripe publishable key is not configured." });
                }

                return Ok(new
                {
                    clientSecret = paymentIntent.ClientSecret,
                    paymentIntentId = paymentIntent.Id,
                    publishableKey = publishableKey,
                    checkoutSessionId = checkoutSession.ReservationCheckoutSessionId,
                    amount = amountInCents / 100m,
                    currency = checkoutSession.Currency,
                    nights,
                    pricePerNight = apartment.PricePerNight
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Stripe.StripeException ex)
            {
                return BadRequest(new { error = $"Stripe error: {ex.Message}", stripeError = ex.StripeError?.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"An error occurred while creating payment intent: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentRequest request)
        {
            try
            {
                var paymentIntent = await _stripeService.ConfirmPaymentIntentAsync(
                    request.PaymentIntentId,
                    request.PaymentMethodId
                );

                return Ok(new
                {
                    status = paymentIntent.Status,
                    paymentIntentId = paymentIntent.Id
                });
            }
            catch (Stripe.StripeException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { error = "An error occurred while confirming payment." });
            }
        }

        [HttpGet("{paymentIntentId}")]
        public async Task<IActionResult> GetPaymentStatus(string paymentIntentId)
        {
            try
            {
                var paymentIntent = await _stripeService.GetPaymentIntentAsync(paymentIntentId);
                
                return Ok(new
                {
                    status = paymentIntent.Status,
                    paymentIntentId = paymentIntent.Id,
                    amount = paymentIntent.Amount / 100.0m,
                    currency = paymentIntent.Currency
                });
            }
            catch (Stripe.StripeException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { error = "An error occurred while getting payment status." });
            }
        }

        [HttpGet("{checkoutSessionId:guid}")]
        [MyAuthorization(isAdmin: false, isOwner: false)]
        public async Task<IActionResult> GetCheckoutStatus(Guid checkoutSessionId, CancellationToken cancellationToken)
        {
            var authInfo = _authService.GetAuthInfo();
            var checkoutSession = await _dbContext.ReservationCheckoutSessions
                .Include(x => x.Apartment)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ReservationCheckoutSessionId == checkoutSessionId, cancellationToken);

            if (checkoutSession == null)
            {
                return NotFound(new { error = "Checkout session not found." });
            }

            if (!authInfo.IsAdmin && checkoutSession.AccountId != authInfo.UserId)
            {
                return Forbid();
            }

            var response = new CheckoutStatusResponse
            {
                CheckoutSessionId = checkoutSession.ReservationCheckoutSessionId,
                Status = checkoutSession.Status,
                Amount = checkoutSession.TotalAmountInCents / 100m,
                Currency = checkoutSession.Currency,
                Nights = checkoutSession.Nights,
                PricePerNight = checkoutSession.PricePerNight,
                ReservationId = checkoutSession.ReservationId,
                ApartmentName = checkoutSession.Apartment?.Name,
                StartDate = checkoutSession.StartDate,
                EndDate = checkoutSession.EndDate,
                LastError = checkoutSession.LastError
            };

            return Ok(response);
        }

        [HttpPost]
        public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
        {
            var webhookSecret = _configuration["Stripe:WebhookSecret"];
            if (string.IsNullOrWhiteSpace(webhookSecret))
            {
                return StatusCode(500, new { error = "Stripe webhook secret is not configured." });
            }

            string json;
            using (var reader = new StreamReader(Request.Body))
            {
                json = await reader.ReadToEndAsync(cancellationToken);
            }

            try
            {
                var stripeSignature = Request.Headers["Stripe-Signature"];
                var stripeEvent = EventUtility.ConstructEvent(json, stripeSignature, webhookSecret);

                if (stripeEvent.Data.Object is PaymentIntent paymentIntent)
                {
                    switch (stripeEvent.Type)
                    {
                        case EventTypes.PaymentIntentSucceeded:
                            await HandlePaymentIntentSucceededAsync(paymentIntent, cancellationToken);
                            break;
                        case EventTypes.PaymentIntentPaymentFailed:
                            await UpdateCheckoutSessionStatusAsync(paymentIntent.Id, CheckoutSessionStatus.PaymentFailed, paymentIntent.LastPaymentError?.Message, cancellationToken);
                            break;
                        case EventTypes.PaymentIntentCanceled:
                            await UpdateCheckoutSessionStatusAsync(paymentIntent.Id, CheckoutSessionStatus.Cancelled, null, cancellationToken);
                            break;
                    }
                }

                return Ok();
            }
            catch (StripeException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        private async Task HandlePaymentIntentSucceededAsync(PaymentIntent paymentIntent, CancellationToken cancellationToken)
        {
            if (!paymentIntent.Metadata.TryGetValue("checkoutSessionId", out var checkoutSessionIdRaw) ||
                !Guid.TryParse(checkoutSessionIdRaw, out var checkoutSessionId))
            {
                return;
            }

            ReservationCheckoutSession? checkoutSession;
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            checkoutSession = await _dbContext.ReservationCheckoutSessions
                .FirstOrDefaultAsync(x => x.ReservationCheckoutSessionId == checkoutSessionId, cancellationToken);

            if (checkoutSession == null)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            if (checkoutSession.Status == CheckoutSessionStatus.ReservationCreated)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            checkoutSession.PaidAt = DateTime.UtcNow;
            checkoutSession.Status = CheckoutSessionStatus.Paid;
            checkoutSession.LastError = null;

            if (paymentIntent.AmountReceived != checkoutSession.TotalAmountInCents ||
                !string.Equals(paymentIntent.Currency, checkoutSession.Currency, StringComparison.OrdinalIgnoreCase))
            {
                checkoutSession.Status = CheckoutSessionStatus.ReservationFailed;
                checkoutSession.LastError = "Captured amount does not match the expected reservation total.";
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await RefundAndMarkAsync(checkoutSession.ReservationCheckoutSessionId, paymentIntent.Id, checkoutSession.LastError, cancellationToken);
                return;
            }

            var overlappingReservationExists = await _dbContext.Reservations.AnyAsync(r =>
                r.ApartmentId == checkoutSession.ApartmentId &&
                r.Status &&
                !(r.EndDate <= checkoutSession.StartDate || r.StartDate >= checkoutSession.EndDate) &&
                !(r.EndDate == checkoutSession.StartDate || r.StartDate == checkoutSession.EndDate), cancellationToken);

            if (overlappingReservationExists)
            {
                checkoutSession.Status = CheckoutSessionStatus.ReservationFailed;
                checkoutSession.LastError = "Apartment is no longer available for the selected dates.";
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await RefundAndMarkAsync(checkoutSession.ReservationCheckoutSessionId, paymentIntent.Id, checkoutSession.LastError, cancellationToken);
                return;
            }

            var reservation = new Reservation
            {
                AccountID = checkoutSession.AccountId,
                ApartmentId = checkoutSession.ApartmentId,
                StartDate = checkoutSession.StartDate,
                EndDate = checkoutSession.EndDate,
                Status = true
            };

            _dbContext.Reservations.Add(reservation);
            await _dbContext.SaveChangesAsync(cancellationToken);

            checkoutSession.ReservationId = reservation.ReservationID;
            checkoutSession.Status = CheckoutSessionStatus.ReservationCreated;
            checkoutSession.CompletedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task UpdateCheckoutSessionStatusAsync(string paymentIntentId, string status, string? lastError, CancellationToken cancellationToken)
        {
            var checkoutSession = await _dbContext.ReservationCheckoutSessions
                .FirstOrDefaultAsync(x => x.PaymentIntentId == paymentIntentId, cancellationToken);

            if (checkoutSession == null || checkoutSession.Status == CheckoutSessionStatus.ReservationCreated)
            {
                return;
            }

            checkoutSession.Status = status;
            checkoutSession.LastError = lastError;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        private async Task RefundAndMarkAsync(Guid checkoutSessionId, string paymentIntentId, string? reason, CancellationToken cancellationToken)
        {
            try
            {
                await _stripeService.RefundPaymentIntentAsync(paymentIntentId, reason);

                var checkoutSession = await _dbContext.ReservationCheckoutSessions
                    .FirstOrDefaultAsync(x => x.ReservationCheckoutSessionId == checkoutSessionId, cancellationToken);

                if (checkoutSession == null)
                {
                    return;
                }

                checkoutSession.Status = CheckoutSessionStatus.Refunded;
                checkoutSession.RefundedAt = DateTime.UtcNow;
                checkoutSession.LastError = reason;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                var checkoutSession = await _dbContext.ReservationCheckoutSessions
                    .FirstOrDefaultAsync(x => x.ReservationCheckoutSessionId == checkoutSessionId, cancellationToken);

                if (checkoutSession == null)
                {
                    return;
                }

                checkoutSession.LastError = $"{reason} Refund attempt failed and must be handled manually.";
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
