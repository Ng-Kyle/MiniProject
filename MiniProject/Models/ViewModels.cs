using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using X.PagedList;

namespace MiniProject.Models;

#nullable disable warnings

// View Models ----------------------------------------------------------------

public class LoginVM
{
    [Required(ErrorMessage = "Your email is required.")]
    [StringLength(100, ErrorMessage = "Your email cannot exceed 100 characters.")]
    [EmailAddress(ErrorMessage = "This is not a valid email address.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    public bool RememberMe { get; set; }
}

public class RegisterVM
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    [DisplayName("First Name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    [DisplayName("Last Name")]
    public string LastName { get; set; }

    [Required(ErrorMessage = "Your email is required.")]
    [StringLength(100, ErrorMessage = "Your email cannot exceed 100 characters.")]
    [EmailAddress(ErrorMessage = "This is not a valid email address.")]
    [Remote("CheckEmail", "Account", ErrorMessage = "Email already in use.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Password must be at least 8 characters with a letter, a number and a symbol.")]
    public string Password { get; set; }

    [Required(ErrorMessage = "Your passwords do not match."), Compare("Password", ErrorMessage = "Your passwords do not match."), DataType(DataType.Password)]
    [DisplayName("Confirm Password")]
    public string Confirm { get; set; }


}

public class ResetPasswordVM
{
    [Required(ErrorMessage = "Your email is required.")]
    [StringLength(100, ErrorMessage = "Your email cannot exceed 100 characters.")]
    [EmailAddress(ErrorMessage = "This is not a valid email address.")]
    public string Email { get; set; }
}

public class UpdateProfileVM
{
    public string? Email { get; set; }

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    [DisplayName("First Name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    [DisplayName("Last Name")]
    public string LastName { get; set; }
}

public class UpdatePasswordVM
{
    [Required(ErrorMessage = "Your password is required.")]
    [DisplayName("Current Password")]
    public string Current { get; set; }

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Password must be at least 8 characters with a letter, a number and a symbol.")]
    [DisplayName("New Password")]
    public string New { get; set; }

    [Required(ErrorMessage = "Your passwords do not match."), Compare("New", ErrorMessage = "Your passwords do not match."), DataType(DataType.Password)]
    [DisplayName("Confirm Password")]
    public string Confirm { get; set; }
}

public class SetNewPasswordVM
{
    public string Token { get; set; }

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Password must be at least 8 characters with a letter, a number and a symbol.")]
    [DisplayName("New Password")]
    public string New { get; set; }

    [Required(ErrorMessage = "Your passwords do not match."), Compare("New", ErrorMessage = "Your passwords do not match."), DataType(DataType.Password)]
    [DisplayName("Confirm Password")]
    public string Confirm { get; set; }
}


public class RegisterAdminVM
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    [DisplayName("First Name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    [DisplayName("Last Name")]
    public string LastName { get; set; }

    [Required(ErrorMessage = "Your email is required.")]
    [StringLength(100, ErrorMessage = "Your email cannot exceed 100 characters.")]
    [EmailAddress(ErrorMessage = "This is not a valid email address.")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Password must be at least 8 characters with a letter, a number and a symbol.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Your passwords do not match."), Compare("Password", ErrorMessage = "Your passwords do not match."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = null!;
}


public class ArticleCreateVM
{
    [Required, StringLength(255)]
    public string Title { get; set; }
    [Required]
    public string HTMLContent { get; set; }
    [Required]
    public int Category { get; set; }
    [Required]
    public IFormFile CoverImage { get; set; }
}

public class ArticleEditVM
{
    [Required]
    public int ArticleId { get; set; }
    [Required, StringLength(255)]
    public string Title { get; set; }
    [Required]
    public string HTMLContent { get; set; }
    [Required]
    public int Category { get; set; }
    public IFormFile? CoverImage { get; set; }
    public string? ExistingImage { get; set; }
}

public class RegisterReporterVM
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    [DisplayName("First Name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    [DisplayName("Last Name")]
    public string LastName { get; set; }

    [Required(ErrorMessage = "Your email is required.")]
    [StringLength(100, ErrorMessage = "Your email cannot exceed 100 characters.")]
    [EmailAddress(ErrorMessage = "This is not a valid email address.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Your password is required.")]
    [StringLength(100, ErrorMessage = "Your password cannot exceed 100 characters."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Password must be at least 8 characters with a letter, a number and a symbol.")]
    public string Password { get; set; }

    [Required(ErrorMessage = "Your passwords do not match."), Compare("Password", ErrorMessage = "Your passwords do not match."), DataType(DataType.Password)]
    [DisplayName("Confirm Password")]
    public string Confirm { get; set; }
}


public class ArticleVM
{
    public string Title { get; set; }
    public string HTMLContent { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public Reporter Reporter { get; set; }
    public Genre Genre { get; set; }
    public List<ArticleImage> ArticleImages { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
    public Advertisement? TopAdvertisement { get; set; }

    public Advertisement? BottomAdvertisement { get; set; }
}

public class AdvertisementVM
{
    public int AdvertisementId { get; set; }
    public string Title { get; set; }
    public string ImageLink { get; set; }
    public string TargetURL { get; set; }
    public string Position { get; set; }
    public bool IsActive { get; set; }
}

public class AddAdvertisementVM
{
    [Required]
    public string Title { get; set; }
    [Required]
    public IFormFile Image { get; set; }
    [Required, Url]
    public string TargetURL { get; set; }
    [Required]
    public string Position { get; set; }
}

public class EditAdvertisementVM
{
    [Required]
    public int AdvertisementId { get; set; }
    [Required]
    public string Title { get; set; }
    [Required, Url]
    public string TargetURL { get; set; }
    [Required]
    public string Position { get; set; }
    public bool IsActive { get; set; }
    public IFormFile? Image { get; set; }
    public string? ExistingImage { get; set; }
}