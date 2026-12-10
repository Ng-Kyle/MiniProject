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
    public async Task<IActionResult> Index(int? articleId)
    {
        int uid = CurrentUserId;

        IQueryable<Comment> q = db.Comments
            .Include(c => c.Member)
            .Include(c => c.Reporter)
            .Include(c => c.Article)
            .Include(c => c.Replies).ThenInclude(r => r.Member)
            .Include(c => c.Replies).ThenInclude(r => r.Reporter)
            .Where(c => c.Article.Reporter.UserId == uid && c.ParentComment == null);

        if (articleId != null)
            q = q.Where(c => c.Article.ArticleId == articleId);

        ViewBag.ArticleId = articleId;
        ViewBag.Articles = await db.Articles
            .Where(a => a.Reporter.UserId == uid && a.Status == "Published")
            .OrderBy(a => a.Title)
            .ToListAsync();

        var list = await q.OrderByDescending(c => c.CreatedAt).ToListAsync();

        if (Request.IsAjax())
            return PartialView("_CommentList", list);

        return View(list);
    }

    // Create comment or reply on MY article only
    [HttpPost]
    public async Task<IActionResult> Add(int articleId, string text, int? parentId)
    {
        if (string.IsNullOrWhiteSpace(text))
            return RedirectToAction(nameof(Index));

        int uid = CurrentUserId;

        var article = await db.Articles
            .FirstOrDefaultAsync(a => a.ArticleId == articleId && a.Reporter.UserId == uid);
        if (article == null) return NotFound();

        var reporter = await db.Reporters.FindAsync(uid);

        Comment? parent = null;
        if (parentId != null)
        {
            parent = await db.Comments
                .Include(c => c.Article)
                .FirstOrDefaultAsync(c => c.CommentId == parentId);
            if (parent == null || parent.Article.ArticleId != articleId)
                return BadRequest();

            // only one level of replies
            if (parent.ParentCommentId != null)
                parent = await db.Comments.FindAsync(parent.ParentCommentId);
        }

        db.Comments.Add(new Comment
        {
            Text = text.Trim(),
            CreatedAt = DateTime.Now,
            Article = article,
            Reporter = reporter,
            ParentComment = parent
        });
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new { articleId });
    }

    // Update only comments the reporter wrote by himself
    [HttpPost]
    public async Task<IActionResult> Edit(int id, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["Info"] = "Comment cannot be empty.";
            return RedirectToAction(nameof(Index));
        }

        int uid = CurrentUserId;

        var c = await db.Comments
            .Include(x => x.Article)
            .FirstOrDefaultAsync(x => x.CommentId == id && x.Reporter!.UserId == uid);
        if (c == null) return NotFound();

        c.Text = text.Trim();
        c.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new { articleId = c.Article.ArticleId });
    }

    // Delete only comments the reporter wrote by himself
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        int uid = CurrentUserId;

        var c = await db.Comments
            .Include(x => x.Article)
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.CommentId == id && x.Reporter!.UserId == uid);
        if (c == null) return NotFound();

        int articleId = c.Article.ArticleId;
        db.Comments.RemoveRange(c.Replies);
        db.Comments.Remove(c);
        await db.SaveChangesAsync();

        TempData["Info"] = "Comment deleted.";
        return RedirectToAction(nameof(Index), new { articleId });
    }
}