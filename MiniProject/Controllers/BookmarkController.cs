using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize(Roles = "Member")]
public class BookmarkController(DB db) : Controller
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

    // collection
    public async Task<IActionResult> Index(string? searchString, string? sortOrder)
    {
        if (!await IsSubscribed())
        {
            ViewBag.Message = "Subscribe to save articles to your bookmarks.";
            ViewBag.EmptyText = "Subscribe to view your collection here.";
            return View("NeedSubscribe", "My Collection");
        }

        // the view reads these to keep the search box and sort dropdown filled in
        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentSort"] = sortOrder;

        int uid = CurrentUserId;

        IQueryable<Bookmark> query = db.Bookmarks
            .Where(b => b.Member.UserId == uid)
            .Include(b => b.Article);

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var s = searchString.Trim();
            query = query.Where(b => b.Article.Title.Contains(s));
        }

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(b => b.Article.Title),
            _ => query.OrderBy(b => b.Article.Title),
        };

        var list = await query.ToListAsync();
        return View(list);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var article = await db.Articles
            .FirstOrDefaultAsync(a => a.ArticleId == id && a.Status == "Published");
        if (article == null) return NotFound();

        ViewBag.IsSubscribed = false;
        ViewBag.IsBookmarked = false;

        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Member"))
        {
            int uid = CurrentUserId;
            bool subscribed = await IsSubscribed();
            ViewBag.IsSubscribed = subscribed;

            if (subscribed)
            {
                ViewBag.IsBookmarked = await db.Bookmarks
                    .AnyAsync(b => b.Member.UserId == uid && b.Article.ArticleId == id);

                // record history（if have then no repeat）
                bool exists = await db.ReadingHistories
                    .AnyAsync(h => h.Member.UserId == uid && h.Article.ArticleId == id);
                if (!exists)
                {
                    var member = await db.Members.FindAsync(uid);
                    db.ReadingHistories.Add(new ReadingHistory { Member = member!, Article = article });
                    await db.SaveChangesAsync();
                }
            }
        }

        ViewBag.Comments = await db.Comments
            .Where(c => c.Article.ArticleId == id && c.ParentComment == null)
            .Include(c => c.Member)
            .Include(c => c.Reporter)
            .Include(c => c.Replies).ThenInclude(r => r.Member)
            .Include(c => c.Replies).ThenInclude(r => r.Reporter)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return PartialView(article);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int articleId)
    {
        if (!await IsSubscribed())
            return Json(new { needSubscribe = true });

        int uid = CurrentUserId;

        var existing = await db.Bookmarks
            .Where(b => b.Member.UserId == uid && b.Article.ArticleId == articleId)
            .ToListAsync();

        bool bookmarked;
        if (existing.Count == 0)
        {
            var member = await db.Members.FindAsync(uid);
            var article = await db.Articles.FindAsync(articleId);
            if (member == null || article == null) return NotFound();

            db.Bookmarks.Add(new Bookmark { Member = member, Article = article });
            bookmarked = true;
        }
        else
        {
            db.Bookmarks.RemoveRange(existing);
            bookmarked = false;
        }

        await db.SaveChangesAsync();
        return Json(new { bookmarked });
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        // no subscribe cannot bookmark
        if (!await IsSubscribed())
            return RedirectToAction(nameof(Index));

        int uid = CurrentUserId;

        var bm = await db.Bookmarks
            .FirstOrDefaultAsync(b => b.BookmarkId == id && b.Member.UserId == uid);
        if (bm != null)
        {
            db.Bookmarks.Remove(bm);
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}