namespace RS1_2024_25.API.ViewModel
{
    public class CreatePaymentIntentRequest
    {
        public int ApartmentId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}
