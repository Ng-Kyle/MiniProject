using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "SupAdmin")]
public class SupAdminController(DB db, Helper hp) : Controller
{
    public IActionResult Index()
    {
        var me = db.Users.FirstOrDefault(u => u.Email == User.Identity!.Name);
        ViewBag.FullName = me == null ? "" : $"{me.FirstName} {me.LastName}";
        ViewBag.AdminCount = db.Users.OfType<Admin>().Count();
        return View();
    }

    public IActionResult Admins(string? name, string? sort, string? direction, int page = 1)
    {
        ViewBag.Name = name = name?.Trim() ?? "";
        ViewBag.Sort = sort;
        ViewBag.Direction = direction;

        var searched = db.Users.OfType<Admin>().Where(a => a.FirstName.Contains(name) ||
                                                           a.LastName.Contains(name) ||
                                                           a.Email.Contains(name));

        bool desc = direction == "des";

        IOrderedQueryable<Admin> sorted = sort switch
        {
            "FirstName" => desc ? searched.OrderByDescending(a => a.FirstName) : searched.OrderBy(a => a.FirstName),
            "Email" => desc ? searched.OrderByDescending(a => a.Email) : searched.OrderBy(a => a.Email),
            _ => desc ? searched.OrderByDescending(a => a.LastName) : searched.OrderBy(a => a.LastName),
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

    public IActionResult Register() => View(new RegisterAdminVM());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterAdminVM vm)
    {
        string email = vm.Email?.Trim() ?? "";

        var existing = db.Users.FirstOrDefault(u => u.Email == email);

        if (existing != null)
        {
            string owner = existing switch
            {
                Member => "a member",
                Reporter => "a reporter",
                SupAdmin => "a super admin",
                Admin => "an admin",
                _ => "another user"
            };

            ModelState.AddModelError("Email", $"This email is already used by {owner}.");
        }

        if (ModelState.IsValid)
        {
            var admin = new Admin
            {
                FirstName = vm.FirstName.Trim(),
                LastName = vm.LastName.Trim(),
                Email = email,
                PasswordHash = hp.HashPassword(vm.Password)
            };

            db.Add(admin);
            await db.SaveChangesAsync();

            TempData["Info"] = $"Admin account '{WebUtility.HtmlEncode(admin.FirstName + " " + admin.LastName)}' created successfully.";
            return RedirectToAction(nameof(Admins));
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int userId)
    {
        var target = db.Users.OfType<Admin>().FirstOrDefault(a => a.UserId == userId);
        if (target == null)
        {
            TempData["Info"] = "Admin not found.";
            return RedirectToAction(nameof(Admins));
        }

        if (target.Email.Equals(User.Identity!.Name, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Info"] = "Action denied: You cannot delete your own account.";
            return RedirectToAction(nameof(Admins));
        }

        db.Users.Remove(target);
        db.SaveChanges();

        TempData["Info"] = $"Admin '{WebUtility.HtmlEncode(target.FirstName + " " + target.LastName)}' has been deleted.";
        return RedirectToAction(nameof(Admins));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(int userId)
    {
        var admin = db.Users.OfType<Admin>().FirstOrDefault(a => a.UserId == userId);
        if (admin == null)
        {
            TempData["Info"] = "Admin not found.";
            return RedirectToAction(nameof(Admins));
        }

        string fullName = $"{admin.FirstName} {admin.LastName}";
        string token = hp.CreateResetToken(admin);
        string link = Url.Action("SetNewPassword", "Account", new { token }, Request.Scheme)
                      ?? $"/Account/SetNewPassword?token={token}";

        try
        {
            hp.SendResetLinkEmail(admin, link, "A super administrator has asked for your password to be reset.");
            db.SaveChanges();

            TempData["Info"] = $"A password reset link has been emailed to '{WebUtility.HtmlEncode(fullName)}'.";
        }
        catch
        {
            TempData["Info"] = "We could not send the email. Nothing was changed.";
        }

        return RedirectToAction(nameof(Admins));
    }
}