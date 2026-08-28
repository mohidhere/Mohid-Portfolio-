using Microsoft.EntityFrameworkCore;
using MohidPortfolio.Data;
using MohidPortfolio.Models;
using MohidPortfolio.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
	options.UseSqlServer(
		builder.Configuration.GetConnectionString("DefaultConnection")
	));

// Add services to the container.
builder.Services.AddControllersWithViews();

// Email notifications (contact form)
builder.Services.Configure<EmailSettings>(
	builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IEmailService, EmailService>();

// Secure session configuration
builder.Services.AddSession(options =>
{
	options.Cookie.Name = ".MohidPortfolio.Session";

	// Session cookie should not be accessible through JavaScript
	options.Cookie.HttpOnly = true;

	// Session cookie is sent only over HTTPS in production.
	// In Development the "http" launch profile serves the site over
	// plain HTTP only (see launchSettings.json) — CookieSecurePolicy.Always
	// would silently stop the browser from ever storing/sending the
	// session cookie there, which broke admin login whenever the app
	// was run under the "http" profile. SameAsRequest still upgrades to
	// "secure-only" automatically for any request that does arrive over
	// HTTPS (e.g. the "https" profile, or IIS Express), so this does not
	// weaken security in development, and production still gets Always.
	options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
		? CookieSecurePolicy.SameAsRequest
		: CookieSecurePolicy.Always;

	// Helps protect against cross-site requests
	options.Cookie.SameSite = SameSiteMode.Lax;

	// Session timeout
	options.IdleTimeout = TimeSpan.FromMinutes(30);

	// Prevent session cookie from being persisted as a permanent cookie
	options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");

	// Enforce HTTPS for production
	app.UseHsts();
}

app.UseHttpsRedirection();

// Basic security headers for every response. These are cheap, have no
// impact on existing functionality/markup, and close some easy
// information-leakage / clickjacking gaps that had nothing addressing
// them before.
app.Use(async (context, next) =>
{
	context.Response.Headers["X-Content-Type-Options"] = "nosniff";
	context.Response.Headers["X-Frame-Options"] = "DENY";
	context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
	await next();
});

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();