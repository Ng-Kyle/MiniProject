using Ganss.Xss;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using MiniProject.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using System.Drawing;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MiniProject
{
    public class Helper(IWebHostEnvironment en,
                        IHttpContextAccessor ct,
                        IConfiguration cf)
    {
        // ------------------------------------------------------------------------
        // Photo Upload Helper Functions
        // ------------------------------------------------------------------------

        public string ValidatePhoto(IFormFile f)
        {
            var reType = new Regex(@"^image\/(jpeg|png)$", RegexOptions.IgnoreCase);
            var reName = new Regex(@"^.+\.(jpeg|jpg|png)$", RegexOptions.IgnoreCase);

            if (!reType.IsMatch(f.ContentType) || !reName.IsMatch(f.FileName))
            {
                return "Only JPG and PNG photos are allowed.";
            }
            else if (f.Length > 1 * 1024 * 1024)
            {
                return "Photo size cannot be more than 1MB.";
            }
            return "";
        }

        public string ValidateAdvertisement(IFormFile f) 
        {
            using var stream = f.OpenReadStream();
            var imageInfo = Image.Identify(stream);

            if (imageInfo == null ||
                imageInfo.Width != 970 ||
                imageInfo.Height != 250)
            {
                return "Advertisement image resolution must be exactly 970 × 250 pixels.";
            }
            return "";
        }
        public string ValidateArticle(IFormFile f)
        {
            using var stream = f.OpenReadStream();
            var imageInfo = Image.Identify(stream);

            if (imageInfo == null ||
                imageInfo.Width != 1200 ||
                imageInfo.Height != 675)
            {
                return "Article image resolution must be exactly 1200 × 675 pixels.";
            }
            return "";
        }
        public string SavePhoto(IFormFile f, string folder)
        {
            var file = Guid.NewGuid().ToString("n") + ".jpg";
            var path = Path.Combine(en.WebRootPath, folder, file);
            using var stream = f.OpenReadStream();
            using var img = Image.Load(stream);
            img.Save(path);

            return file;
        }

        public void DeletePhoto(string file, string folder)
        {
            file = Path.GetFileName(file);
            var path = Path.Combine(en.WebRootPath, folder, file);
            File.Delete(path);
        }



        // ------------------------------------------------------------------------
        // Security Helper Functions
        // ------------------------------------------------------------------------

        private readonly PasswordHasher<object> ph = new();

        public string HashPassword(string password)
        {
            return ph.HashPassword(0, password);
        }

        public bool VerifyPassword(string hash, string password)
        {
            return ph.VerifyHashedPassword(0, hash, password)
                   == PasswordVerificationResult.Success;
        }

        public void SignIn(string email, string role)
        {
            List<Claim> claims =
            [
                new(ClaimTypes.Name, email),
                new(ClaimTypes.Role, role),
            ];

            ClaimsIdentity identity = new(claims, "Cookies");

            ClaimsPrincipal principal = new(identity);

            bool isAdmin = role == "Admin" || role == "SupAdmin"; ; 

            AuthenticationProperties properties = new()
            {
                IsPersistent = !isAdmin,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(isAdmin ? TimeSpan.FromMinutes(30) : TimeSpan.FromDays(30)),
            };

            ct.HttpContext!.SignInAsync(principal, properties);
        }
        public void SignOut()
        {
            ct.HttpContext!.SignOutAsync();
        }

        public string RandomPassword()
        {
            string s = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            string password = "";

            Random r = new();

            for (int i = 1; i <= 10; i++)
            {
                password += s[r.Next(s.Length)];
            }

            return password;
        }

        // ------------------------------------------------------------------------
        // Password Reset Link Helper Functions (Admin / SupAdmin / Reporter)
        // ------------------------------------------------------------------------

        public const int ResetLinkMinutes = 5;

        public string HashToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }


        public string CreateResetToken(User u)
        {
            string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            u.ResetTokenHash = HashToken(token);
            u.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(ResetLinkMinutes);

            return token;
        }

        public void SendResetLinkEmail(User u, string link, string reason)
        {
            string fullName = $"{u.FirstName} {u.LastName}";
            string safeName = WebUtility.HtmlEncode(fullName);
            string safeLink = WebUtility.HtmlEncode(link);

            var mail = new MailMessage();
            mail.To.Add(new MailAddress(u.Email, fullName));
            mail.Subject = "Reset Password - Online News System";
            mail.IsBodyHtml = true;
            mail.Body = $@"
            <div style=""max-width: 500px; margin: 20px auto; background-color: #FFF4ED; border: 2px solid #000000; border-radius: 12px; padding: 24px; font-family: Arial, sans-serif; box-shadow: 4px 4px 0px #000000;"">
                <h2 style=""color: #000000; margin-top: 0; padding-bottom: 10px; border-bottom: 2px solid #000000;"">Online News System</h2>

                <p style=""font-size: 16px; color: #111111;"">Hello <b>{safeName}</b>,</p>
                <p style=""font-size: 14px; color: #333333; line-height: 1.5;"">
                    {reason} Click the button below to choose a new password.
                </p>

                <div style=""text-align: center; margin: 24px 0;"">
                    <a href=""{safeLink}"" style=""background-color: #FFB2BD; color: #000000; text-decoration: none; padding: 12px 28px; border: 2px solid #000000; border-radius: 6px; font-weight: bold; display: inline-block;"">
                        Set New Password
                    </a>
                </div>

                <p style=""font-size: 13px; color: #555555; text-align: center;"">
                    This link works once and expires in {ResetLinkMinutes} minutes.<br>
                    If you did not expect this email, you can ignore it. Your current password will keep working.
                </p>

                <p style=""font-size: 11px; color: #777777; word-break: break-all;"">
                    If the button does not work, copy this link into your browser:<br>{safeLink}
                </p>
            </div>";

            SendEmail(mail);
        }


        // ------------------------------------------------------------------------
        // Email Helper Functions
        // ------------------------------------------------------------------------

        public void SendEmail(MailMessage mail)
        {
            string user = cf["Smtp:User"] ?? "";
            string pass = cf["Smtp:Pass"] ?? "";
            string name = cf["Smtp:Name"] ?? "";
            string host = cf["Smtp:Host"] ?? "";
            int port = cf.GetValue<int>("Smtp:Port");

            mail.From = new MailAddress(user, name);

            using var smtp = new SmtpClient
            {
                Host = host,
                Port = port,
                EnableSsl = true,
                Credentials = new NetworkCredential(user, pass),
            };

            smtp.Send(mail);
        }




        // ------------------------------------------------------------------------
        // reCAPTCHA Helper Functions
        // ------------------------------------------------------------------------

        private static readonly HttpClient captchaClient = new();

        public async Task<bool> VerifyCaptcha(string? token)
        {
            string secret = cf["Recaptcha:Secret"] ?? "";

            if (secret == "")
            {
                Console.WriteLine("reCAPTCHA: Recaptcha:Secret is missing.");
                return false;
            }

            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            try
            {
                var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = secret,
                    ["response"] = token,
                });

                var response = await captchaClient.PostAsync("https://www.google.com/recaptcha/api/siteverify", form);
                var json = await response.Content.ReadAsStringAsync();

                using var doc = System.Text.Json.JsonDocument.Parse(json);
                bool ok = doc.RootElement.TryGetProperty("success", out var success) && success.GetBoolean();

                if (!ok)
                {
                    Console.WriteLine("reCAPTCHA failed: " + json);
                }

                return ok;
            }
            catch (Exception ex)
            {
                Console.WriteLine("reCAPTCHA error: " + ex.Message);
                return false;
            }
        }


        // ------------------------------------------------------------------------
        // DateTime Helper Functions
        // ------------------------------------------------------------------------

        // Return January (1) to December (12)
        public SelectList GetMonthList()
        {
            var list = new List<object>();

            for (int n = 1; n <= 12; n++)
            {
                list.Add(new
                {
                    Id = n,
                    Name = new DateTime(1, n, 1).ToString("MMMM"),
                });
            }

            return new SelectList(list, "Id", "Name");
        }

        // Return min to max years
        public SelectList GetYearList(int min, int max, bool reverse = false)
        {
            var list = new List<int>();

            for (int n = min; n <= max; n++)
            {
                list.Add(n);
            }

            if (reverse) list.Reverse();

            return new SelectList(list);
        }

        public bool HasMeaningfulContent(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            string text = HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);

            return !string.IsNullOrWhiteSpace(text);
        }

        public string SanitizeHTML(string html) 
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            sanitizer.AllowedTags.UnionWith(new[]
            {
                "p", "br",
                "h1", "h2", "h3",
                "strong", "b",
                "em", "i",
                "u", "s",
                "ol", "ul", "li",
                "blockquote",
                "a"
            });
            sanitizer.AllowedAttributes.Clear();

            sanitizer.AllowedAttributes.Add("href");

            sanitizer.AllowedSchemes.Clear();

            sanitizer.AllowedSchemes.UnionWith(new[]
            {
                "http", "https", "mailto"
            });

            return sanitizer.Sanitize(html);
        }
    }
}
