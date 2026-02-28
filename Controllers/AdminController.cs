using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;
using HotelManagement.Data;

namespace HotelManagement.Controllers
{
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AdminController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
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
        public async Task<IActionResult> Login(AdminLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Try to find user by username or email
            var user = await _userManager.FindByNameAsync(model.UsernameOrEmail!) 
                ?? await _userManager.FindByEmailAsync(model.UsernameOrEmail!);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Check if user is in Admin role
            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Attempt to sign in
            var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password!, false, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Dashboard()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult GestionReceptionnistes()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GestionReceptionnistes(ReceptionnisteRegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if email already exists
            if (await _userManager.FindByEmailAsync(model.Email!) != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Email already exists.");
                return View(model);
            }

            // Check if username (ReceptionnisteId) already exists
            if (await _userManager.FindByNameAsync(model.ReceptionnisteId!) != null)
            {
                ModelState.AddModelError(nameof(model.ReceptionnisteId), "ID Réceptionniste already exists.");
                return View(model);
            }

            // Create new receptionist user
            var receptionnisteUser = new ApplicationUser
            {
                UserName = model.ReceptionnisteId,
                Email = model.Email,
                EmailConfirmed = true,
                CreatedAt = DateTime.Now
            };

            var result = await _userManager.CreateAsync(receptionnisteUser, model.Password!);

            if (result.Succeeded)
            {
                // Add user to Receptionniste role
                await _userManager.AddToRoleAsync(receptionnisteUser, "Receptionniste");

                TempData["SuccessMessage"] = "Réceptionniste account created successfully!";
                return RedirectToAction("GestionReceptionnistes", "Admin");
            }

            // If we got this far, something failed
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ListeUtilisateurs()
        {
            var users = await _userManager.Users.ToListAsync();
            var userList = new List<UserWithRoleViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "No Role";

                userList.Add(new UserWithRoleViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName ?? "",
                    Email = user.Email ?? "",
                    Role = role,
                    CreatedAt = user.CreatedAt
                });
            }

            // Filter out Admin users from the list (only show Clients and Receptionnistes)
            userList = userList.Where(u => u.Role != "Admin").OrderBy(u => u.Role).ThenBy(u => u.UserName).ToList();

            ViewBag.Users = userList;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "User ID is required.";
                return RedirectToAction("ListeUtilisateurs", "Admin");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("ListeUtilisateurs", "Admin");
            }

            // Prevent deleting admin users
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["ErrorMessage"] = "Cannot delete admin users.";
                return RedirectToAction("ListeUtilisateurs", "Admin");
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "User account deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error deleting user account.";
            }

            return RedirectToAction("ListeUtilisateurs", "Admin");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GestionChambres()
        {
            var rooms = await _context.Rooms.OrderBy(r => r.RoomId).ToListAsync();
            return View(rooms);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult AjouterChambre()
        {
            return View(new RoomViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterChambre(RoomViewModel model, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if RoomId already exists
            if (await _context.Rooms.AnyAsync(r => r.RoomId == model.RoomId))
            {
                ModelState.AddModelError(nameof(model.RoomId), "Cette ID de chambre existe déjà.");
                return View(model);
            }

            string imageFileName = model.Image ?? "default.jpg";

            // Handle file upload
            if (imageFile != null && imageFile.Length > 0)
            {
                var fileExtension = Path.GetExtension(imageFile.FileName);

                // Generate unique filename
                imageFileName = $"{model.RoomId}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", imageFileName);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }
            }

            var room = new Room
            {
                RoomId = model.RoomId,
                RoomName = model.RoomName,
                PricePerNight = model.PricePerNight,
                Category = model.Category,
                Image = imageFileName,
                Status = model.Status,
                CreatedAt = DateTime.Now
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chambre ajoutée avec succès!";
            return RedirectToAction("GestionChambres", "Admin");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ModifierChambre(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                TempData["ErrorMessage"] = "Chambre non trouvée.";
                return RedirectToAction("GestionChambres", "Admin");
            }

            var model = new RoomViewModel
            {
                Id = room.Id,
                RoomId = room.RoomId,
                RoomName = room.RoomName,
                PricePerNight = room.PricePerNight,
                Category = room.Category,
                Image = room.Image,
                Status = room.Status
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModifierChambre(RoomViewModel model, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var room = await _context.Rooms.FindAsync(model.Id);
            if (room == null)
            {
                TempData["ErrorMessage"] = "Chambre non trouvée.";
                return RedirectToAction("GestionChambres", "Admin");
            }

            // Check if RoomId already exists for another room
            if (await _context.Rooms.AnyAsync(r => r.RoomId == model.RoomId && r.Id != model.Id))
            {
                ModelState.AddModelError(nameof(model.RoomId), "Cette ID de chambre existe déjà.");
                return View(model);
            }

            // Handle file upload if a new image is provided
            if (imageFile != null && imageFile.Length > 0)
            {
                var fileExtension = Path.GetExtension(imageFile.FileName);

                // Generate unique filename
                var imageFileName = $"{model.RoomId}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", imageFileName);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                // Delete old image if it exists and is different
                if (!string.IsNullOrEmpty(room.Image) && room.Image != imageFileName)
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", room.Image);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                // Save new file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                room.Image = imageFileName;
            }
            else
            {
                // Keep existing image
                room.Image = model.Image ?? room.Image;
            }

            room.RoomId = model.RoomId;
            room.RoomName = model.RoomName;
            room.PricePerNight = model.PricePerNight;
            room.Category = model.Category;
            room.Status = model.Status;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chambre modifiée avec succès!";
            return RedirectToAction("GestionChambres", "Admin");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SupprimerChambre(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                TempData["ErrorMessage"] = "Chambre non trouvée.";
                return RedirectToAction("GestionChambres", "Admin");
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chambre supprimée avec succès!";
            return RedirectToAction("GestionChambres", "Admin");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatutChambre(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                TempData["ErrorMessage"] = "Chambre non trouvée.";
                return RedirectToAction("GestionChambres", "Admin");
            }

            room.Status = room.Status == "available" ? "maintenance" : "available";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Statut de la chambre changé en {(room.Status == "available" ? "Disponible" : "En maintenance")}.";
            return RedirectToAction("GestionChambres", "Admin");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GestionServices()
        {
            var services = await _context.Services.OrderBy(s => s.ServiceId).ToListAsync();
            return View(services);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult AjouterService()
        {
            return View(new ServiceViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterService(ServiceViewModel model, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Generate ServiceId from Name (lowercase, replace spaces with hyphens, remove special chars)
            var serviceId = model.Name.ToLowerInvariant()
                .Replace(" ", "-")
                .Replace("'", "")
                .Replace(",", "")
                .Replace(".", "")
                .Replace(":", "")
                .Replace(";", "");
            
            // Remove multiple consecutive hyphens
            while (serviceId.Contains("--"))
            {
                serviceId = serviceId.Replace("--", "-");
            }
            
            // Remove leading/trailing hyphens
            serviceId = serviceId.Trim('-');

            // Check if ServiceId already exists, if so append a number
            var originalServiceId = serviceId;
            int counter = 1;
            while (await _context.Services.AnyAsync(s => s.ServiceId == serviceId))
            {
                serviceId = $"{originalServiceId}-{counter}";
                counter++;
            }

            string imageFileName = model.Image ?? "default.jpg";

            // Handle file upload
            if (imageFile != null && imageFile.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".avif" };
                var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError(string.Empty, "Format de fichier non supporté. Utilisez JPG, PNG, GIF, BMP, WEBP ou AVIF.");
                    return View(model);
                }

                // Generate unique filename
                imageFileName = $"{serviceId.Replace("-", "_")}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", imageFileName);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }
            }

            var service = new ServiceEntity
            {
                ServiceId = serviceId,
                Name = model.Name,
                Description = model.Description,
                Image = imageFileName,
                Price = model.Price,
                CreatedAt = DateTime.Now
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service ajouté avec succès!";
            return RedirectToAction("GestionServices", "Admin");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ModifierService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                TempData["ErrorMessage"] = "Service non trouvé.";
                return RedirectToAction("GestionServices", "Admin");
            }

            var model = new ServiceViewModel
            {
                Id = service.Id,
                ServiceId = service.ServiceId,
                Name = service.Name,
                Description = service.Description,
                Image = service.Image,
                Price = service.Price
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModifierService(ServiceViewModel model, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var service = await _context.Services.FindAsync(model.Id);
            if (service == null)
            {
                TempData["ErrorMessage"] = "Service non trouvé.";
                return RedirectToAction("GestionServices", "Admin");
            }

            // ServiceId is auto-generated and shouldn't be changed, so we keep the existing one

            // Handle file upload if a new image is provided
            if (imageFile != null && imageFile.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".avif" };
                var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError(string.Empty, "Format de fichier non supporté. Utilisez JPG, PNG, GIF, BMP, WEBP ou AVIF.");
                    return View(model);
                }

                // Generate unique filename
                var imageFileName = $"{service.ServiceId.Replace("-", "_")}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", imageFileName);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                // Delete old image if it exists and is different
                if (!string.IsNullOrEmpty(service.Image) && service.Image != imageFileName)
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", service.Image);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                // Save new file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                service.Image = imageFileName;
            }
            else
            {
                // Keep existing image
                service.Image = model.Image ?? service.Image;
            }

            // ServiceId is auto-generated and shouldn't be changed
            service.Name = model.Name;
            service.Description = model.Description;
            service.Price = model.Price;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service modifié avec succès!";
            return RedirectToAction("GestionServices", "Admin");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SupprimerService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                TempData["ErrorMessage"] = "Service non trouvé.";
                return RedirectToAction("GestionServices", "Admin");
            }

            // Delete image file if exists
            if (!string.IsNullOrEmpty(service.Image))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", service.Image);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service supprimé avec succès!";
            return RedirectToAction("GestionServices", "Admin");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GestionReservations(string? searchClient = null, DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.Reservations
                .Where(r => r.Status == "Active")
                .AsQueryable();

            // Filter by client name or email
            if (!string.IsNullOrEmpty(searchClient))
            {
                query = query.Where(r => 
                    (r.UserName != null && r.UserName.Contains(searchClient)) ||
                    (r.UserEmail != null && r.UserEmail.Contains(searchClient))
                );
            }

            // Filter by date range
            if (startDate.HasValue)
            {
                query = query.Where(r => r.CheckInDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(r => r.CheckOutDate <= endDate.Value);
            }

            var reservations = await query.OrderByDescending(r => r.CheckInDate).ToListAsync();

            ViewBag.Reservations = reservations;
            ViewBag.SearchClient = searchClient;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AnnulerReservation(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Réservation non trouvée.";
                return RedirectToAction("GestionReservations", "Admin");
            }

            reservation.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Réservation {reservation.BookingReference} a été annulée avec succès.";
            return RedirectToAction("GestionReservations", "Admin");
        }
    }
}
