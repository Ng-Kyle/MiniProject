using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

public class ArticleController(DB db, Helper hp) : Controller
{
    public IActionResult Index()
    {
        return RedirectToAction("List");
    }

    public IActionResult Details(int articleId)
    {
        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).Include(a => a.Reporter).FirstOrDefault(a => a.ArticleId == articleId && a.Status == "Published");
        if (article == null)
        {
            TempData["Info"] = "This article doesn't exist.";
            return RedirectToAction("Index");
        }
        var advertisements = db.Advertisements.Where(a => a.IsActive);
        ArticleVM vm = new ArticleVM()
        {
            Title = article.Title,
            HTMLContent = article.HTMLContent,
            PublishedAt = article.PublishedAt,
            UpdatedAt = article.UpdatedAt,
            Genre = article.Genre,
            Reporter = article.Reporter,
            ArticleImages = article.ArticleImages,
            Comments = article.Comments,
            TopAdvertisement = advertisements.Where(a => a.Position == "Top").OrderBy(a => Guid.NewGuid()).FirstOrDefault(),
            BottomAdvertisement = advertisements.Where(a => a.Position == "Bottom").OrderBy(a => Guid.NewGuid()).FirstOrDefault()
        }; 
        return View(vm);
    }
    [Authorize(Roles = "Reporter")]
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
            if (e == "")
            {
                e = hp.ValidateArticle(vm.CoverImage);
            }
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
            {
                TempData["Info"] = "You are not a repoter.";
                return RedirectToAction("List");
            }
            Article article = new()
            {
                Title = vm.Title,
                HTMLContent = vm.HTMLContent,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = status,
                Genre = db.Genres.First(g => g.GenreId == vm.Category),
                Reporter = reporter
            };
            if (status == "Published")
            {
                article.PublishedAt = DateTime.Now;
            }
            var imageURL = hp.SavePhoto(vm.CoverImage, "images/articles");
            article.ArticleImages.Add(new()
            {
                ImageLink = imageURL,
            });
            db.Articles.Add(article);
            db.SaveChanges();
            TempData["Info"] = "Your article was created.";
            if(status == "Draft")
            {
                return RedirectToAction("DraftList");
            }
            return RedirectToAction("List");
        }
        return View(vm);
    }
    [Authorize(Roles = "Reporter, Admin, SupAdmin")]
    public IActionResult List(string? title, string? sort, string? direction, int? CategoryId,int page = 1)
    {
        ViewBag.aTitle = title = title?.Trim() ?? "";
        var searched = db.Articles.Include(g => g.Genre).Include(a => a.Comments).Where(a => a.Title.Contains(title)).Where(a => a.Status == "Published");
        
        ViewBag.Sort = sort;
        ViewBag.Direction = direction;
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        ViewBag.CategoryId = CategoryId;
        
        if(CategoryId != null)
        {
            searched = searched.Where(g => g.Genre.GenreId == CategoryId);
        }
        if (User.IsInRole("Reporter"))
        {
            searched = searched.Where(a => a.Reporter.Email == User.Identity.Name);
        }

        Func<Article, object> fSort = sort switch
        {
            "Title" => article => article.Title,
            "Date Published" => article => article.PublishedAt,
            "Date Updated" => article => article.UpdatedAt,
            _ => article => article.Title
        };
        var sorted = direction == "des" ? searched.OrderByDescending(fSort) : searched.OrderBy(fSort);

        if (page < 1)
        {
            return RedirectToAction(null, new { title, sort, direction, page = 1 });
        }

        var a = sorted.ToPagedList(page, 10);
        if (page > a.PageCount && a.PageCount > 0)
        {
            return RedirectToAction(null, new { title, sort, direction, page = a.PageCount });
        }
        if (Request.IsAjax())
        {
            return PartialView("ArticleTable", a);
        }
        return View(a);
    }
    [Authorize(Roles = "Reporter")]
    public IActionResult Edit(int articleId)
    {
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).Include(a=>a.Reporter).FirstOrDefault(a => a.ArticleId == articleId);
        if (article == null)
        {
            TempData["Info"] = "No such article exists.";
            return RedirectToAction("List");
        }
        if (article.Status != "Published")
        {
            TempData["Info"] = "This article has not been published yet.";
            return RedirectToAction("List");
        }
        var reporter = db.Reporters.FirstOrDefault(r => r.Email == User.Identity!.Name);
        if (reporter == null || article.Reporter.UserId != reporter.UserId)
        {
            TempData["Info"] = "You are not the reporter who created this article.";
            return RedirectToAction("List");
        }
        ArticleEditVM vm = new()
        {
            ArticleId = article.ArticleId,
            Category = article.Genre.GenreId,
            Title = article.Title,
            HTMLContent = article.HTMLContent,
            ExistingImage = article.ArticleImages.First().ImageLink
        };
        return View(vm);
    }
    [HttpPost]
    public IActionResult Edit(ArticleEditVM vm)
    {
        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).Include(a => a.Reporter).FirstOrDefault(a => a.ArticleId == vm.ArticleId);
        if (article == null)
        {
            TempData["Info"] = "No such article exists.";
            return RedirectToAction("List");
        }
        var reporter = db.Reporters.FirstOrDefault(r => r.Email == User.Identity!.Name);
        if (reporter == null || article.Reporter.UserId != reporter.UserId )
        {
            TempData["Info"] = "You are not the reporter who created this article.";
            return RedirectToAction("List");
        }

        vm.Title = vm.Title?.Trim();
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        if (ModelState.IsValid(nameof(vm.Title)) && db.Articles.Any(t => t.Title.Equals(vm.Title) && t.ArticleId != article.ArticleId))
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
        if (vm.CoverImage != null)
        {
            var e = hp.ValidatePhoto(vm.CoverImage);
            if (e == "")
            {
                e = hp.ValidateArticle(vm.CoverImage);
            }
            if (e != "")
            {
                ModelState.AddModelError(nameof(vm.CoverImage), e);
            }
        }
        if (ModelState.IsValid)
        {

            article.Title = vm.Title;
            article.HTMLContent = vm.HTMLContent;
            article.UpdatedAt = DateTime.Now;
            article.Genre = db.Genres.First(g => g.GenreId == vm.Category);
            if (vm.CoverImage != null)
            {
                var oldImages = article.ArticleImages.ToList();

                article.ArticleImages.Clear();

                var imageURL = hp.SavePhoto(vm.CoverImage, "images/articles");

                article.ArticleImages.Add(new()
                {
                    ImageLink = imageURL
                });

                db.SaveChanges();

                foreach (var image in oldImages)
                    hp.DeletePhoto(image.ImageLink, "images/articles");
            }
            else
            {
                db.SaveChanges();
            }
            TempData["Info"] = "Article has been updated.";
            return RedirectToAction("List");
        }

        vm.ExistingImage = article.ArticleImages.First().ImageLink;
        return View(vm);
    }

    [HttpPost]
    public IActionResult Delete(int articleId)
    {

        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).Include(a => a.Reporter).FirstOrDefault(a => a.ArticleId == articleId);
        var reporter = db.Reporters.FirstOrDefault(r => r.Email == User.Identity!.Name);
        
        if (article != null)
        {
            if (reporter == null || article.Reporter.UserId != reporter.UserId)
            {
                TempData["Info"] = "You are not the reporter who created this article.";
                return RedirectToAction("List");
            }
            var images = article.ArticleImages.ToList();

            db.Articles.Remove(article);
            db.SaveChanges();

            foreach (var image in images)
                hp.DeletePhoto(image.ImageLink, "images/articles");
            TempData["Info"] = "Article has been deleted";
            return RedirectToAction("List");
        }
        TempData["Info"] = "No such article exists.";
        return RedirectToAction("List");
    }
    [Authorize(Roles = "Reporter, Admin, SupAdmin")]
    public IActionResult DraftList(string? title, string? sort, string? direction, int? CategoryId, int page = 1)
    {
        ViewBag.aTitle = title = title?.Trim() ?? "";
        var searched = db.Articles.Include(g => g.Genre).Where(a => a.Title.Contains(title)).Where(a => a.Status == "Draft");
        if (User.IsInRole("Reporter"))
        {
            searched = searched.Where(a => a.Reporter.Email == User.Identity.Name);
        }
        ViewBag.Sort = sort;
        ViewBag.Direction = direction;
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        ViewBag.CategoryId = CategoryId;

        if (CategoryId != null)
        {
            searched = searched.Where(g => g.Genre.GenreId == CategoryId);
        }

        Func<Article, object> fSort = sort switch
        {
            "Title" => article => article.Title,
            "Date Created" => article => article.CreatedAt,
            "Date Updated" => article => article.UpdatedAt,
            _ => article => article.Title
        };
        var sorted = direction == "des" ? searched.OrderByDescending(fSort) : searched.OrderBy(fSort);

        if (page < 1)
        {
            return RedirectToAction(null, new { title, sort, direction, page = 1 });
        }

        var a = sorted.ToPagedList(page, 10);
        if (page > a.PageCount && a.PageCount > 0)
        {
            return RedirectToAction(null, new { title, sort, direction, page = a.PageCount });
        }
        if (Request.IsAjax())
        {
            return PartialView("DraftTable", a);
        }
        return View(a);
    }
    [Authorize(Roles = "Reporter")]
    public IActionResult EditDraft(int articleId)
    {
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).Include(a => a.Reporter).FirstOrDefault(a => a.ArticleId == articleId);
        if (article == null)
        {
            TempData["Info"] = "No such article exists.";
            return RedirectToAction("DraftList");
        }
        if (article.Status != "Draft")
        {
            TempData["Info"] = "This article is not a draft.";
            return RedirectToAction("DraftList");
        }
        ArticleEditVM vm = new()
        {
            ArticleId = article.ArticleId,
            Category = article.Genre.GenreId,
            Title = article.Title,
            HTMLContent = article.HTMLContent,
            ExistingImage = article.ArticleImages.First().ImageLink
        };
        return View(vm);
    }
    [HttpPost]
    public IActionResult EditDraft(ArticleEditVM vm, string btnAction)
    {
        var article = db.Articles.Include(a => a.ArticleImages).Include(a => a.Genre).FirstOrDefault(a => a.ArticleId == vm.ArticleId);
        if (article == null)
        {
            TempData["Info"] = "No such article exists.";
            return RedirectToAction("List");
        }
        var reporter = db.Reporters.FirstOrDefault(r => r.Email == User.Identity!.Name);
        if (reporter == null || article.Reporter.UserId != reporter.UserId)
        {
            TempData["Info"] = "You are not the reporter who created this article.";
            return RedirectToAction("List");
        }
        vm.Title = vm.Title?.Trim();
        ViewBag.CategoryList = new SelectList(db.Genres, "GenreId", "Name");
        if (ModelState.IsValid(nameof(vm.Title)) && db.Articles.Any(t => t.Title.Equals(vm.Title) && t.ArticleId != article.ArticleId))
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
        if (vm.CoverImage != null)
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
            article.Title = vm.Title;
            article.HTMLContent = vm.HTMLContent;
            article.UpdatedAt = DateTime.Now;
            article.Genre = db.Genres.First(g => g.GenreId == vm.Category);
            article.Status = status;
            if(status == "Published")
            {
                article.PublishedAt = DateTime.Now;
            }
            if (vm.CoverImage != null)
            {
                var oldImages = article.ArticleImages.ToList();

                article.ArticleImages.Clear();

                var imageURL = hp.SavePhoto(vm.CoverImage, "images/articles");

                article.ArticleImages.Add(new()
                {
                    ImageLink = imageURL
                });

                db.SaveChanges();

                foreach (var image in oldImages)
                    hp.DeletePhoto(image.ImageLink, "images/articles");
            }
            else
            {
                db.SaveChanges();
            }
            TempData["Info"] = "Article has been updated.";
            return RedirectToAction("DraftList");
        }

        vm.ExistingImage = article.ArticleImages.First().ImageLink;
        return View(vm);
    }
}
