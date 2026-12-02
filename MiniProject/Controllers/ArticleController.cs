using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MiniProject.Controllers;

public class ArticleController(DB db, Helper hp) : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Create()
    {
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        return View();
    }

    [HttpPost]
    public IActionResult Create(ArticleCreateVM vm, string btnAction)
    {
        vm.Title = vm.Title?.Trim();
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        if (ModelState.IsValid(nameof(vm.Title)) && db.Articles.Any(t => t.Title.Equals(vm.Title)))
        {
            ModelState.AddModelError(nameof(vm.Title), "An article with the same title already exists!");
        }
        if (ModelState.IsValid(nameof(vm.Category)) && !db.Genres.Any(g => g.GenreId == vm.Category))
        {
            ModelState.AddModelError(nameof(vm.Category), "Select a valid category.");
        }
        if (ModelState.IsValid(nameof(vm.HTMLContent)))
        {
            var safeHTML = hp.SanitizeHTML(vm.HTMLContent);

            if (!hp.HasMeaningfulContent(safeHTML))
            {
                ModelState.AddModelError(nameof(vm.HTMLContent), "Article cannot be empty.");
            }
            else
            {
                vm.HTMLContent = safeHTML;
            }
        }
        if (!ModelState.IsValid(nameof(vm.CoverImage)))
        {
            ModelState.AddModelError(nameof(vm.CoverImage), "A cover image is required.");
        }
        else
        {
            var e = hp.ValidatePhoto(vm.CoverImage);
            if (e != "")
            {
                ModelState.AddModelError(nameof(vm.CoverImage), e);
            }
        }
        if (btnAction != "Draft" && btnAction != "Published")
        {
            ModelState.AddModelError("", "Invalid action");
        }
        if (ModelState.IsValid)
        {
            var status = btnAction;
            var reporter = db.Reporters.FirstOrDefault(r => r.Email == User.Identity!.Name);
            if (reporter == null)
                return Forbid();
            Article article = new()
            {
                Title = vm.Title,
                HTMLContent = vm.HTMLContent,
                CreatedAt = DateTime.Now,
                Status = status,
                Genre = db.Genres.First(g => g.GenreId == vm.Category),
                Reporter = reporter
            };
            var imageURL = hp.SavePhoto(vm.CoverImage, "images/articles");
            article.ArticleImages.Add(new()
            {
                ImageLink = imageURL,
            });
            db.Articles.Add(article);
            db.SaveChanges();
            return RedirectToAction("Dashboard");
        }
        return View(vm);
    }
    public IActionResult List()
    {
        return View();
    }
}
