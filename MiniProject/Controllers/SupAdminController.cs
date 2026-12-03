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

        if (db.Users.Any(u => u.Email == email))
        {
            ModelState.AddModelError("Email", "Email already in use.");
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

        string randomPass = hp.RandomPassword();
        string fullName = $"{admin.FirstName} {admin.LastName}";
        string safeName = WebUtility.HtmlEncode(fullName);
        string loginUrl = Url.Action("Login", "Account", null, Request.Scheme) ?? "/Account/Login";

        var mail = new MailMessage();
        mail.To.Add(new MailAddress(admin.Email, fullName));
        mail.Subject = "Reset Password - Online News System";
        mail.IsBodyHtml = true;
        mail.Body = $@"
        <div style=""max-width: 500px; margin: 20px auto; background-color: #FFF4ED; border: 2px solid #000000; border-radius: 12px; padding: 24px; font-family: Arial, sans-serif; box-shadow: 4px 4px 0px #000000;"">
            <h2 style=""color: #000000; margin-top: 0; padding-bottom: 10px; border-bottom: 2px solid #000000;"">Online News System</h2>

            <p style=""font-size: 16px; color: #111111;"">Hello <b>{safeName}</b>,</p>
            <p style=""font-size: 14px; color: #333333; line-height: 1.5;"">
                A super administrator has reset your password. Your temporary password is:
            </p>

            <div style=""text-align: center; margin: 24px 0;"">
                <span style=""display: inline-block; background-color: #FFFFFF; border: 2px dashed #000000; border-radius: 8px; padding: 12px 28px; font-size: 22px; font-weight: bold; letter-spacing: 3px; color: #D6336C;"">
                    {randomPass}
                </span>
            </div>

            <p style=""font-size: 13px; color: #555555; text-align: center;"">
                Please log in using this password and immediately change it in your profile.
            </p>

            <div style=""text-align: center; margin-top: 24px;"">
                <a href=""{loginUrl}"" style=""background-color: #FFB2BD; color: #000000; text-decoration: none; padding: 10px 24px; border: 2px solid #000000; border-radius: 6px; font-weight: bold; display: inline-block;"">
                    Go to Login
                </a>
            </div>
        </div>";

        try
        {
            hp.SendEmail(mail);

            admin.PasswordHash = hp.HashPassword(randomPass);
            db.SaveChanges();

            TempData["Info"] = $"A temporary password has been emailed to '{WebUtility.HtmlEncode(fullName)}'.";
        }
        catch
        {
            TempData["Info"] = "We could not send the email. The password was not changed.";
        }

        return RedirectToAction(nameof(Admins));
    }
}