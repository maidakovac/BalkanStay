using System.ComponentModel.DataAnnotations;

namespace RS1_2024_25.API.ViewModel
{
    public class ReservationInsertVM
    {
        [Required(ErrorMessage = "AccountID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "AccountID must be greater than 0")]
        public int AccountID { get; set; }

        [Required(ErrorMessage = "ApartmentId is required")]
        [Range(1, int.MaxValue, ErrorMessage = "ApartmentId must be greater than 0")]
        public int ApartmentId { get; set; }

        [Required(ErrorMessage = "StartDate is required")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "EndDate is required")]
        public DateTime EndDate { get; set; }

        public bool Status { get; set; }
    }
}
