using Microsoft.AspNetCore.Mvc;

namespace TaskManagmentSystem.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
