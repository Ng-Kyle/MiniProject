using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

[Authorize(Roles = "Member")]
public class HistoryController(DB db) : Controller
{
    int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    async Task<bool> IsSubscribed()
    {
        return await db.Subscriptions
            .AnyAsync(s => s.UserId == CurrentUserId && s.IsActive);
    }

    // history list
    public async Task<IActionResult> Index(string? q)
    {
        var list = await db.ReadingHistories
            .Where(h => h.Member.UserId == CurrentUserId)
            .Include(h => h.Article)
            .OrderByDescending(h => h.ReadingHistoryId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(h => h.Article.Title.Contains(s));
        }

        var list = await query
            .OrderByDescending(h => h.ReadingHistoryId)
            .ToListAsync();

        ViewBag.Q = q;
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var article = await db.Articles.FirstOrDefaultAsync(a => a.ArticleId == id);
        if (article == null) return NotFound();

        int uid = CurrentUserId;

        ViewBag.IsSubscribed = await IsSubscribed();
        ViewBag.IsBookmarked = await db.Bookmarks
            .AnyAsync(b => b.Member.UserId == uid && b.Article.ArticleId == id);

        bool exists = await db.ReadingHistories
            .AnyAsync(h => h.Member.UserId == uid && h.Article.ArticleId == id);
        if (!exists)
        {
            var member = await db.Members.FindAsync(uid);
            db.ReadingHistories.Add(new ReadingHistory { Member = member!, Article = article });
            await db.SaveChangesAsync();
        }

        return View(article);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var h = await db.ReadingHistories
            .FirstOrDefaultAsync(x => x.ReadingHistoryId == id && x.Member.UserId == CurrentUserId);
        if (h != null)
        {
            db.ReadingHistories.Remove(h);
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Clear()
    {
        await db.ReadingHistories
            .Where(h => h.Member.UserId == CurrentUserId)
            .ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }
}