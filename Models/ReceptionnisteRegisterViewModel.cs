using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ReceptionnisteRegisterViewModel
    {
        [Required(ErrorMessage = "ID Réceptionniste is required.")]
        [Display(Name = "ID Réceptionniste")]
        public string? ReceptionnisteId { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }
    }
}

