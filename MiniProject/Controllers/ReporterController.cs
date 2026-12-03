using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin")]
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
            "Status" => desc ? searched.OrderByDescending(r => r.IsBlocked) : searched.OrderBy(r => r.IsBlocked),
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
        var reporter = db.Users.OfType<Reporter>().FirstOrDefault(r => r.UserId == userId);
        if (reporter == null)
        {
            TempData["Info"] = "Reporter not found.";
            return RedirectToAction(nameof(Management));
        }

        reporter.IsBlocked = blocked;
        db.SaveChanges();

        string fullName = WebUtility.HtmlEncode($"{reporter.FirstName} {reporter.LastName}");
        TempData["Info"] = blocked
            ? $"Reporter '{fullName}' has been blocked."
            : $"Reporter '{fullName}' has been unblocked.";

        if (details)
        {
            return RedirectToAction(nameof(ManagementDetails), new { userId });
        }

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

        string randomPass = hp.RandomPassword();
        string fullName = $"{reporter.FirstName} {reporter.LastName}";
        string safeName = WebUtility.HtmlEncode(fullName);
        string loginUrl = Url.Action("Login", "Account", null, Request.Scheme) ?? "/Account/Login";

        var mail = new MailMessage();
        mail.To.Add(new MailAddress(reporter.Email, fullName));
        mail.Subject = "Reset Password - Online News System";
        mail.IsBodyHtml = true;
        mail.Body = $@"
        <div style=""max-width: 500px; margin: 20px auto; background-color: #FFF4ED; border: 2px solid #000000; border-radius: 12px; padding: 24px; font-family: Arial, sans-serif; box-shadow: 4px 4px 0px #000000;"">
            <h2 style=""color: #000000; margin-top: 0; padding-bottom: 10px; border-bottom: 2px solid #000000;"">Online News System</h2>

            <p style=""font-size: 16px; color: #111111;"">Hello <b>{safeName}</b>,</p>
            <p style=""font-size: 14px; color: #333333; line-height: 1.5;"">
                An administrator has reset your password. Your temporary password is:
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

            reporter.PasswordHash = hp.HashPassword(randomPass);
            db.SaveChanges();

            TempData["Info"] = $"A temporary password has been emailed to '{WebUtility.HtmlEncode(fullName)}'.";
        }
        catch
        {
            TempData["Info"] = "We could not send the email. The password was not changed.";
        }

        return RedirectToAction(nameof(ManagementDetails), new { userId });
    }
}