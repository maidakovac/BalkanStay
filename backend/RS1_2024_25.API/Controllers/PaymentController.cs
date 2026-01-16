using Microsoft.AspNetCore.Mvc;
using RS1_2024_25.API.Services;
using RS1_2024_25.API.ViewModel;

namespace RS1_2024_25.API.Controllers
{
    [ApiController]
    [Route("[controller]/[action]")]
    public class PaymentController : ControllerBase
    {
        private readonly StripeService _stripeService;
        private readonly IConfiguration _configuration;

        public PaymentController(StripeService stripeService, IConfiguration configuration)
        {
            _stripeService = stripeService;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentRequest request)
        {
            try
            {
                
                if (request == null)
                {
                    return BadRequest(new { error = "Request body is required." });
                }

                if (request.Amount <= 0)
                {
                    return BadRequest(new { error = "Amount must be greater than 0." });
                }

                if (request.ApartmentId <= 0)
                {
                    return BadRequest(new { error = "ApartmentId must be greater than 0." });
                }

                
                var stripeApiKey = _configuration["Stripe:SecretKey"];
                if (string.IsNullOrEmpty(stripeApiKey) || stripeApiKey.Contains("YourTestKeyHere"))
                {
                    return BadRequest(new { error = "Stripe API key is not configured. Please add your Stripe secret key to appsettings.json." });
                }

                
                long amountInCents = (long)(request.Amount * 100);
                
                if (amountInCents < 50) 
                {
                    return BadRequest(new { error = "Amount is too small. Minimum payment is 0.50 EUR." });
                }
                
                var description = $"Reservation payment for apartment ID: {request.ApartmentId}";
                
                var paymentIntent = await _stripeService.CreatePaymentIntentAsync(
                    amountInCents,
                    "eur",
                    description
                );

                var publishableKey = _configuration["Stripe:PublishableKey"];
                if (string.IsNullOrEmpty(publishableKey))
                {
                    return BadRequest(new { error = "Stripe publishable key is not configured." });
                }

                return Ok(new
                {
                    clientSecret = paymentIntent.ClientSecret,
                    paymentIntentId = paymentIntent.Id,
                    publishableKey = publishableKey
                });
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
            catch (Exception ex)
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
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "An error occurred while getting payment status." });
            }
        }
    }
}

