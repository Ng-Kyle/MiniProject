using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;

namespace MiniProject.Controllers;

[Authorize(Roles = "Admin, SupAdmin")]
public class AdvertisementController(DB db, Helper hp) : Controller
{
    public IActionResult Index()
    {
        return RedirectToAction("List");
    }

    public IActionResult List(string? title, string? sort, string? direction, string? status, int page = 1)
    {
        ViewBag.aTitle = title = title?.Trim() ?? "";
        var searched = db.Advertisements.Where(a => a.Title.Contains(title));
        ViewBag.Sort = sort;
        ViewBag.Direction = direction;
        string[] statusList = ["Active", "Disabled"];
        ViewBag.StatusList = new SelectList(statusList, status);
        if (status != null)
        {
            if(status == "Active")
            {
                searched = searched.Where(a => a.IsActive == true);
            }
            if(status == "Disabled")
            {
                searched = searched.Where(a => a.IsActive == false);

            }
        }

        Func<Advertisement, object> fSort = sort switch
        {
            "Title" => advertisement => advertisement.Title,
            "Position" => advertisement => advertisement.Position,
            "URL" => advertisement => advertisement.TargetURL,
            "Status" => advertisement => advertisement.IsActive,
            _ => advertisement => advertisement.Title
        };
        var sorted = direction == "des" ? searched.OrderByDescending(fSort) : searched.OrderBy(fSort);

        if (page < 1)
        {
            return RedirectToAction(null, new { title, sort, direction, page = 1 });
        }

        var a = sorted.ToPagedList(page, 10);
        if (page > a.PageCount && a.PageCount > 0)
        {
            return RedirectToAction(null, new { title, sort, direction, page = a.PageCount });
        }
        if (Request.IsAjax())
        {
            return PartialView("AdvertisementTable", a);
        }
        return View(a);
    }
    public IActionResult Create()
    {
        string[] position = ["Top", "Bottom"];
        ViewBag.PositionList = new SelectList(position);
        return View();
    }
    [HttpPost]
    public IActionResult Create(AddAdvertisementVM vm)
    {
        vm.Title = vm.Title?.Trim();
        string[] position = ["Top", "Bottom"];
        ViewBag.PositionList = new SelectList(position);

        if(ModelState.IsValid(nameof(vm.Title)) && db.Advertisements.Any(a => a.Title.Equals(vm.Title)))
        {
            ModelState.AddModelError(nameof(vm.Title), "An advertisement with the same title already exists!");
        }
        if(ModelState.IsValid(nameof(vm.Position)) && !position.Contains(vm.Position)) 
        {
            ModelState.AddModelError(nameof(vm.Position), "Please select a valid advertisement position.");
        }
        if (!ModelState.IsValid(nameof(vm.Image)))
        {
            ModelState.AddModelError(nameof(vm.Image), "A cover image is required.");
        }
        else
        {
            var e = hp.ValidatePhoto(vm.Image);
            if (e == "")
            {
                e = hp.ValidateAdvertisement(vm.Image);
            }
            if (e != "")
            {
                ModelState.AddModelError(nameof(vm.Image), e);
            }
        }
        if (ModelState.IsValid)
        {
            Advertisement advertisement = new Advertisement()
            {
                Title = vm.Title,
                TargetURL = vm.TargetURL,
                Position = vm.Position,
                ImageLink = hp.SavePhoto(vm.Image, "images/advertisements"),
                IsActive = true,
            };
            db.Advertisements.Add(advertisement);
            db.SaveChanges();
            TempData["Info"] = "The advertisement was created.";
            return RedirectToAction("List");
        }
        return View(vm);
    }
    [HttpPost]
    public IActionResult Disable(int advertisementId)
    {
        var advertisement = db.Advertisements.FirstOrDefault(a => a.AdvertisementId == advertisementId);
        if (advertisement == null)
        {
            TempData["Info"] = "This advertisement doesn't exist.";
            return RedirectToAction("List");
        }
        if(advertisement.IsActive == false)
        {
            TempData["Info"] = "This advertisement is already disabled.";
            return RedirectToAction("List");
        }
        advertisement.IsActive = false;
        db.SaveChanges();
        TempData["Info"] = "Advertisement has been disabled.";
        return RedirectToAction("List");
    }
    [HttpPost]
    public IActionResult Enable(int advertisementId)
    {
        var advertisement = db.Advertisements.FirstOrDefault(a => a.AdvertisementId == advertisementId);
        if (advertisement == null)
        {
            TempData["Info"] = "This advertisement doesn't exist.";
            return RedirectToAction("List");
        }
        if (advertisement.IsActive == true)
        {
            TempData["Info"] = "This advertisement is already enabled.";
            return RedirectToAction("List");
        }
        advertisement.IsActive = true;
        db.SaveChanges();
        TempData["Info"] = "Advertisement has been enabled.";
        return RedirectToAction("List");
    }
    [HttpPost]
    public IActionResult Delete(int advertisementId)
    {
        var advertisement = db.Advertisements.FirstOrDefault(a => a.AdvertisementId == advertisementId);
        if (advertisement == null)
        {
            TempData["Info"] = "This advertisement doesn't exist.";
            return RedirectToAction("List");
        }
        db.Remove(advertisement);
        db.SaveChanges();
        TempData["Info"] = "Advertisement has been deleted.";
        return RedirectToAction("List");
    }

    public IActionResult Edit(int advertisementId)
    {
        var advertisement = db.Advertisements.FirstOrDefault(a => a.AdvertisementId == advertisementId);

        if (advertisement == null)
        {
            TempData["Info"] = "This advertisement doesn't exist.";
            return RedirectToAction("List");
        }
        string[] position = ["Top", "Bottom"];
        ViewBag.PositionList = new SelectList(position);

        EditAdvertisementVM vm = new EditAdvertisementVM()
        {
            AdvertisementId = advertisementId,
            Title = advertisement.Title,
            TargetURL = advertisement.TargetURL,
            ExistingImage = advertisement.ImageLink,
            Position = advertisement.Position,
            IsActive = advertisement.IsActive,
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult Edit(EditAdvertisementVM vm)
    {
        var advertisement = db.Advertisements.FirstOrDefault(a => a.AdvertisementId == vm.AdvertisementId);
        if (advertisement == null)
        {
            TempData["Info"] = "This advertisement doesn't exist.";
            return RedirectToAction("List");
        }
        vm.Title = vm.Title?.Trim();
        string[] position = ["Top", "Bottom"];
        ViewBag.PositionList = new SelectList(position);

        if (ModelState.IsValid(nameof(vm.Title)) && db.Advertisements.Any(a => a.AdvertisementId != vm.AdvertisementId && a.Title.Equals(vm.Title)))
        {
            ModelState.AddModelError(nameof(vm.Title), "An advertisement with the same title already exists!");
        }
        if (ModelState.IsValid(nameof(vm.Position)) && !position.Contains(vm.Position))
        {
            ModelState.AddModelError(nameof(vm.Position), "Please select a valid advertisement position.");
        }
        if (vm.Image != null)
        {
            var e = hp.ValidatePhoto(vm.Image);
            if (e == "")
            {
                e = hp.ValidateAdvertisement(vm.Image);
            }
            if (e != "")
            {
                ModelState.AddModelError(nameof(vm.Image), e);
            }
        }
        if (ModelState.IsValid)
        {
            advertisement.Title = vm.Title;
            advertisement.TargetURL = vm.TargetURL;
            advertisement.Position = vm.Position;
            advertisement.IsActive = vm.IsActive;

            if (vm.Image != null)
            {
                var oldImage = advertisement.ImageLink;
                var imageURL = hp.SavePhoto(vm.Image, "images/advertisements");
                advertisement.ImageLink = imageURL;
                db.SaveChanges();
                hp.DeletePhoto(oldImage, "images/advertisements");
            }
            else
            {
                db.SaveChanges();
            }
            TempData["Info"] = "The advertisement was updated.";
            return RedirectToAction("List");
        }
        return View(vm);
    }
}
