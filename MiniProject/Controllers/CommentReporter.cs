using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Reporter")]
public class CommentReporterController(DB db) : Controller
{
    int? _uid;
    int CurrentUserId => _uid ??= db.Users
        .Where(u => u.Email == User.Identity!.Name)
        .Select(u => u.UserId)
        .First();

    // Read all article comments and replies
    public async Task<IActionResult> Index()
    {
        int uid = CurrentUserId;

        var list = await db.Comments
            .Include(c => c.Member)
            .Include(c => c.Article)
            .Where(c => c.Article.Reporter.UserId == uid)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        return View(list);
    }
}