using System.ComponentModel.DataAnnotations;

namespace RS1_2024_25.API.ViewModel
{
    public class ReviewUpdateVM
    {
        public int ReviewID { get; set; }
        public int ApartmentId { get; set; }

        public int AccountID { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }
        public string Comment { get; set; }
    }
}
