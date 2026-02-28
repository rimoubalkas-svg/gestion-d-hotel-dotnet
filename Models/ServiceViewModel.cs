using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class ServiceViewModel
    {
        public int? Id { get; set; }

        public string ServiceId { get; set; } = string.Empty; // Auto-generated, not required in form

        [Required(ErrorMessage = "Nom du service est requis.")]
        [Display(Name = "Nom du service")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description est requise.")]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Prix est requis.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le prix doit être supérieur à 0")]
        [Display(Name = "Prix (€)")]
        public decimal Price { get; set; }

        public string Image { get; set; } = string.Empty;
    }
}

