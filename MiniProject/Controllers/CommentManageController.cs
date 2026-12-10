using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Admin, SupAdmin")]
public class CommentManageController(DB db) : Controller
{
    public async Task<IActionResult> Index(string? search, int? articleId)
    {
        var q = db.Comments
            .Include(c => c.Member)
            .Include(c => c.Reporter)
            .Include(c => c.Article)
            .AsQueryable();

        if (articleId != null)
            q = q.Where(c => c.Article.ArticleId == articleId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            q = q.Where(c => c.Text.Contains(search)
                          || c.Article.Title.Contains(search)
                          || (c.Member != null && c.Member.Email.Contains(search))
                          || (c.Reporter != null && c.Reporter.Email.Contains(search)));
        }

        ViewBag.Search = search;
        ViewBag.ArticleId = articleId;
        ViewBag.Articles = await db.Articles
            .Where(a => a.Status == "Published")
            .OrderBy(a => a.Title)
            .ToListAsync();

        var list = await q.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return View(list);
    }

    // delete（NoAction，delete replies first）
    [HttpPost]
    public async Task<IActionResult> Delete(int id, int? articleId)
    {
        var c = await db.Comments
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.CommentId == id);
        if (c == null) return NotFound();

        db.Comments.RemoveRange(c.Replies);
        db.Comments.Remove(c);
        await db.SaveChangesAsync();

        TempData["Info"] = "Comment deleted.";
        return RedirectToAction(nameof(Index), new { articleId });
    }
}