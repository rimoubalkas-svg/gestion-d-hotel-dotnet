using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using HotelManagement.Models;
using System.Text.Json;
using HotelManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Controllers
{
    public class ClientController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public ClientController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(ClientLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Try to find user by username or email
            var user = await _userManager.FindByNameAsync(model.UsernameOrEmail) 
                ?? await _userManager.FindByEmailAsync(model.UsernameOrEmail);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Check if user is in Client role
            if (!await _userManager.IsInRoleAsync(user, "Client"))
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Attempt to sign in
            var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password!, false, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                return RedirectToAction("Dashboard", "Client");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(ClientRegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if username already exists
            if (await _userManager.FindByNameAsync(model.Username!) != null)
            {
                ModelState.AddModelError(nameof(model.Username), "Username already exists.");
                return View(model);
            }

            // Check if email already exists
            if (await _userManager.FindByEmailAsync(model.Email!) != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Email already exists.");
                return View(model);
            }

            // Create new user
            var user = new ApplicationUser
            {
                UserName = model.Username,
                Email = model.Email,
                EmailConfirmed = true,
                CreatedAt = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, model.Password!);

            if (result.Succeeded)
            {
                // Add user to Client role
                await _userManager.AddToRoleAsync(user, "Client");

                TempData["SuccessMessage"] = "Your account has been successfully created! Please login to continue.";
                return RedirectToAction("Login", "Client");
            }

            // If we got this far, something failed
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                // Count unread confirmed support requests
                var unreadConfirmedCount = await _context.SupportRequests
                    .Where(sr => sr.UserId == user.Id && sr.IsConfirmed && !sr.IsReadByClient)
                    .CountAsync();
                
                ViewBag.UnreadConfirmedRequestsCount = unreadConfirmedCount;
            }
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> BookRoom()
        {
            var rooms = await _context.Rooms.OrderBy(r => r.RoomId).ToListAsync();
            return View(rooms);
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> BookRoomDetail(string roomId, string roomName, int price, string category, string image)
        {
            // Get available services from database
            var serviceEntities = await _context.Services.OrderBy(s => s.ServiceId).ToListAsync();
            
            // Convert ServiceEntity to Service for the view
            var services = serviceEntities.Select(s => new Service
            {
                Id = s.ServiceId,
                Name = s.Name,
                Description = s.Description,
                Image = s.Image,
                Price = s.Price,
                PriceDescription = $"€{s.Price}"
            }).ToList();

            ViewBag.RoomId = roomId;
            ViewBag.RoomName = roomName;
            ViewBag.Price = price;
            ViewBag.Category = category;
            ViewBag.Image = image;
            ViewBag.Services = services;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookRoomDetail(string roomId, string roomName, int price, string category, string image, 
            DateTime checkInDate, DateTime checkOutDate, string[] selectedServices, string cardNumber, 
            string cardName)
        {
            // Generate booking reference number
            string bookingReference = "BK" + DateTime.Now.ToString("yyyyMMdd") + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();

            // Calculate total nights
            int nights = (checkOutDate - checkInDate).Days;
            decimal roomTotalAmount = price * nights;

            // Get services list from database and calculate service costs
            var serviceEntities = await _context.Services.ToListAsync();
            var services = serviceEntities.Select(s => new Service 
            { 
                Id = s.ServiceId, 
                Name = s.Name, 
                Price = s.Price 
            }).ToList();

            decimal servicesTotal = 0;
            var selectedServiceIds = selectedServices ?? new string[0];
            var selectedServicesList = services.Where(s => selectedServiceIds.Contains(s.Id)).ToList();
            servicesTotal = selectedServicesList.Sum(s => s.Price);

            decimal totalAmount = roomTotalAmount + servicesTotal;

            // Create reservation object
            var reservation = new Reservation
            {
                BookingReference = bookingReference,
                RoomId = roomId,
                RoomName = roomName,
                Category = category,
                Image = image,
                PricePerNight = price,
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                Nights = nights,
                TotalAmount = totalAmount,
                SpecialRequests = selectedServicesList.Count > 0 
                    ? string.Join(", ", selectedServicesList.Select(s => s.Name)) 
                    : null
            };

            // Store reservation in session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();
            
            reservations.Add(reservation);
            
            var updatedJson = JsonSerializer.Serialize(reservations);
            HttpContext.Session.SetString("Reservations", updatedJson);

            // Also save to database
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                var reservationEntity = new ReservationEntity
                {
                    BookingReference = bookingReference,
                    UserId = user.Id,
                    UserName = user.UserName ?? user.Email ?? "Unknown",
                    UserEmail = user.Email ?? "",
                    RoomId = roomId,
                    RoomName = roomName,
                    Category = category,
                    Image = image,
                    PricePerNight = price,
                    CheckInDate = checkInDate,
                    CheckOutDate = checkOutDate,
                    Nights = nights,
                    TotalAmount = totalAmount,
                    SpecialRequests = selectedServicesList.Count > 0 
                        ? string.Join(", ", selectedServicesList.Select(s => s.Name)) 
                        : null,
                    Status = "Active",
                    CreatedAt = DateTime.Now
                };

                _context.Reservations.Add(reservationEntity);
                await _context.SaveChangesAsync();
            }

            // Store service bookings in session if any services were selected
            if (selectedServicesList.Count > 0)
            {
                var serviceBookingsJson = HttpContext.Session.GetString("ServiceBookings");
                var serviceBookings = string.IsNullOrEmpty(serviceBookingsJson)
                    ? new List<ServiceBooking>()
                    : JsonSerializer.Deserialize<List<ServiceBooking>>(serviceBookingsJson) ?? new List<ServiceBooking>();

                foreach (var service in selectedServicesList)
                {
                    var serviceBooking = new ServiceBooking
                    {
                        BookingReference = "SB" + DateTime.Now.ToString("yyyyMMdd") + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                        ServiceId = service.Id,
                        ServiceName = service.Name,
                        ReservationReference = bookingReference,
                        Price = service.Price,
                        BookingDate = DateTime.Now
                    };
                    serviceBookings.Add(serviceBooking);
                }

                var updatedServiceBookingsJson = JsonSerializer.Serialize(serviceBookings);
                HttpContext.Session.SetString("ServiceBookings", updatedServiceBookingsJson);
            }

            ViewBag.RoomId = roomId;
            ViewBag.RoomName = roomName;
            ViewBag.Price = price;
            ViewBag.Category = category;
            ViewBag.Image = image;
            ViewBag.CheckInDate = checkInDate;
            ViewBag.CheckOutDate = checkOutDate;
            ViewBag.BookingReference = bookingReference;
            ViewBag.Nights = nights;
            ViewBag.TotalAmount = totalAmount;
            ViewBag.SelectedServices = selectedServicesList;

            return View("BookingSuccess");
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public IActionResult MyReservations()
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var allReservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Filter to show only upcoming reservations (check-in date in the future)
            var upcomingReservations = allReservations
                .Where(r => r.CheckInDate >= DateTime.Today)
                .OrderBy(r => r.CheckInDate)
                .ToList();

            ViewBag.Reservations = upcomingReservations;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReservation(string bookingReference)
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Remove the reservation
            reservations.RemoveAll(r => r.BookingReference == bookingReference);

            // Save back to session
            var updatedJson = JsonSerializer.Serialize(reservations);
            HttpContext.Session.SetString("Reservations", updatedJson);

            // Also update in database
            var reservationEntity = await _context.Reservations.FirstOrDefaultAsync(r => r.BookingReference == bookingReference);
            if (reservationEntity != null)
            {
                reservationEntity.Status = "Cancelled";
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"Reservation {bookingReference} has been cancelled.";
            return RedirectToAction("MyReservations");
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public IActionResult ModifyReservation(string bookingReference)
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Find the reservation
            var reservation = reservations.FirstOrDefault(r => r.BookingReference == bookingReference);

            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction("MyReservations");
            }

            ViewBag.Reservation = reservation;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public IActionResult ModifyReservation(string bookingReference, string? duringStayNotes, string? specialRequests)
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Find the reservation
            var reservation = reservations.FirstOrDefault(r => r.BookingReference == bookingReference);

            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction("MyReservations");
            }

            // Calculate additional charges if any modifications are made
            decimal additionalCharges = 0;
            
            if (!string.IsNullOrWhiteSpace(duringStayNotes))
            {
                additionalCharges += 50; // Example charge
            }
            
            if (!string.IsNullOrWhiteSpace(specialRequests))
            {
                additionalCharges += 25; // Example charge
            }

            if (additionalCharges > 0)
            {
                ViewBag.BookingReference = bookingReference;
                ViewBag.DuringStayNotes = duringStayNotes;
                ViewBag.SpecialRequests = specialRequests;
                ViewBag.AdditionalCharges = additionalCharges;
                return View("ModifyReservationPayment");
            }

            // Update reservation (no charges, so update directly)
            reservation.DuringStayNotes = duringStayNotes;
            reservation.SpecialRequests = specialRequests;

            // Save back to session
            var updatedJson = JsonSerializer.Serialize(reservations);
            HttpContext.Session.SetString("Reservations", updatedJson);

            TempData["SuccessMessage"] = $"Reservation {bookingReference} has been updated.";
            return RedirectToAction("MyReservations");
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public IActionResult ProcessModificationPayment(string bookingReference, string? duringStayNotes, string? specialRequests, decimal additionalCharges, string cardNumber, string cardName)
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Find the reservation
            var reservation = reservations.FirstOrDefault(r => r.BookingReference == bookingReference);

            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction("MyReservations");
            }

            // Update reservation
            reservation.DuringStayNotes = duringStayNotes;
            reservation.SpecialRequests = specialRequests;
            reservation.TotalAmount += additionalCharges;

            // Save back to session
            var updatedJson = JsonSerializer.Serialize(reservations);
            HttpContext.Session.SetString("Reservations", updatedJson);

            TempData["SuccessMessage"] = $"Reservation {bookingReference} has been updated successfully.";
            return RedirectToAction("MyReservations");
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> ServicesSupplementaires()
        {
            var serviceEntities = await _context.Services.OrderBy(s => s.ServiceId).ToListAsync();
            
            // Convert ServiceEntity to Service for the view
            var services = serviceEntities.Select(s => new Service
            {
                Id = s.ServiceId,
                Name = s.Name,
                Description = s.Description,
                Image = s.Image,
                Price = s.Price,
                PriceDescription = $"€{s.Price}"
            }).ToList();

            ViewBag.Services = services;
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public IActionResult BookService(string serviceId, string serviceName, decimal price)
        {
            // Retrieve reservations from session
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Filter to show only upcoming reservations
            var upcomingReservations = reservations
                .Where(r => r.CheckInDate >= DateTime.Today)
                .OrderBy(r => r.CheckInDate)
                .ToList();

            ViewBag.ServiceId = serviceId;
            ViewBag.ServiceName = serviceName;
            ViewBag.Price = price;
            ViewBag.Reservations = upcomingReservations;

            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public IActionResult BookService(string serviceId, string serviceName, decimal price, string reservationReference)
        {
            ViewBag.ServiceId = serviceId;
            ViewBag.ServiceName = serviceName;
            ViewBag.Price = price;
            ViewBag.ReservationReference = reservationReference;

            // Retrieve reservation to get details
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var reservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            var reservation = reservations.FirstOrDefault(r => r.BookingReference == reservationReference);
            if (reservation != null)
            {
                ViewBag.RoomName = reservation.RoomName;
                ViewBag.CheckInDate = reservation.CheckInDate;
                ViewBag.CheckOutDate = reservation.CheckOutDate;
            }

            return View("ServicePayment");
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public IActionResult ProcessServicePayment(string serviceId, string serviceName, decimal price, string reservationReference, string cardNumber, string cardName)
        {
            // Generate service booking reference
            string serviceBookingReference = "SRV" + DateTime.Now.ToString("yyyyMMdd") + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();

            // Create service booking
            var serviceBooking = new ServiceBooking
            {
                BookingReference = serviceBookingReference,
                ServiceId = serviceId,
                ServiceName = serviceName,
                ReservationReference = reservationReference,
                Price = price,
                BookingDate = DateTime.Now
            };

            // Store service booking in session
            var serviceBookingsJson = HttpContext.Session.GetString("ServiceBookings");
            var serviceBookings = string.IsNullOrEmpty(serviceBookingsJson) 
                ? new List<ServiceBooking>() 
                : JsonSerializer.Deserialize<List<ServiceBooking>>(serviceBookingsJson) ?? new List<ServiceBooking>();
            
            serviceBookings.Add(serviceBooking);
            
            var updatedJson = JsonSerializer.Serialize(serviceBookings);
            HttpContext.Session.SetString("ServiceBookings", updatedJson);

            ViewBag.ServiceBookingReference = serviceBookingReference;
            ViewBag.ServiceName = serviceName;
            ViewBag.Price = price;
            ViewBag.ReservationReference = reservationReference;

            return View("ServiceBookingSuccess");
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> AideSupport()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserName = user?.UserName ?? "Guest";
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AideSupport(string requestType, string? predefinedMessage, string? customMessage)
        {
            var user = await _userManager.GetUserAsync(User);
            
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Dashboard", "Client");
            }

            string message = string.Empty;
            if (requestType == "predefined" && !string.IsNullOrWhiteSpace(predefinedMessage))
            {
                message = predefinedMessage;
            }
            else if (requestType == "custom" && !string.IsNullOrWhiteSpace(customMessage))
            {
                message = customMessage;
            }
            else
            {
                TempData["ErrorMessage"] = "Please select a request option or write a custom message.";
                ViewBag.UserName = user.UserName;
                return View();
            }

            // Create support request entity and save to database
            var supportRequestEntity = new SupportRequestEntity
            {
                UserId = user.Id,
                UserName = user.UserName ?? user.Email ?? "Unknown",
                UserEmail = user.Email ?? "",
                Message = message,
                CreatedAt = DateTime.Now,
                IsConfirmed = false
            };

            _context.SupportRequests.Add(supportRequestEntity);
            await _context.SaveChangesAsync();

            // Also store in session for backward compatibility
            var supportRequest = new SupportRequest
            {
                Id = Guid.NewGuid().ToString(),
                UserId = user.Id,
                UserName = user.UserName ?? user.Email ?? "Unknown",
                RequestType = requestType,
                Message = message,
                CreatedAt = DateTime.Now,
                Status = "Pending"
            };

            var supportRequestsJson = HttpContext.Session.GetString("SupportRequests");
            var supportRequests = string.IsNullOrEmpty(supportRequestsJson) 
                ? new List<SupportRequest>() 
                : JsonSerializer.Deserialize<List<SupportRequest>>(supportRequestsJson) ?? new List<SupportRequest>();
            
            supportRequests.Add(supportRequest);
            
            var updatedJson = JsonSerializer.Serialize(supportRequests);
            HttpContext.Session.SetString("SupportRequests", updatedJson);

            TempData["SuccessMessage"] = "Your support request has been submitted successfully. Our receptionist will assist you shortly.";
            return RedirectToAction("AideSupport");
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> SupportNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Utilisateur non trouvé.";
                return RedirectToAction("Dashboard", "Client");
            }

            // Get all confirmed support requests for this client
            var confirmedRequests = await _context.SupportRequests
                .Where(sr => sr.UserId == user.Id && sr.IsConfirmed)
                .OrderByDescending(sr => sr.ConfirmedAt)
                .ToListAsync();

            // Mark all as read
            foreach (var request in confirmedRequests.Where(r => !r.IsReadByClient))
            {
                request.IsReadByClient = true;
            }
            await _context.SaveChangesAsync();

            ViewBag.ConfirmedRequests = confirmedRequests;
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> Facture()
        {
            var user = await _userManager.GetUserAsync(User);
            
            // Retrieve ALL reservations from session (not filtered by date)
            var reservationsJson = HttpContext.Session.GetString("Reservations");
            var allReservations = string.IsNullOrEmpty(reservationsJson) 
                ? new List<Reservation>() 
                : JsonSerializer.Deserialize<List<Reservation>>(reservationsJson) ?? new List<Reservation>();

            // Retrieve ALL service bookings from session
            var serviceBookingsJson = HttpContext.Session.GetString("ServiceBookings");
            var serviceBookings = string.IsNullOrEmpty(serviceBookingsJson) 
                ? new List<ServiceBooking>() 
                : JsonSerializer.Deserialize<List<ServiceBooking>>(serviceBookingsJson) ?? new List<ServiceBooking>();

            // Sort reservations by check-in date (most recent first)
            var sortedReservations = allReservations.OrderByDescending(r => r.CheckInDate).ToList();

            ViewBag.Reservations = sortedReservations;
            ViewBag.ServiceBookings = serviceBookings;
            ViewBag.User = user;
            
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> MonProfil()
        {
            var user = await _userManager.GetUserAsync(User);
            
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Dashboard", "Client");
            }

            ViewBag.User = user;
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MonProfil(string? username, string? email, string? password)
        {
            var user = await _userManager.GetUserAsync(User);
            
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Dashboard", "Client");
            }

            bool hasChanges = false;

            // Update username if provided
            if (!string.IsNullOrWhiteSpace(username) && username != user.UserName)
            {
                var existingUser = await _userManager.FindByNameAsync(username);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    TempData["ErrorMessage"] = "Username already exists.";
                    ViewBag.User = user;
                    return View();
                }
                user.UserName = username;
                hasChanges = true;
            }

            // Update email if provided
            if (!string.IsNullOrWhiteSpace(email) && email != user.Email)
            {
                var existingUser = await _userManager.FindByEmailAsync(email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    TempData["ErrorMessage"] = "Email already exists.";
                    ViewBag.User = user;
                    return View();
                }
                user.Email = email;
                hasChanges = true;
            }

            // Update password if provided
            if (!string.IsNullOrWhiteSpace(password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var result = await _userManager.ResetPasswordAsync(user, token, password);
                if (!result.Succeeded)
                {
                    TempData["ErrorMessage"] = "Failed to update password. " + string.Join(", ", result.Errors.Select(e => e.Description));
                    ViewBag.User = user;
                    return View();
                }
                hasChanges = true;
            }

            if (hasChanges && (!string.IsNullOrWhiteSpace(username) || !string.IsNullOrWhiteSpace(email)))
            {
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Failed to update profile. " + string.Join(", ", updateResult.Errors.Select(e => e.Description));
                    ViewBag.User = user;
                    return View();
                }
            }

            TempData["SuccessMessage"] = "Profile updated successfully.";
            ViewBag.User = user;
            return View();
        }
    }
}

