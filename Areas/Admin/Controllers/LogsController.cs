using Microsoft.AspNetCore.Mvc;

namespace CineManager.Areas.Admin.Controllers
{
    public class LogsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
