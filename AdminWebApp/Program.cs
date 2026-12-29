using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AdminWebApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdStr = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out var userId))
            {
                context.RejectPrincipal();
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var isActive = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => (bool?)u.IsActive)
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            if (isActive != true)
            {
                context.RejectPrincipal();
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddValidation();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseMiddleware<LastActivityMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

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
}).RequireAuthorization();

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

app.MapPost("auth/login", async Task<IResult> (LoginRequest req, HttpContext httpContext, AppDbContext db,
    IPasswordHasher<User> hasher, CancellationToken ct) =>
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

    if (!user.IsActive)
    {
        return Results.Forbid();
    }
    
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.GivenName, user.FirstName)
    };
    
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var authProperties = new AuthenticationProperties
    {
        IsPersistent = req.RememberMe,
        ExpiresUtc = req.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
    };
    
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity), 
        authProperties);

    var response = new UserResponse(user.Id, user.FirstName, user.LastName, user.Email, user.TimeOfRegister);
    return Results.Ok(response);
});

app.MapPost("auth/register", async Task<IResult> (RegisterRequest req, HttpContext httpContext, AppDbContext db,
    IPasswordHasher<User> hasher, TimeProvider clock, CancellationToken ct) =>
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
        return Results.Conflict(new { error = "An account with this email already exists." });
    }

    var user = new User
    {
        FirstName = req.FirstName.Trim(),
        LastName = req.LastName.Trim(),
        Email = normalizedEmail,
        TimeOfRegister = clock.GetUtcNow().UtcDateTime,
        TimeOfLastActivity = clock.GetUtcNow().UtcDateTime
    };
    user.PasswordHash = hasher.HashPassword(user, req.Password);

    var rawToken = RandomNumberGenerator.GetBytes(32);
    var token = Convert.ToHexString(rawToken);
    var emailHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    user.EmailVerificationHash = emailHash;

    db.Users.Add(user);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex) when (ex.InnerException is PostgresException{ SqlState: PostgresErrorCodes.UniqueViolation })
    {
        return Results.Conflict(new { error = "An account with this email already exists." });
    }
    
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.GivenName, user.FirstName)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var authProperties = new AuthenticationProperties
    {
        IsPersistent = req.RememberMe,
        ExpiresUtc = req.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
    };
    
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        authProperties);

    var verifyUrl = $"https://mden-hsdhfwetdwdpa2aq.eastasia-01.azurewebsites.net/auth/verify-email?token={token}";
    await GmailTestSender.SendVerificationAsync(user.Email, verifyUrl, ct);
    
    var response = new UserResponse(user.Id, user.FirstName, user.LastName, user.Email, user.TimeOfRegister);
    return Results.Created($"/users/{user.Id}", response);
});

app.MapGet("/auth/verify-email", async (string? token, AppDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(token))
        return Results.BadRequest("Missing token.");
    
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.ToString())));

    var user = await db.Users.FirstOrDefaultAsync(
        u => u.EmailVerificationHash == hash, ct);

    if (user is null)
        return Results.Redirect("/");

    user.IsVerified = true;
    user.EmailVerificationHash = null;

    await db.SaveChangesAsync(ct);
    return Results.Redirect("/table?verified=true");
});

app.MapPost("auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
});

var usersGroup = app.MapGroup("/api/users").RequireAuthorization();

usersGroup.MapGet("/get",
    async (AppDbContext db, int page = 1, int pageSize = 12, string sortBy = "email", string sortOrder = "asc", string filter="",
        CancellationToken ct = default) =>
    {
        page = Math.Max(1, page);

        var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        IQueryable<User> query = db.Users.AsNoTracking();

        query = (sortBy?.ToLowerInvariant(), isDescending) switch
        {
            ("fname", false) => query.OrderBy(u => u.FirstName).ThenBy(u => u.Id),
            ("fname", true) => query.OrderByDescending(u => u.FirstName).ThenBy(u => u.Id),
            ("lname", false) => query.OrderBy(u => u.LastName).ThenBy(u => u.Id),
            ("lname", true) => query.OrderByDescending(u => u.LastName).ThenBy(u => u.Id),
            ("email", false) => query.OrderBy(u => u.Email).ThenBy(u => u.Id),
            ("email", true) => query.OrderByDescending(u => u.Email).ThenBy(u => u.Id),
            ("status", false) => query.OrderBy(u => u.IsActive).ThenBy  (u => u.Id),
            ("status", true) => query.OrderByDescending(u => u.IsActive).ThenBy(u => u.Id),
            ("createdat", false) => query.OrderBy(u => u.TimeOfRegister).ThenBy(u => u.Id),
            ("createdat", true) => query.OrderByDescending(u => u.TimeOfRegister).ThenBy(u => u.Id),
            ("activity", true) => query.OrderBy(u => u.TimeOfLastActivity).ThenBy(u => u.Id),
            ("activity", false) => query.OrderByDescending(u => u.TimeOfLastActivity).ThenBy(u => u.Id),
            (_, false) => query.OrderBy(u => u.Email).ThenBy(u => u.Id),
            (_, true) => query.OrderByDescending(u => u.Email).ThenBy(u => u.Id)
        };

        if (!string.IsNullOrWhiteSpace(filter))
        {
            query = query.Where(u => u.SearchVector.Matches(EF.Functions.PlainToTsQuery("simple", filter)));
        }

        var totalCount = await query.CountAsync(ct);

        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Results.Ok(new { users, page, pageSize, totalCount, totalPages });
    });

usersGroup.MapPut("/block", async (List<string> emails, AppDbContext db) =>
{
    try
    {
        await db.Users.Where(u => emails.Contains(u.Email))
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.IsActive, false));
        return Results.Ok();
    }
    catch (Exception e)
    {
        return Results.InternalServerError(e.Message);
    }
});

usersGroup.MapPut("/unBlock", async (List<string> emails, AppDbContext db) =>
{
    try
    {
        await db.Users.Where(u => emails.Contains(u.Email))
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.IsActive, true));
        return Results.Ok();
    }
    catch (Exception e)
    {
        return Results.InternalServerError(e.Message);
    }
});

usersGroup.MapDelete("/remove", async ([FromBody] List<string> emails, AppDbContext db) =>
{
    try
    {
        await db.Users.Where(u => emails.Contains(u.Email)).ExecuteDeleteAsync();
        return Results.Ok();
    }
    catch (Exception e)
    {
        return Results.InternalServerError(e.Message);
    }
});

usersGroup.MapDelete("/removeUnverified", async (AppDbContext db) =>
{
    try
    {
        int count = await db.Users.Where(u => !u.IsVerified).ExecuteDeleteAsync();
        return Results.Ok(new {count});
    }
    catch (Exception e)
    {
        return Results.InternalServerError(e.Message);
    }
});

app.Run();

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(1)] string Password,
    bool RememberMe
);

public record RegisterRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(1)] string Password,
    bool RememberMe
);

public record UserResponse(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    DateTime TimeOfRegister
);