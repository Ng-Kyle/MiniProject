using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

[Authorize(Roles = "Member")]
public class HistoryController(DB db) : Controller
{
    int? _uid;
    int CurrentUserId => _uid ??= db.Users
        .Where(u => u.Email == User.Identity!.Name)
        .Select(u => u.UserId)
        .First();

    // history list
    public async Task<IActionResult> Index(string? q)
    {
        int uid = CurrentUserId;

        var query = db.ReadingHistories
            .Where(h => h.Member.UserId == uid)
            .Include(h => h.Article)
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

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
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
        int uid = CurrentUserId;

        await db.ReadingHistories
            .Where(h => h.Member.UserId == uid)
            .ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }
}