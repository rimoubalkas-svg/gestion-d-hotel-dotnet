using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ClientLoginViewModel
    {
        [Required]
        public string? UsernameOrEmail { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string? Password { get; set; }
    }
}

