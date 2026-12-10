using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using System.Collections.Generic;
using System;
using System.Net;
using System.Threading.Tasks;
using System.Linq;
using System.Text.RegularExpressions;

namespace MiniProject.Controllers
{
    public class CategoryController : Controller
    {
        private readonly DB db;

        public CategoryController(DB context)
        {
            db = context;
        }
        bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

        public async Task<IActionResult> Index(string? name, string? q, string? sortOrder)
        {
            int? genreId = null;

            if (!string.IsNullOrWhiteSpace(name))
            {
                name = name.Trim();
                var genre = await db.Genres.AsNoTracking().FirstOrDefaultAsync(g => g.Name == name);
                if (genre == null) return NotFound();
                genreId = genre.GenreId;
                name = genre.Name;
            }
            else
            {
                name = null;
            }

            var articles = db.Genres
                .Where(g => genreId == null || g.GenreId == genreId)
                .SelectMany(g => g.Articles);

            articles = articles.Where(a => a.Status == "Published");

            // Search articles
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                articles = articles.Where(a => a.Title.Contains(q));
            }

            articles = sortOrder switch
            {
                "date_asc" => articles.OrderBy(a => a.PublishedAt),
                "name_asc" => articles.OrderBy(a => a.Title),
                "name_desc" => articles.OrderByDescending(a => a.Title),
                _ => articles.OrderByDescending(a => a.PublishedAt),
            };

            var rows = await articles
                .Select(a => new
                {
                    a.ArticleId,
                    a.Title,
                    a.PublishedAt,
                    Html = a.HTMLContent.Substring(0, 1500),
                    Image = a.ArticleImages.Select(i => i.ImageLink).FirstOrDefault()
                })
                .ToListAsync();

            var list = rows
                .Select(r => new ArticleCard(r.ArticleId, r.Title, r.PublishedAt, MakeExcerpt(r.Html, 180), r.Image))
                .ToList();

            ViewData["CategoryName"] = name;
            ViewData["Q"] = q;
            ViewData["CurrentSort"] = sortOrder;

            if (IsAjax)
                return PartialView("ArticleList", list);

            return View(list);
        }

        static string MakeExcerpt(string? html, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";

            var text = Regex.Replace(html, "<[^>]*>", " ");
            text = Regex.Replace(text, "<[^>]*$", " ");
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\s+", " ").Trim();

            return text.Length <= maxLength ? text : text[..maxLength].TrimEnd() + "...";
        }

        // ===================== Admin =====================
        [Authorize(Roles = "Admin, SupAdmin")]
        public async Task<IActionResult> Manage(string? q, string? sort, string? type, string? usage)
        {
            var query = db.Genres.AsQueryable();
            var defaults = DefaultCategories.Names.ToList();

            // Search
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(g => g.Name.Contains(q));
            }

            // Filter: Default / Custom
            query = type switch
            {
                "default" => query.Where(g => defaults.Contains(g.Name)),
                "custom" => query.Where(g => !defaults.Contains(g.Name)),
                _ => query
            };

            // Filter: has articles / no articles
            query = usage switch
            {
                "used" => query.Where(g => g.Articles.Any()),
                "unused" => query.Where(g => !g.Articles.Any()),
                _ => query
            };

            // Sort
            query = sort switch
            {
                "name_asc" => query.OrderBy(g => g.Name),
                "name_desc" => query.OrderByDescending(g => g.Name),
                "id_desc" => query.OrderByDescending(g => g.GenreId),
                "articles_desc" => query.OrderByDescending(g => g.Articles.Count).ThenBy(g => g.GenreId),
                "articles_asc" => query.OrderBy(g => g.Articles.Count).ThenBy(g => g.GenreId),
                _ => query.OrderBy(g => g.GenreId) 
            };

            var rows = await query
                .Select(g => new GenreRow(g.GenreId, g.Name, g.Articles.Count))
                .ToListAsync();

            if (IsAjax) return PartialView("AdminCategoryList", rows);

            ViewBag.Q = q;
            ViewBag.Sort = sort;
            ViewBag.Type = type;
            ViewBag.Usage = usage;
            return View("AdminCategories", rows);
        }

        // ---------- Create ----------
        [Authorize(Roles = "Admin, SupAdmin")]
        public IActionResult Create() => View("AdminCategoryForm", new GenreForm());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, SupAdmin")]
        public async Task<IActionResult> Create(GenreForm vm)
        {
            vm.Name = vm.Name?.Trim() ?? "";

            if (ModelState.IsValid && await db.Genres.AnyAsync(g => g.Name == vm.Name))
                ModelState.AddModelError(nameof(vm.Name), "This category already exists.");

            if (!ModelState.IsValid) return View("AdminCategoryForm", vm);

            db.Genres.Add(new Genre { Name = vm.Name });
            await db.SaveChangesAsync();

            TempData["Info"] = $"Category \"{vm.Name}\" added.";
            return RedirectToAction(nameof(Manage));
        }

        // ---------- Edit ----------
        [Authorize(Roles = "Admin, SupAdmin")]
        public async Task<IActionResult> Edit(int id)
        {
            var genre = await db.Genres.FindAsync(id);
            if (genre == null) return NotFound();

            if (DefaultCategories.Names.Contains(genre.Name))
            {
                TempData["Info"] = $"\"{genre.Name}\" is a default category and cannot be edited.";
                return RedirectToAction(nameof(Manage));
            }

            return View("AdminCategoryForm", new GenreForm { GenreId = genre.GenreId, Name = genre.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, SupAdmin")]
        public async Task<IActionResult> Edit(GenreForm vm)
        {
            var genre = await db.Genres.FindAsync(vm.GenreId);
            if (genre == null) return NotFound();

            // Check the name stored in the database, not the submitted one
            if (DefaultCategories.Names.Contains(genre.Name))
            {
                TempData["Info"] = $"\"{genre.Name}\" is a default category and cannot be edited.";
                return RedirectToAction(nameof(Manage));
            }

            vm.Name = vm.Name?.Trim() ?? "";

            if (ModelState.IsValid &&
                await db.Genres.AnyAsync(g => g.Name == vm.Name && g.GenreId != vm.GenreId))
                ModelState.AddModelError(nameof(vm.Name), "This category already exists.");

            if (!ModelState.IsValid) return View("AdminCategoryForm", vm);

            genre.Name = vm.Name;
            await db.SaveChangesAsync();

            TempData["Info"] = $"Category \"{vm.Name}\" updated.";
            return RedirectToAction(nameof(Manage));
        }

        // ---------- Delete ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, SupAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var genre = await db.Genres.FindAsync(id);
            if (genre == null) return NotFound();

            if (DefaultCategories.Names.Contains(genre.Name))
            {
                TempData["Info"] = $"\"{genre.Name}\" is a default category and cannot be deleted.";
                return RedirectToAction(nameof(Manage));
            }

            var articleCount = await db.Entry(genre).Collection(g => g.Articles).Query().CountAsync();
            if (articleCount > 0)
            {
                TempData["Info"] = $"Cannot delete \"{genre.Name}\": {articleCount} article(s) use it.";
                return RedirectToAction(nameof(Manage));
            }

            db.Genres.Remove(genre);
            await db.SaveChangesAsync();

            TempData["Info"] = $"Category \"{genre.Name}\" deleted.";
            return RedirectToAction(nameof(Manage));
        }
    }
}

public record GenreRow(int GenreId, string Name, int ArticleCount);
public record ArticleCard(int ArticleId, string Title, DateTime? PublishedAt, string Excerpt, string? ImageLink);

public class GenreForm
{
    public int GenreId { get; set; }

    [Required(ErrorMessage = "Please enter a category name.")]
    [StringLength(50, ErrorMessage = "Name must be at most 50 characters.")]
    public string Name { get; set; } = "";
}

public static class DefaultCategories
{
    public static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Politics", "Business", "Technology", "Education",
        "Health", "World", "Sports", "Entertainment"
    };
}