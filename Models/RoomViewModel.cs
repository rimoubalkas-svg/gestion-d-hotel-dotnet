using System.ComponentModel.DataAnnotations;

namespace HotelManagement.Models
{
    public class RoomViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "ID de la chambre est requis.")]
        [Display(Name = "ID de la chambre")]
        public string RoomId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nom de la chambre est requis.")]
        [Display(Name = "Nom de la chambre")]
        public string RoomName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Prix par nuit est requis.")]
        [Range(1, int.MaxValue, ErrorMessage = "Le prix doit être supérieur à 0")]
        [Display(Name = "Prix par nuit (€)")]
        public int PricePerNight { get; set; }

        [Required(ErrorMessage = "Catégorie est requise.")]
        [Display(Name = "Catégorie")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nom du fichier image est requis.")]
        [Display(Name = "Nom du fichier image")]
        public string Image { get; set; } = string.Empty; // e.g., "room1.jpg"

        [Required]
        [Display(Name = "Statut")]
        public string Status { get; set; } = "available";
    }
}

