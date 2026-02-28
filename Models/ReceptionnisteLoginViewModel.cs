using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ReceptionnisteLoginViewModel
    {
        [Required(ErrorMessage = "Email ou ID Réceptionniste est requis.")]
        [Display(Name = "Email ou ID Réceptionniste")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mot de passe est requis.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;
    }
}

