using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin, SupAdmin")]
public class MemberController(DB db) : Controller
{
public IActionResult Management(string? name, string? sort, string? direction, int page = 1)
{
    ViewBag.Name = name = name?.Trim() ?? "";
    ViewBag.Sort = sort;
    ViewBag.Direction = direction;

    var searched = db.Members.Where(m => m.FirstName.Contains(name) ||
                                            m.LastName.Contains(name) ||
                                            m.Email.Contains(name));

    bool desc = direction == "des";

    IOrderedQueryable<Member> sorted = sort switch
    {
        "FirstName" => desc ? searched.OrderByDescending(m => m.FirstName) : searched.OrderBy(m => m.FirstName),
        "Email" => desc ? searched.OrderByDescending(m => m.Email) : searched.OrderBy(m => m.Email),
        "Status" => desc ? searched.OrderByDescending(m => m.IsBlocked) : searched.OrderBy(m => m.IsBlocked),
        _ => desc ? searched.OrderByDescending(m => m.LastName) : searched.OrderBy(m => m.LastName),
    };

    if (page < 1)
    {
        return RedirectToAction(null, new { name, sort, direction, page = 1 });
    }

    var model = sorted.ToPagedList(page, 10);

    if (page > model.PageCount && model.PageCount > 0)
    {
        return RedirectToAction(null, new { name, sort, direction, page = model.PageCount });
    }

    return View(model);
}

public IActionResult ManagementDetails(int userId)
{
    var member = db.Members.FirstOrDefault(m => m.UserId == userId);
    if (member == null)
    {
        TempData["Info"] = "Member not found.";
        return RedirectToAction(nameof(Management));
    }

    return View(member);
}

[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Block(int userId, bool details = false)
{
    return SetBlocked(userId, true, details);
}

[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Unblock(int userId, bool details = false)
{
    return SetBlocked(userId, false, details);
}

private IActionResult SetBlocked(int userId, bool blocked, bool details)
{
    var member = db.Members.FirstOrDefault(m => m.UserId == userId);
    if (member == null)
    {
        TempData["Info"] = "Member not found.";
        return RedirectToAction(nameof(Management));
    }

    member.IsBlocked = blocked;
    db.SaveChanges();

    string fullName = WebUtility.HtmlEncode($"{member.FirstName} {member.LastName}");
    TempData["Info"] = blocked
        ? $"Member '{fullName}' has been blocked."
        : $"Member '{fullName}' has been unblocked.";

    if (details)
    {
        return RedirectToAction(nameof(ManagementDetails), new { userId });
    }

    return RedirectToAction(nameof(Management));
}
}