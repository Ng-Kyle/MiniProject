global using MiniProject;
global using MiniProject.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSqlServer<DB>($@"
    Data Source=(LocalDB)\MSSQLLocalDB;
    Database=MiniProjectDB;
    AttachDbFilename={builder.Environment.ContentRootPath}\DB.mdf;
");

builder.Services.AddScoped<Helper>();
builder.Services.AddAuthentication().AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.SlidingExpiration = true;

    options.Events.OnValidatePrincipal = async context =>
    {
        var email = context.Principal?.Identity?.Name;
        var role = context.Principal?.FindFirstValue(ClaimTypes.Role);

        var db = context.HttpContext.RequestServices.GetRequiredService<DB>();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || user.Role != role || user is Member { IsBlocked: true })
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    };
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRequestLocalization();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultControllerRoute();

using (var scope = app.Services.CreateScope())
{
    var seedDb = scope.ServiceProvider.GetRequiredService<DB>();

    foreach (var name in DefaultCategories.Names)
    {
        if (!seedDb.Genres.Any(g => g.Name == name))
            seedDb.Genres.Add(new Genre { Name = name });
    }
    seedDb.SaveChanges();
}

app.Run();