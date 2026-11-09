using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Member")]
public class BookmarkController(DB db) : Controller
{
    int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // collection
    public async Task<IActionResult> Index()
    {
        var list = await db.Bookmarks
            .Where(b => b.Member.UserId == CurrentUserId)
            .Include(b => b.Article)
            .OrderByDescending(b => b.BookmarkId)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int articleId)
    {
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