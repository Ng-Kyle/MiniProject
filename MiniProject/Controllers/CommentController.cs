using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Member")]
public class CommentController(DB db) : Controller
{
    int? _uid;
    int CurrentUserId => _uid ??= db.Users
        .Where(u => u.Email == User.Identity!.Name)
        .Select(u => u.UserId)
        .First();

    async Task<bool> IsSubscribed()
    {
        int uid = CurrentUserId;
        return await db.Subscriptions
            .AnyAsync(s => s.Member.UserId == uid && s.IsActive);
    }

    // AJAX
    async Task<IActionResult> Done(int articleId)
    {
        if (!Request.IsAjax())
            return RedirectToAction("Details", "Article", new { articleId });

        var article = await db.Articles.FindAsync(articleId);
        if (article == null) return NotFound();

        ViewBag.IsSubscribed = await IsSubscribed();
        ViewBag.Comments = await db.Comments
            .Where(c => c.Article.ArticleId == articleId && c.ParentComment == null)
            .Include(c => c.Member)
            .Include(c => c.Reporter)
            .Include(c => c.Replies).ThenInclude(r => r.Member)
            .Include(c => c.Replies).ThenInclude(r => r.Reporter)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return PartialView("~/Views/Comment/Comments.cshtml", article);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int articleId, string text, int? parentId)
    {
        if (!await IsSubscribed())
        {
            TempData["Info"] = "Please subscribe to write comments.";
            return await Done(articleId);
        }

        if (string.IsNullOrWhiteSpace(text))
            return await Done(articleId);

        int uid = CurrentUserId;
        var article = await db.Articles.FindAsync(articleId);
        var member = await db.Members.FindAsync(uid);
        if (article == null || member == null) return NotFound();

        Comment? parent = null;
        if (parentId != null)
        {
            parent = await db.Comments
                .Include(c => c.Article)
                .FirstOrDefaultAsync(c => c.CommentId == parentId);
            if (parent == null || parent.Article.ArticleId != articleId)
                return BadRequest();

            if (parent.ParentCommentId != null)
                parent = await db.Comments.FindAsync(parent.ParentCommentId);
        }

        db.Comments.Add(new Comment
        {
            Text = text.Trim(),
            CreatedAt = DateTime.Now,
            Article = article,
            Member = member,
            ParentComment = parent
        });
        await db.SaveChangesAsync();

        return await Done(articleId);
    }

    // edit on article page
    [HttpPost]
    public async Task<IActionResult> Edit(int id, string text)
    {
        int uid = CurrentUserId;

        var c = await db.Comments
            .Include(x => x.Article)
            .FirstOrDefaultAsync(x => x.CommentId == id && x.Member!.UserId == uid);
        if (c == null) return NotFound();

        int articleId = c.Article.ArticleId;

        if (!await IsSubscribed())
        {
            TempData["Info"] = "Please subscribe to edit comments.";
            return await Done(articleId);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["Info"] = "Comment cannot be empty.";
            return await Done(articleId);
        }

        c.Text = text.Trim();
        c.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();

        return await Done(articleId);
    }

    // delete comment include replies commentx
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        int uid = CurrentUserId;

        var c = await db.Comments
            .Include(x => x.Article)
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.CommentId == id && x.Member!.UserId == uid);
        if (c == null) return NotFound();

        int articleId = c.Article.ArticleId;
        db.Comments.RemoveRange(c.Replies);
        db.Comments.Remove(c);
        await db.SaveChangesAsync();

        return await Done(articleId);
    }
}