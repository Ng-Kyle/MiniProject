using Microsoft.AspNetCore.Mvc;

namespace MiniProject.Controllers;

public class ArticleController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Create()
    {
        return View();
    }
}
