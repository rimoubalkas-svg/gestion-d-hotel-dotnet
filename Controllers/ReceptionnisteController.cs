using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;
using HotelManagement.Data;
using System.Text.Json;

namespace HotelManagement.Controllers
{
    public class ReceptionnisteController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public ReceptionnisteController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(ReceptionnisteLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Try to find user by email or username
            ApplicationUser? user = null;
            if (model.UsernameOrEmail.Contains("@"))
            {
                user = await _userManager.FindByEmailAsync(model.UsernameOrEmail);
            }
            else
            {
                user = await _userManager.FindByNameAsync(model.UsernameOrEmail);
            }

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Email/ID ou mot de passe incorrect.");
                return View(model);
            }

            // Check if user is in Receptionniste role
            var roles = await _userManager.GetRolesAsync(user);
            if (!roles.Contains("Receptionniste"))
            {
                ModelState.AddModelError(string.Empty, "Vous n'avez pas l'autorisation d'accéder à cette page.");
                return View(model);
            }

            // Attempt to sign in
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, false, lockoutOnFailure: false);
            if (result.Succeeded)
            {
                // Clear session data from previous sessions
                HttpContext.Session.Clear();
                
                return RedirectToAction("Dashboard", "Receptionniste");
            }

            ModelState.AddModelError(string.Empty, "Email/ID ou mot de passe incorrect.");
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> Dashboard()
        {
            // Count unconfirmed support requests
            var unconfirmedCount = await _context.SupportRequests
                .Where(sr => !sr.IsConfirmed)
                .CountAsync();
            
            ViewBag.UnconfirmedSupportRequestsCount = unconfirmedCount;
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> GestionReservations(string? searchClient = null)
        {
            var query = _context.Reservations
                .Where(r => r.Status == "Active")
                .AsQueryable();

            // Filter by client name or email
            if (!string.IsNullOrEmpty(searchClient))
            {
                query = query.Where(r => 
                    (r.UserName != null && r.UserName.Contains(searchClient)) ||
                    (r.UserEmail != null && r.UserEmail.Contains(searchClient)) ||
                    (r.BookingReference != null && r.BookingReference.Contains(searchClient))
                );
            }

            var reservations = await query.OrderByDescending(r => r.CheckInDate).ToListAsync();

            ViewBag.Reservations = reservations;
            ViewBag.SearchClient = searchClient;

            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> ModifierReservation(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Réservation non trouvée.";
                return RedirectToAction("GestionReservations", "Receptionniste");
            }

            ViewBag.Reservation = reservation;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Receptionniste")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModifierReservation(int id, DateTime checkInDate, DateTime checkOutDate, string? duringStayNotes)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Réservation non trouvée.";
                return RedirectToAction("GestionReservations", "Receptionniste");
            }

            // Validate dates
            if (checkOutDate <= checkInDate)
            {
                ModelState.AddModelError(string.Empty, "La date de check-out doit être après la date de check-in.");
                ViewBag.Reservation = reservation;
                return View();
            }

            // Calculate nights
            var nights = (checkOutDate - checkInDate).Days;
            
            // Calculate total amount
            reservation.CheckInDate = checkInDate;
            reservation.CheckOutDate = checkOutDate;
            reservation.Nights = nights;
            reservation.TotalAmount = reservation.PricePerNight * nights;
            reservation.DuringStayNotes = duringStayNotes;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Réservation {reservation.BookingReference} modifiée avec succès.";
            return RedirectToAction("GestionReservations", "Receptionniste");
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> DisponibiliteChambres()
        {
            var rooms = await _context.Rooms.OrderBy(r => r.RoomId).ToListAsync();
            return View(rooms);
        }

        [HttpPost]
        [Authorize(Roles = "Receptionniste")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatutChambre(int id, string status)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                TempData["ErrorMessage"] = "Chambre non trouvée.";
                return RedirectToAction("DisponibiliteChambres", "Receptionniste");
            }

            // Validate status
            if (status != "available" && status != "occupied" && status != "maintenance")
            {
                TempData["ErrorMessage"] = "Statut invalide.";
                return RedirectToAction("DisponibiliteChambres", "Receptionniste");
            }

            room.Status = status;
            await _context.SaveChangesAsync();

            string statusFrench = status == "available" ? "Disponible" : (status == "occupied" ? "Occupée" : "En maintenance");
            TempData["SuccessMessage"] = $"Statut de la chambre {room.RoomName} changé en {statusFrench}.";
            return RedirectToAction("DisponibiliteChambres", "Receptionniste");
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> MonProfil()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Utilisateur non trouvé.";
                return RedirectToAction("Dashboard", "Receptionniste");
            }

            ViewBag.User = user;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Receptionniste")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MonProfil(string? username, string? email, string? currentPassword, string? newPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Utilisateur non trouvé.";
                return RedirectToAction("Dashboard", "Receptionniste");
            }

            bool hasChanges = false;

            // Update username
            if (!string.IsNullOrEmpty(username) && username != user.UserName)
            {
                var usernameCheck = await _userManager.FindByNameAsync(username);
                if (usernameCheck != null && usernameCheck.Id != user.Id)
                {
                    TempData["ErrorMessage"] = "Ce nom d'utilisateur est déjà utilisé.";
                    ViewBag.User = user;
                    return View();
                }
                user.UserName = username;
                hasChanges = true;
            }

            // Update email
            if (!string.IsNullOrEmpty(email) && email != user.Email)
            {
                var emailCheck = await _userManager.FindByEmailAsync(email);
                if (emailCheck != null && emailCheck.Id != user.Id)
                {
                    TempData["ErrorMessage"] = "Cet email est déjà utilisé.";
                    ViewBag.User = user;
                    return View();
                }
                user.Email = email;
                hasChanges = true;
            }

            // Update password if provided
            if (!string.IsNullOrEmpty(currentPassword) && !string.IsNullOrEmpty(newPassword))
            {
                var passwordCheck = await _signInManager.CheckPasswordSignInAsync(user, currentPassword, false);
                if (!passwordCheck.Succeeded)
                {
                    TempData["ErrorMessage"] = "Mot de passe actuel incorrect.";
                    ViewBag.User = user;
                    return View();
                }

                var changePasswordResult = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
                if (!changePasswordResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Erreur lors du changement de mot de passe.";
                    ViewBag.User = user;
                    return View();
                }
            }

            if (hasChanges)
            {
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Erreur lors de la mise à jour du profil.";
                    ViewBag.User = user;
                    return View();
                }
            }

            TempData["SuccessMessage"] = "Profil mis à jour avec succès.";
            ViewBag.User = user;
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Receptionniste")]
        public async Task<IActionResult> SupportRequests()
        {
            var requests = await _context.SupportRequests
                .OrderByDescending(sr => sr.CreatedAt)
                .ToListAsync();
            
            ViewBag.SupportRequests = requests;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Receptionniste")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmerDemande(int id)
        {
            var request = await _context.SupportRequests.FindAsync(id);
            if (request == null)
            {
                TempData["ErrorMessage"] = "Demande non trouvée.";
                return RedirectToAction("SupportRequests", "Receptionniste");
            }

            var receptionniste = await _userManager.GetUserAsync(User);
            request.IsConfirmed = true;
            request.ConfirmedAt = DateTime.Now;
            request.ConfirmedBy = receptionniste?.UserName ?? receptionniste?.Email ?? "Unknown";
            request.IsReadByClient = false; // Mark as unread for the client

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Demande confirmée avec succès.";
            return RedirectToAction("SupportRequests", "Receptionniste");
        }

        [HttpPost]
        [Authorize(Roles = "Receptionniste")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "Vous avez été déconnecté avec succès.";
            return RedirectToAction("Index", "Home");
        }
    }
}
