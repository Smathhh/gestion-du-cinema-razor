using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers
{
    public class AccountController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
