using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers
{
    public class ServicesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}

