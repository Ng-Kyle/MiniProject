using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;

[Authorize]
public class SubscriptionController(
    DB db,
    IWebHostEnvironment env,
    IServiceScopeFactory scopeFactory,
    IConfiguration config,
    ILogger<SubscriptionController> logger) : Controller
{
    readonly bool jobStarted = NewsletterJob.EnsureStarted(env, scopeFactory, config, logger);

    bool IsAjax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    async Task<Member?> GetCurrentMember()
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(idText, out var id))
            return await db.Members.FindAsync(id);

        var email = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email)) return null;

        return await db.Members.FirstOrDefaultAsync(m => m.Email == email);
    }

    // ===================== Member =====================

    [Authorize(Roles = "Member")]
    public async Task<IActionResult> Index(string? q)
    {
        var member = await GetCurrentMember();
        if (member == null) return RedirectToAction("Login", "Account");

        var subscribed = await db.Subscriptions
            .AnyAsync(s => s.Member.UserId == member.UserId && s.IsActive);

        ViewBag.IsSubscribed = subscribed;
        ViewBag.Q = q;

        var rows = new List<NewsletterRow>();
        if (subscribed)
        {
            var sent = NewsletterStore.All().Where(i => i.SentAt != null).ToList();
            var ids = sent.Select(i => i.ArticleId).ToList();

            var query = db.Articles.Where(a => ids.Contains(a.ArticleId));
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(a => a.Title.Contains(q));
            }
            var articles = await query.ToListAsync();

            rows = (from i in sent
                    join a in articles on i.ArticleId equals a.ArticleId
                    orderby i.SentAt descending, a.PublishedAt descending
                    select new NewsletterRow(a, i)).ToList();
        }

        if (IsAjax) return PartialView("List", rows);
        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Member")]
    public async Task<IActionResult> Toggle()
    {
        var member = await GetCurrentMember();
        if (member == null) return RedirectToAction("Login", "Account");

        var sub = await db.Subscriptions
            .FirstOrDefaultAsync(s => s.Member.UserId == member.UserId);

        bool subscribed;
        if (sub == null)
        {
            db.Subscriptions.Add(new Subscription { Member = member, IsActive = true });
            subscribed = true;
        }
        else
        {
            sub.IsActive = !sub.IsActive;
            subscribed = sub.IsActive;
        }

        await db.SaveChangesAsync();

        if (IsAjax) return Json(new { subscribed });

        TempData["Info"] = subscribed
            ? "You are now subscribed to the newsletter."
            : "You have unsubscribed. You will no longer receive newsletter emails.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== Admin =====================

    [Authorize(Roles = "Admin, SupAdmin")]
    public async Task<IActionResult> Subscribers(string? q)
    {
        var query = db.Subscriptions
            .Include(s => s.Member)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(s => s.Member.Email.Contains(q));
        }

        var list = await query.OrderBy(s => s.Member.Email).ToListAsync();

        if (IsAjax) return PartialView("AdminSubscriberList", list);

        ViewBag.Q = q;
        return View("AdminSubscribers", list);
    }

    [Authorize(Roles = "Admin, SupAdmin")]
    public async Task<IActionResult> Send(string? q)
    {
        var items = NewsletterStore.All();
        var taken = items.Select(i => i.ArticleId).ToList();

        var query = db.Articles.Where(a => a.PublishedAt != null && !taken.Contains(a.ArticleId));
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(a => a.Title.Contains(q));
        }

        var picks = await query
            .OrderByDescending(a => a.PublishedAt)
            .Take(50)
            .ToListAsync();

        if (IsAjax) return PartialView("AdminNewsletterPicker", picks);

        var featured = await db.Articles
            .Where(a => taken.Contains(a.ArticleId))
            .ToListAsync();

        var rows = (from i in items
                    join a in featured on i.ArticleId equals a.ArticleId
                    orderby i.ScheduledAt descending, a.Title
                    select new NewsletterRow(a, i)).ToList();

        ViewBag.DefaultTime = DateTime.Now.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm");
        return View("AdminNewsletter", new NewsletterPage(picks, rows));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, SupAdmin")]
    public async Task<IActionResult> Schedule(DateTime? scheduledAt, List<int> articleIds)
    {
        if (scheduledAt == null || articleIds.Count == 0)
        {
            TempData["Info"] = "Choose a send time and select at least one article.";
            return RedirectToAction(nameof(Send));
        }

        if (scheduledAt.Value <= DateTime.Now)
        {
            TempData["Info"] = "Please choose a date and time in the future.";
            return RedirectToAction(nameof(Send));
        }

        var valid = await db.Articles
            .Where(a => articleIds.Contains(a.ArticleId))
            .Select(a => a.ArticleId)
            .ToListAsync();

        NewsletterStore.Schedule(valid, scheduledAt.Value);

        TempData["Info"] = $"{valid.Count} article(s) scheduled for {scheduledAt:dd MMM yyyy, HH:mm}.";
        return RedirectToAction(nameof(Send));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, SupAdmin")]
    public IActionResult Remove(int id)
    {
        if (NewsletterStore.Remove(id))
            TempData["Info"] = "Article removed from the newsletter.";
        return RedirectToAction(nameof(Send));
    }
}

public class NewsletterItem
{
    public int ArticleId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
}

public record NewsletterRow(Article Article, NewsletterItem Item);

public record NewsletterPage(List<Article> Articles, List<NewsletterRow> Rows);

public static class NewsletterStore
{
    static readonly object gate = new();
    static string? path;
    static List<NewsletterItem> items = [];

    public static void Init(string root)
    {
        lock (gate)
        {
            if (path != null) return;
            var dir = Path.Combine(root, "App_Data");
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, "newsletter.json");
            if (File.Exists(path))
                items = JsonSerializer.Deserialize<List<NewsletterItem>>(File.ReadAllText(path)) ?? [];
        }
    }

    public static List<NewsletterItem> All()
    {
        lock (gate) return items.ToList();
    }

    public static List<NewsletterItem> Due(DateTime now)
    {
        lock (gate) return items.Where(i => i.SentAt == null && i.ScheduledAt <= now).ToList();
    }

    public static void Schedule(IEnumerable<int> articleIds, DateTime at)
    {
        lock (gate)
        {
            foreach (var id in articleIds)
            {
                if (items.Any(i => i.ArticleId == id)) continue;
                items.Add(new NewsletterItem { ArticleId = id, ScheduledAt = at });
            }
            Save();
        }
    }

    public static bool Remove(int articleId)
    {
        lock (gate)
        {
            var removed = items.RemoveAll(i => i.ArticleId == articleId && i.SentAt == null) > 0;
            if (removed) Save();
            return removed;
        }
    }

    public static void MarkSent(IEnumerable<int> articleIds, DateTime now)
    {
        lock (gate)
        {
            foreach (var i in items.Where(i => articleIds.Contains(i.ArticleId)))
                i.SentAt = now;
            Save();
        }
    }

    static void Save()
    {
        File.WriteAllText(path!, JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public static class NewsletterJob
{
    static int started;
    static int running;
    static Timer? timer;

    public static bool EnsureStarted(IWebHostEnvironment env, IServiceScopeFactory sf, IConfiguration cfg, ILogger log)
    {
        NewsletterStore.Init(env.ContentRootPath);

        if (Interlocked.Exchange(ref started, 1) == 0)
            timer = new Timer(_ => _ = RunAsync(sf, cfg, log), null, TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1));

        return true;
    }

    static async Task RunAsync(IServiceScopeFactory sf, IConfiguration cfg, ILogger log)
    {
        if (Interlocked.Exchange(ref running, 1) == 1) return;
        try
        {
            var due = NewsletterStore.Due(DateTime.Now);
            if (due.Count == 0) return;

            using var scope = sf.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DB>();

            var ids = due.Select(d => d.ArticleId).ToList();
            var titles = await db.Articles
                .Where(a => ids.Contains(a.ArticleId))
                .ToDictionaryAsync(a => a.ArticleId, a => a.Title);

            var emails = await db.Subscriptions
                .Where(s => s.IsActive)
                .Select(s => s.Member.Email)
                .ToListAsync();

            using var smtp = new SmtpClient(cfg["Smtp:Host"], int.Parse(cfg["Smtp:Port"] ?? "587"))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(cfg["Smtp:User"], cfg["Smtp:Pass"])
            };

            foreach (var batch in due.GroupBy(d => d.ScheduledAt))
            {
                var batchIds = batch.Select(d => d.ArticleId).ToList();
                var articles = batchIds.Where(titles.ContainsKey).Select(id => (Id: id, Title: titles[id])).ToList();

                if (articles.Count > 0)
                {
                    var body = BuildBody(cfg, articles);
                    var subject = $"New featured articles - {batch.Key:dd MMM yyyy}";

                    foreach (var email in emails)
                    {
                        try
                        {
                            using var msg = new MailMessage(cfg["Smtp:From"]!, email, subject, body) { IsBodyHtml = true };
                            await smtp.SendMailAsync(msg);
                        }
                        catch (Exception ex)
                        {
                            log.LogWarning(ex, "Could not send newsletter to {Email}", email);
                        }
                    }
                }

                NewsletterStore.MarkSent(batchIds, DateTime.Now);
            }
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Newsletter job failed");
        }
        finally
        {
            Interlocked.Exchange(ref running, 0);
        }
    }

    static string BuildBody(IConfiguration cfg, List<(int Id, string Title)> articles)
    {
        var baseUrl = (cfg["App:BaseUrl"] ?? "").TrimEnd('/');
        var sb = new StringBuilder();
        sb.Append("<h2>New featured articles</h2><ul>");
        foreach (var a in articles)
            sb.Append($"<li><a href=\"{baseUrl}/Article/Details?articleId={a.Id}\">{WebUtility.HtmlEncode(a.Title)}</a></li>");
        sb.Append("</ul>");
        sb.Append($"<p><a href=\"{baseUrl}/Subscription\">View the newsletter on the site</a></p>");
        sb.Append($"<p style=\"color:#666;font-size:12px\">You are receiving this because you subscribed. <a href=\"{baseUrl}/Subscription\">Unsubscribe</a></p>");
        return sb.ToString();
    }
}