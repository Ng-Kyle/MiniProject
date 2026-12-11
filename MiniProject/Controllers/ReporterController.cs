using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin, SupAdmin")]
public class ReporterController(DB db, Helper hp) : Controller
{
    public IActionResult Management(string? name, string? sort, string? direction, int page = 1)
    {
        ViewBag.Name = name = name?.Trim() ?? "";
        ViewBag.Sort = sort;
        ViewBag.Direction = direction;

        var searched = db.Users.OfType<Reporter>().Where(r => r.FirstName.Contains(name) ||
                                                              r.LastName.Contains(name) ||
                                                              r.Email.Contains(name));

        bool desc = direction == "des";

        IOrderedQueryable<Reporter> sorted = sort switch
        {
            "FirstName" => desc ? searched.OrderByDescending(r => r.FirstName) : searched.OrderBy(r => r.FirstName),
            "Email" => desc ? searched.OrderByDescending(r => r.Email) : searched.OrderBy(r => r.Email),
            _ => desc ? searched.OrderByDescending(r => r.LastName) : searched.OrderBy(r => r.LastName),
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
        var reporter = db.Users.OfType<Reporter>().FirstOrDefault(r => r.UserId == userId);
        if (reporter == null)
        {
            TempData["Info"] = "Reporter not found.";
            return RedirectToAction(nameof(Management));
        }

        return View(reporter);
    }

    public IActionResult Register() => View(new RegisterReporterVM());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterReporterVM vm)
    {
        string email = vm.Email?.Trim() ?? "";

        if (db.Users.Any(u => u.Email == email))
        {
            ModelState.AddModelError("Email", "Email already in use.");
        }

        if (ModelState.IsValid)
        {
            var reporter = new Reporter
            {
                FirstName = vm.FirstName.Trim(),
                LastName = vm.LastName.Trim(),
                Email = email,
                PasswordHash = hp.HashPassword(vm.Password)
            };

            db.Add(reporter);
            await db.SaveChangesAsync();

            TempData["Info"] = $"Reporter account '{WebUtility.HtmlEncode(reporter.FirstName + " " + reporter.LastName)}' created successfully.";
            return RedirectToAction(nameof(Management));
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int userId)
    {
        var target = db.Users.OfType<Reporter>().FirstOrDefault(r => r.UserId == userId);
        if (target == null)
        {
            TempData["Info"] = "Reporter not found.";
            return RedirectToAction(nameof(Management));
        }

        db.Users.Remove(target);
        db.SaveChanges();

        TempData["Info"] = $"Reporter '{WebUtility.HtmlEncode(target.FirstName + " " + target.LastName)}' has been deleted.";
        return RedirectToAction(nameof(Management));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(int userId)
    {
        var reporter = db.Users.OfType<Reporter>().FirstOrDefault(r => r.UserId == userId);
        if (reporter == null)
        {
            TempData["Info"] = "Reporter not found.";
            return RedirectToAction(nameof(Management));
        }

        string fullName = $"{reporter.FirstName} {reporter.LastName}";
        string token = hp.CreateResetToken(reporter);
        string link = Url.Action("SetNewPassword", "Account", new { token }, Request.Scheme)
                      ?? $"/Account/SetNewPassword?token={token}";

        try
        {
            hp.SendResetLinkEmail(reporter, link, "An administrator has asked for your password to be reset.");
            db.SaveChanges();

            TempData["Info"] = $"A password reset link has been emailed to '{WebUtility.HtmlEncode(fullName)}'.";
        }
        catch
        {
            TempData["Info"] = "We could not send the email. Nothing was changed.";
        }

        return RedirectToAction(nameof(ManagementDetails), new { userId });
    }
}