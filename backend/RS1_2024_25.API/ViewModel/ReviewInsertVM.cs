using RS1_2024_25.API.Data.Models.Auth;
using RS1_2024_25.API.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RS1_2024_25.API.ViewModel
{
    public class ReviewInsertVM
    {
        public int ApartmentId { get; set; }
      
        public int AccountID { get; set; }     

        [Range(1, 5)]
        public int Rating { get; set; }
        public string Comment { get; set; }
    }
}
