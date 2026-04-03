using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RS1_2024_25.API.Data.Models.Auth;

namespace RS1_2024_25.API.Data.Models
{
    public class ReservationCheckoutSession
    {
        [Key]
        public Guid ReservationCheckoutSessionId { get; set; }

        [ForeignKey(nameof(Account))]
        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        [ForeignKey(nameof(Apartment))]
        public int ApartmentId { get; set; }
        public Apartment Apartment { get; set; } = null!;

        [ForeignKey(nameof(Reservation))]
        public int? ReservationId { get; set; }
        public Reservation? Reservation { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int Nights { get; set; }
        public decimal PricePerNight { get; set; }
        public long TotalAmountInCents { get; set; }

        [MaxLength(8)]
        public string Currency { get; set; } = "eur";

        [MaxLength(128)]
        public string Status { get; set; } = CheckoutSessionStatus.PendingPayment;

        [MaxLength(255)]
        public string? PaymentIntentId { get; set; }

        [MaxLength(1024)]
        public string? LastError { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? RefundedAt { get; set; }
    }

    public static class CheckoutSessionStatus
    {
        public const string PendingPayment = "pending_payment";
        public const string PaymentProcessing = "payment_processing";
        public const string Paid = "paid";
        public const string ReservationCreated = "reservation_created";
        public const string ReservationFailed = "reservation_failed";
        public const string Refunded = "refunded";
        public const string PaymentFailed = "payment_failed";
        public const string Expired = "expired";
        public const string Cancelled = "cancelled";
    }
}
