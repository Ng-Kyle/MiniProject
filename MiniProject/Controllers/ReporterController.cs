using Microsoft.AspNetCore.Mvc;

namespace MiniProject.Controllers
{
    public class ReporterController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
