using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

[Authorize(Roles = "Member")]
public class BookmarkController(DB db) : Controller
{
    int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // collection
    public async Task<IActionResult> Index(string? q)
    {
        var list = await db.Bookmarks
            .Where(b => b.Member.UserId == CurrentUserId)
            .Include(b => b.Article)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(b => b.Article.Title.Contains(s));
        }

        var list = await query
        .OrderByDescending(b => b.BookmarkId)
        .ToListAsync();

        ViewBag.Q = q;
        return View(list);
    }

    // subscribe
    async Task<bool> IsSubscribed()
    {
        return await db.Subscriptions
            .AnyAsync(s => s.Member.UserId == CurrentUserId && s.IsActive);
    }

    public async Task<IActionResult> Details(int id)
    {
        var article = await db.Articles.FirstOrDefaultAsync(a => a.ArticleId == id);
        if (article == null) return NotFound();

        int uid = CurrentUserId;
        ViewBag.IsSubscribed = await IsSubscribed();
        ViewBag.IsBookmarked = await db.Bookmarks
            .AnyAsync(b => b.Member.UserId == uid && b.Article.ArticleId == id);

        return View(article);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int articleId)
    {
        if (!await IsSubscribed())
            return Json(new { needSubscribe = true });

        var uid = CurrentUserId;

        var bm = await db.Bookmarks
            .FirstOrDefaultAsync(b => b.Member.UserId == uid && b.Article.ArticleId == articleId);

        bool bookmarked;
        if (bm == null)
        {
            var member = await db.Members.FindAsync(uid);
            var article = await db.Articles.FindAsync(articleId);
            if (member == null || article == null) return NotFound();

            db.Bookmarks.Add(new Bookmark { Member = member, Article = article });
            bookmarked = true;
        }
        else
        {
            db.Bookmarks.Remove(bm);
            bookmarked = false;
        }

        await db.SaveChangesAsync();
        return Json(new { bookmarked });
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var bm = await db.Bookmarks
            .FirstOrDefaultAsync(b => b.BookmarkId == id && b.Member.UserId == CurrentUserId);
        if (bm != null)
        {
            db.Bookmarks.Remove(bm);
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}