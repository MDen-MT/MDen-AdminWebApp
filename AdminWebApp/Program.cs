using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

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
    
    if (isAuthenticated && (path == "/login" || path == "/login.html" || path == "/register" || path == "/register.html"))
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

app.Run();