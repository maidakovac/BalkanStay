using Stripe;
using Stripe.Checkout;

namespace RS1_2024_25.API.Services
{
    public class StripeService
    {
        private readonly IConfiguration _configuration;

    public StripeService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

        public async Task<PaymentIntent> CreatePaymentIntentAsync(long amount, string currency = "eur", string description = null)
        {
            
            var apiKey = _configuration["Stripe:SecretKey"];
            if (!string.IsNullOrEmpty(apiKey) && !apiKey.Contains("YourTestKeyHere"))
            {
                StripeConfiguration.ApiKey = apiKey;
            }

            var options = new PaymentIntentCreateOptions
            {
                Amount = amount,
                Currency = currency,
                Description = description,
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true,
                },
            };

            var service = new PaymentIntentService();
            return await service.CreateAsync(options);
        }

        public async Task<PaymentIntent> ConfirmPaymentIntentAsync(string paymentIntentId, string paymentMethodId)
        {
            var options = new PaymentIntentConfirmOptions
            {
                PaymentMethod = paymentMethodId,
            };

            var service = new PaymentIntentService();
            return await service.ConfirmAsync(paymentIntentId, options);
        }

        public async Task<PaymentIntent> GetPaymentIntentAsync(string paymentIntentId)
        {
            var service = new PaymentIntentService();
            return await service.GetAsync(paymentIntentId);
        }
    }
}

