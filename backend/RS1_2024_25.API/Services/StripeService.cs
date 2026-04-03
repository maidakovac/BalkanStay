using Stripe;

namespace RS1_2024_25.API.Services
{
    public class StripeService
    {
        private readonly IConfiguration _configuration;

    public StripeService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

        public async Task<PaymentIntent> CreatePaymentIntentAsync(
            long amount,
            string currency = "eur",
            string? description = null,
            Dictionary<string, string>? metadata = null)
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
                Metadata = metadata,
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

        public async Task<Refund> RefundPaymentIntentAsync(string paymentIntentId, string? reason = null)
        {
            var service = new RefundService();
            var options = new RefundCreateOptions
            {
                PaymentIntent = paymentIntentId,
                Reason = RefundReasons.RequestedByCustomer,
                Metadata = string.IsNullOrWhiteSpace(reason)
                    ? null
                    : new Dictionary<string, string> { ["reason_details"] = reason }
            };

            return await service.CreateAsync(options);
        }
    }
}
