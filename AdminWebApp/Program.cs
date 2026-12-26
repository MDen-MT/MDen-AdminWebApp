using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AdminWebApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });

builder.Services.AddAuthorization();
builder.Services.AddValidation();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapGet("/login", async (IWebHostEnvironment env) =>
{
    var path = Path.Combine(env.WebRootPath, "login.html");
    if (!File.Exists(path)) return Results.NotFound();

    var html = await File.ReadAllTextAsync(path);
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/register", async (IWebHostEnvironment env) =>
{
    var path = Path.Combine(env.WebRootPath, "register.html");
    if (!File.Exists(path)) return Results.NotFound();

    var html = await File.ReadAllTextAsync(path);
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/table", async (IWebHostEnvironment env) =>
{
    var path = Path.Combine(env.WebRootPath, "table.html");
    if (!File.Exists(path)) return Results.NotFound();

    var html = await File.ReadAllTextAsync(path);
    return Results.Content(html, "text/html; charset=utf-8");
});

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
    var path = context.Request.Path;

    if (path == "/")
    {
        context.Response.Redirect(isAuthenticated ? "/table" : "/login");
        return;
    }

    if (isAuthenticated &&
        (path == "/login" || path == "/login.html" || path == "/register" || path == "/register.html"))
    {
        context.Response.Redirect("/table");
        return;
    }

    if (!isAuthenticated && (path == "/table" || path == "/table.html"))
    {
        context.Response.Redirect("/login");
        return;
    }

    await next();
});

app.UseStaticFiles();

app.MapPost("auth/login", async Task<IResult> (LoginRequest req, HttpContext httpContext, AppDbContext db, IPasswordHasher<User> hasher, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Email) ||
        string.IsNullOrEmpty(req.Password))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = ["Email, and password are required."]
        });
    }
    
    var normalizedEmail = req.Email.Trim().ToLowerInvariant();
    var user = await db.Users.FirstOrDefaultAsync(x => x.Email == normalizedEmail, ct);
    
    if (user is null)
        return Results.Unauthorized();
    
    var result = hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
    if (result == PasswordVerificationResult.Failed)
        return Results.Unauthorized();
    
    if (result == PasswordVerificationResult.SuccessRehashNeeded)
    {
        user.PasswordHash = hasher.HashPassword(user, req.Password);
        await db.SaveChangesAsync(ct);
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.GivenName, user.FirstName)
    };
    
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity));
    
    var response = new UserResponse(user.Id, user.FirstName, user.LastName, user.Email, user.TimeOfRegister);
    return Results.Ok(response);
});

app.MapPost("auth/register", async Task<IResult> (RegisterRequest req, HttpContext httpContext, AppDbContext db, IPasswordHasher<User> hasher, TimeProvider clock, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Email) ||
        string.IsNullOrWhiteSpace(req.FirstName) ||
        string.IsNullOrWhiteSpace(req.LastName) ||
        string.IsNullOrEmpty(req.Password))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = ["First name, last name, email, and password are required."]
        });
    }
    
    var normalizedEmail = req.Email.Trim().ToLowerInvariant();
    if (await db.Users.AnyAsync(x => x.Email == normalizedEmail))
    {
        return Results.Conflict(new { error = "An account with this email already exists."  });
    }
    
    var user = new User
    {
        FirstName = req.FirstName.Trim(),
        LastName = req.LastName.Trim(),
        Email = normalizedEmail,
        TimeOfRegister = clock.GetUtcNow().UtcDateTime
    };
    user.PasswordHash = hasher.HashPassword(user, req.Password);
    
    db.Users.Add(user);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) {
        return Results.Conflict(new { error = "An account with this email already exists." });
    }
    
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.GivenName, user.FirstName)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity));
    
    var response = new UserResponse(user.Id, user.FirstName, user.LastName, user.Email, user.TimeOfRegister);
    return Results.Created($"/users/{user.Id}", response);
});

app.Run();

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(1)] string Password
);

public record RegisterRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(1)] string Password
);

public record UserResponse(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    DateTime TimeOfRegister
);