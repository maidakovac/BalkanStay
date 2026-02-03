using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RS1_2024_25.API.ViewModel
{
    public class ReservationUpdateVM
    {
        [Required(ErrorMessage = "ReservationID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "ReservationID must be greater than 0")]
        public int ReservationID { get; set; }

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
