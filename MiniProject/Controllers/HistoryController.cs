using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Member")]
public class HistoryController(DB db) : Controller
{
    int? _uid;
    int CurrentUserId => _uid ??= db.Users
        .Where(u => u.Email == User.Identity!.Name)
        .Select(u => u.UserId)
        .First();

    // subscribe
    async Task<bool> IsSubscribed()
    {
        int uid = CurrentUserId;
        return await db.Subscriptions
            .AnyAsync(s => s.Member.UserId == uid && s.IsActive);
    }

    // history list
    public async Task<IActionResult> Index(string? searchString, string? sortOrder)
    {
        if (!await IsSubscribed())
        {
            ViewBag.Message = "Subscribe to keep track of the articles you read.";
            ViewBag.EmptyText = "Subscribe to view your reading history here.";
            return View("NeedSubscribe", "Reading History");
        }

        int uid = CurrentUserId;

        IQueryable<ReadingHistory> query = db.ReadingHistories
            .Where(h => h.Member.UserId == uid)
            .Include(h => h.Article);

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var s = searchString.Trim();
            query = query.Where(h => h.Article.Title.Contains(s));
        }

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(h => h.Article.Title),
            _ => query.OrderBy(h => h.Article.Title),
        };

        var list = await query.ToListAsync();

        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentSort"] = sortOrder;

        return View(list);
}

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        if (!await IsSubscribed())
            return RedirectToAction(nameof(Index));

        int uid = CurrentUserId;

        var h = await db.ReadingHistories
            .FirstOrDefaultAsync(x => x.ReadingHistoryId == id && x.Member.UserId == uid);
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
        if (!await IsSubscribed())
            return RedirectToAction(nameof(Index));

        int uid = CurrentUserId;

        await db.ReadingHistories
            .Where(h => h.Member.UserId == uid)
            .ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }
}