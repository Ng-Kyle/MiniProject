using Microsoft.AspNetCore.Mvc;

namespace MiniProject.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Management", "Member");
            }

            if (User.IsInRole("Reporter"))
            {
                return RedirectToAction("Profile", "Account");
            }

            if (User.IsInRole("SupAdmin"))
            {
                return RedirectToAction("Admins", "SupAdmin");
            }

            return RedirectToAction("Index","Category");
        }
    }
}