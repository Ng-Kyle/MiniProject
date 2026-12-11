using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using System.Net.Mail;

namespace MiniProject.Controllers;

public class AccountController(DB db, Helper hp) : Controller
{
    public bool CheckEmail(string email)
    {
        return !db.Users.Any(u => u.Email == email);
    }

    public IActionResult Login(string? returnURL)
    {
        if (!string.IsNullOrEmpty(returnURL))
        {
            TempData["Info"] = "Your session has expired or you are not logged in. Please login again.";
        }

        ViewBag.ReturnURL = returnURL;
        return View();
    }

    [HttpPost]
    public IActionResult Login(LoginVM vm, string? returnURL)
    {
        var u = db.Users.FirstOrDefault(x => x.Email == vm.Email);

        if (u == null || !hp.VerifyPassword(u.PasswordHash, vm.Password))
        {
            ModelState.AddModelError("", "Login credentials do not match.");

            if (u == null)
            {
                ModelState.Remove(nameof(vm.Email));
                vm.Email = "";
            }
        }
        else if (u is Member { IsBlocked: true })
        {
            ModelState.AddModelError("", "Your account has been blocked. Please contact an administrator.");
        }

        if (ModelState.IsValid)
        {
            hp.SignIn(u!.Email, u.Role);

            if (!string.IsNullOrEmpty(returnURL) && Url.IsLocalUrl(returnURL))
            {
                return Redirect(returnURL);
            }

            if (u.Role == "Admin")
            {
                return RedirectToAction("List", "Article");
            }
            else if (u.Role == "Reporter")
            {
                return RedirectToAction("List", "Article");
            }

            return RedirectToAction("Index", "Home");
        }

        ViewBag.ReturnURL = returnURL;
        return View(vm);
    }

    public IActionResult Logout()
    {
        hp.SignOut();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        TempData["Info"] = "You are not authorized to access that page.";
        if (User.IsInRole("Admin"))
        {
            return RedirectToAction("Index", "Admin");
        }
        else
        {
            return RedirectToAction("Index", "Home");
        }
    }

    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVM vm)
    {
        if (db.Users.Any(u => u.Email == vm.Email))
        {
            ModelState.AddModelError("Email", "Email already in use.");

        }

        string? captcha = Request.Form["g-recaptcha-response"];
        if (!await hp.VerifyCaptcha(captcha))
        {
            ModelState.AddModelError("", "Please confirm that you are not a robot.");
        }

        if (ModelState.IsValid)
        {
            var member = new Member
            {
                FirstName = vm.FirstName.Trim(),
                LastName = vm.LastName.Trim(),
                Email = vm.Email.Trim(),
                PasswordHash = hp.HashPassword(vm.Password)
            };

            db.Members.Add(member);
            await db.SaveChangesAsync();

            TempData["Info"] = "Register successfully. Please login.";
            return RedirectToAction("Login");
        }

        return View(vm);
    }

    public IActionResult ResetPassword() => View();

    [HttpPost]
    public IActionResult ResetPassword(ResetPasswordVM vm)
    {
        var u = db.Users.FirstOrDefault(x => x.Email == vm.Email);

        if (u == null)
        {
            ModelState.AddModelError("Email", "Email address not found.");
        }

        if (ModelState.IsValid)
        {
            if (u is Member)
            {
                string randomPass = hp.RandomPassword();
                u.PasswordHash = hp.HashPassword(randomPass);
                db.SaveChanges();

                string fullName = $"{u.FirstName} {u.LastName}";
                var mail = new MailMessage();

                mail.From = new MailAddress("anonfigures@gmail.com", "Online News Support");
                mail.To.Add(new MailAddress(u.Email, fullName));
                mail.Subject = "Reset Password - Online News System";
                mail.IsBodyHtml = true;

                string loginUrl = Url.Action("Login", "Account", null, Request.Scheme) ?? "/Account/Login";

                mail.Body = $@"
                <div style=""max-width: 500px; margin: 20px auto; background-color: #FFF4ED; border: 2px solid #000000; border-radius: 12px; padding: 24px; font-family: Arial, sans-serif; box-shadow: 4px 4px 0px #000000;"">
                    <h2 style=""color: #000000; margin-top: 0; padding-bottom: 10px; border-bottom: 2px solid #000000;"">Online News System</h2>
                
                    <p style=""font-size: 16px; color: #111111;"">Hello <b>{fullName}</b>,</p>
                    <p style=""font-size: 14px; color: #333333; line-height: 1.5;"">
                        We received a request to reset your password. Your temporary password is:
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
                    TempData["Info"] = "A temporary password has been sent to your email.If that email is registered, we've sent a link";
                }
                catch
                {
                    TempData["Info"] = $"Password reset to <b>{randomPass}</b> (Email proxy failed).";
                }
            }
            else
            {
                string token = hp.CreateResetToken(u!);
                string link = Url.Action("SetNewPassword", "Account", new { token }, Request.Scheme)
                              ?? $"/Account/SetNewPassword?token={token}";

                try
                {
                    hp.SendResetLinkEmail(u!, link, "We received a request to reset your password.");
                    db.SaveChanges();
                    TempData["Info"] = "A password reset link has been sent to your email.";
                }
                catch
                {
                    TempData["Info"] = "We could not send the email. Please try again later.";
                }
            }

            return RedirectToAction("Login");
        }

        return View(vm);
    }

    public IActionResult SetNewPassword(string? token)
    {
        var u = FindUserByResetToken(token);
        if (u == null)
        {
            TempData["Info"] = "This reset link is invalid or has expired. Please request a new one.";
            return RedirectToAction("ResetPassword");
        }

        return View(new SetNewPasswordVM { Token = token! });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetNewPassword(SetNewPasswordVM vm)
    {
        var u = FindUserByResetToken(vm.Token);
        if (u == null)
        {
            TempData["Info"] = "This reset link is invalid or has expired. Please request a new one.";
            return RedirectToAction("ResetPassword");
        }

        if (ModelState.IsValid)
        {
            u.PasswordHash = hp.HashPassword(vm.New);

            u.ResetTokenHash = null;
            u.ResetTokenExpiry = null;

            db.SaveChanges();

            TempData["Info"] = "Your password has been changed. Please login with your new password.";
            return RedirectToAction("Login");
        }

        return View(vm);
    }

    private User? FindUserByResetToken(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        string hash = hp.HashToken(token);
        DateTime now = DateTime.UtcNow;

        return db.Users.FirstOrDefault(x => x.ResetTokenHash == hash && x.ResetTokenExpiry > now);
    }

    [Authorize(Roles = "Member, Reporter")]
    public IActionResult Profile()
    {
        var u = db.Users.FirstOrDefault(x => x.Email == User.Identity!.Name);
        if (u == null) return RedirectToAction("Index", "Home");

        return View(u);
    }

    [Authorize(Roles = "Member, Reporter")]
    public IActionResult UpdateProfile()
    {
        var m = db.Users.FirstOrDefault(x => x.Email == User.Identity!.Name);
        if (m == null) return RedirectToAction("Index", "Home");

        var vm = new UpdateProfileVM
        {
            Email = m.Email,
            FirstName = m.FirstName,
            LastName = m.LastName
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "Member, Reporter")]
    public IActionResult UpdateProfile(UpdateProfileVM vm)
    {
        var m = db.Users.FirstOrDefault(x => x.Email == User.Identity!.Name);
        if (m == null) return RedirectToAction("Index", "Home");

        if (ModelState.IsValid)
        {
            m.FirstName = vm.FirstName.Trim();
            m.LastName = vm.LastName.Trim();

            db.SaveChanges();
            TempData["Info"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        vm.Email = m.Email;
        return View(vm);
    }

    [Authorize]
    public IActionResult UpdatePassword() => View();

    [HttpPost]
    [Authorize]
    public IActionResult UpdatePassword(UpdatePasswordVM vm)
    {
        var u = db.Users.FirstOrDefault(x => x.Email == User.Identity!.Name);
        if (u == null) return RedirectToAction("Index", "Home");

        if (!hp.VerifyPassword(u.PasswordHash, vm.Current))
        {
            ModelState.AddModelError("Current", "Current password is incorrect.");
        }

        if (ModelState.IsValid)
        {
            u.PasswordHash = hp.HashPassword(vm.New);
            db.SaveChanges();

            TempData["Info"] = "Password updated successfully.";
            return RedirectToAction("Profile");
        }

        return View(vm);
    }
}