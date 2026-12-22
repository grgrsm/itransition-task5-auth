using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Resend;
using UserManagement.Data;
using UserManagement.Models;
using UserManagement.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
string Required(string key) => config[key] ?? throw new InvalidOperationException($"Missing setting {key}");

var port = config["PORT"];
if (port is not null) builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(Required("ConnectionStrings:DefaultConnection"))
    // NOTE: the hand-written migration has no model snapshot, and EF Core 9+ would otherwise refuse to migrate.
    .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(config.GetValue("Auth:CookieHours", 8));
    // IMPORTANT: runs on every authenticated request, so blocked or deleted users lose access at once.
    o.Events.OnValidatePrincipal = AccountStatusValidator.ValidateAsync;
});
builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddOptions();
builder.Services.AddHttpClient<ResendClient>();
builder.Services.Configure<ResendClientOptions>(o => o.ApiToken = Required("RESEND_API_KEY"));
builder.Services.AddTransient<IResend, ResendClient>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<UserManagementService>();
builder.Services.AddHostedService<EmailWorker>();

var app = builder.Build();
// NOTE: applies only pending migrations; it never recreates the database.
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Account/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Users}/{action=Index}/{id?}");
app.Run();
