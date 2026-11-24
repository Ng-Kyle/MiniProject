using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Member")]
public class SubscriptionController(DB db) : Controller
{
    async Task<Member?> GetCurrentMember()
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(idText, out var id))
            return await db.Members.FindAsync(id);

        var email = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email)) return null;

        return await db.Members.FirstOrDefaultAsync(m => m.Email == email);
    }

    public async Task<IActionResult> Index(int? genreId)
    {
        var member = await GetCurrentMember();
        if (member == null) return RedirectToAction("Login", "Account");

        var sub = await db.Subscriptions
            .FirstOrDefaultAsync(s => s.Member.UserId == member.UserId);

        ViewBag.IsSubscribed = sub?.IsActive == true;
        ViewBag.Genres = await db.Genres.OrderBy(g => g.Name).ToListAsync();
        ViewBag.GenreId = genreId;

        var query = db.Articles.Include(a => a.Genres).AsQueryable();

        if (genreId != null)
            query = query.Where(a => a.Genres.Any(g => g.GenreId == genreId));

        var latest = await query
            .OrderByDescending(a => a.PublishedAt)
            .Take(20)
            .ToListAsync();

        return View(latest);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle()
    {
        var member = await GetCurrentMember();
        if (member == null) return RedirectToAction("Login", "Account");

        var sub = await db.Subscriptions
            .FirstOrDefaultAsync(s => s.Member.UserId == member.UserId);

        if (sub == null)
        {
            db.Subscriptions.Add(new Subscription { Member = member, IsActive = true });
            TempData["Info"] = "You are now subscribed.";
        }
        else
        {
            sub.IsActive = !sub.IsActive;
            TempData["Info"] = sub.IsActive ? "You are now subscribed." : "You have unsubscribed.";
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}