using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers
{
    public class GetStartedController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}

