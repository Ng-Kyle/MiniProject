using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using System.Threading.Tasks;
using System.Linq;

namespace MiniProject.Controllers
{
    public class CategoryController : Controller
    {
        private readonly DB db;

        public CategoryController(DB context)
        {
            db = context;
        }

        public async Task<IActionResult> Index(string searchString, string sortOrder)
        {
            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentSort"] = sortOrder;

            var categories = db.Genres.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                categories = categories.Where(g => g.Name.Contains(searchString));
            }

            categories = sortOrder switch
            {
                "name_desc" => categories.OrderByDescending(g => g.Name),
                _ => categories.OrderBy(g => g.Name),
            };

            var list = await categories.ToListAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return PartialView("CategoryList", list);

            return View(list);
        }
    }
}