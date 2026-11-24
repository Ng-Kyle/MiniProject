using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MiniProject.Models;
using X.PagedList;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(DB db, Helper hp) : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminDashboard = "admin_sidenav-active";
        return View();
    }

    public IActionResult Admins()
    {
        ViewBag.AdminListing = "admin_sidenav-active";
        ViewBag.Admins = db.Users.OfType<Admin>().ToList();
        return View(new RegisterAdminVM());
    }

    [HttpPost]
    public async Task<IActionResult> RegisterAdmin(RegisterAdminVM vm)
    {
        var existingUser = db.Users.FirstOrDefault(u => u.Email == vm.Email);
        if (existingUser != null)
        {
            if (existingUser.Role == "Member")
            {
                ModelState.AddModelError("Email", "This email belongs to a Member (cannot promote to Admin).");
            }
            else
            {
                ModelState.AddModelError("Email", "Email is already in use by an Admin.");
            }
        }

        if (ModelState.IsValid)
        {
            var admin = new Admin
            {
                FirstName = vm.FirstName.Trim(),
                LastName = vm.LastName.Trim(),
                Email = vm.Email.Trim(),
                PasswordHash = hp.HashPassword(vm.Password)
            };

            db.Add(admin);
            await db.SaveChangesAsync();

            TempData["Info"] = $"Admin account '{admin.FirstName} {admin.LastName}' created successfully.";
            return RedirectToAction(nameof(Admins));
        }

        ViewBag.AdminListing = "admin_sidenav-active";
        ViewBag.Admins = db.Users.OfType<Admin>().ToList();
        return View("Admins", vm);
    }

    [HttpGet]
    public IActionResult CheckEmail(string email)
    {
        var user = db.Users.FirstOrDefault(u => u.Email == email);
        if (user != null)
        {
            string message = user.Role == "Member"
                ? "This email belongs to a Member (cannot promote to Admin)."
                : "Email is already in use by an Admin.";

            return Json(new { exists = true, message });
        }

        return Json(new { exists = false });
    }



    [HttpPost]
    public IActionResult DeleteAdmin(string email)
    {
        if (email.Equals(User.Identity!.Name, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Info"] = "Action denied: You cannot delete your own admin account.";
            return RedirectToAction(nameof(Admins));
        }
        var target = db.Users.OfType<Admin>().FirstOrDefault(u => u.Email == email);
        if (target != null)
        {
            db.Users.Remove(target);
            db.SaveChanges();
            TempData["Info"] = $"Admin '{target.FirstName} {target.LastName}' has been deleted.";
        }

        return RedirectToAction(nameof(Admins));
    }

} 