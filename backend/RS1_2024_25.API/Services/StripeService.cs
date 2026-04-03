using Stripe;

namespace RS1_2024_25.API.Services
{
    public class StripeService
    {
        private readonly Lazy<PaymentIntentService> _paymentIntentService;
        private readonly Lazy<RefundService> _refundService;

        public StripeService(Lazy<PaymentIntentService> paymentIntentService, Lazy<RefundService> refundService)
        {
            _paymentIntentService = paymentIntentService;
            _refundService = refundService;
        }

        public async Task<PaymentIntent> CreatePaymentIntentAsync(
            long amount,
            string currency = "eur",
            string? description = null,
            Dictionary<string, string>? metadata = null)
        {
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

            return await _paymentIntentService.Value.CreateAsync(options);
        }

        public async Task<PaymentIntent> ConfirmPaymentIntentAsync(string paymentIntentId, string paymentMethodId)
        {
            var options = new PaymentIntentConfirmOptions
            {
                PaymentMethod = paymentMethodId,
            };

            return await _paymentIntentService.Value.ConfirmAsync(paymentIntentId, options);
        }

        public async Task<PaymentIntent> GetPaymentIntentAsync(string paymentIntentId)
        {
            return await _paymentIntentService.Value.GetAsync(paymentIntentId);
        }

        public async Task<Refund> RefundPaymentIntentAsync(string paymentIntentId, string? reason = null)
        {
            var options = new RefundCreateOptions
            {
                PaymentIntent = paymentIntentId,
                Reason = RefundReasons.RequestedByCustomer,
                Metadata = string.IsNullOrWhiteSpace(reason)
                    ? null
                    : new Dictionary<string, string> { ["reason_details"] = reason }
            };

            return await _refundService.Value.CreateAsync(options);
        }
    }
}
