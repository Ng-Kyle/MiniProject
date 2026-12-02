using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using MiniProject.Models;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin")]
public class MemberController(DB db, Helper hp) : Controller
{
    public IActionResult Management(string? name, string? sort, string? direction, int page = 1)
    {
        ViewBag.Name = name = name?.Trim() ?? "";
        var searched = db.Members.Include(m => m.FirstName.Contains(name) || 
                                               m.LastName.Contains(name) || 
                                               m.Email.Contains(name));

        ViewBag.Sort = sort;
        ViewBag.Direction = direction;

        Func<Member, object> fSort = sort switch
        {
            "FirstName" => member => member.FirstName,
            "LastName" => member => member.LastName,
            "Email" => member => member.Email,
            _ => member => member.LastName
        };
        var sorted = direction == "des" ? searched.OrderByDescending(fSort) : searched.OrderBy(fSort);

        if (page < 1)
        {
            return RedirectToAction(null, new { name, sort, direction, page = 1 });
        }

        var a = sorted.ToPagedList(page, 10);
        if (page > a.PageCount && a.PageCount > 0)
        {
            return RedirectToAction(null, new { name, sort, direction, page = a.PageCount });
        }
        if (Request.IsAjax())
        {
            return PartialView("AdminMemberTable", a);
        }
        return View(a);
    }

    public IActionResult ManagementDetails(int userId)
    {
        var user = db.Members.FirstOrDefault(m => m.UserId == userId);
        if (user == null)
        {
            return RedirectToAction("Management");
        }
        return View(user);
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(idClaim, out int id))
        {
            return id;
        }

        var identifier = User.Identity?.Name;
        if (!string.IsNullOrEmpty(identifier))
        {
            var member = db.Members.FirstOrDefault(m => m.Email == identifier);
            if (member != null)
            {
                return member.UserId;
            }
        }

        return 0;
    }

}