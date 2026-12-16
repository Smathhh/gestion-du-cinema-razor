using Microsoft.AspNetCore.Mvc;

namespace CineManager.Models.ViewModels
{
    public class AccountViewModels : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
