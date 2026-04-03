namespace RS1_2024_25.API.ViewModel
{
    public class CheckoutStatusResponse
    {
        public Guid CheckoutSessionId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "eur";
        public int Nights { get; set; }
        public decimal PricePerNight { get; set; }
        public int? ReservationId { get; set; }
        public string? ApartmentName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? LastError { get; set; }
    }
}
