using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Authentication;
using OnlineSinavPortali.Hubs;
using OnlineSinavPortali.Mapping;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options => options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>());
builder.Services.AddSignalR();
builder.Services.AddAutoMapper(config => config.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"], typeof(MapProfile));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));
builder.Services.AddScoped(typeof(GenericRepository<>));
builder.Services.AddScoped<QuestionRepository>();
builder.Services.AddScoped<StudentExamRepository>();
builder.Services.AddScoped<ExamActivityRepository>();
builder.Services.AddSingleton<ExamActivityPublisher>();
builder.Services.AddHostedService<ExpiredExamsService>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AccountCookieEvents>();
builder.Services.AddIdentityCore<User>(options =>
    {
        options.User.AllowedUserNameCharacters = "";
        options.Password.RequiredLength = AdminPasswordPolicy.MinLength;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
    })
    .AddUserStore<PortalUserStore>();
builder.Services.AddSingleton<ILookupNormalizer, DatabaseLookupNormalizer>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.EventsType = typeof(AccountCookieEvents);
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        // Keep existing administrator sessions valid across the membership upgrade.
        options.Cookie.Name = "OnlineSinavPortali.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(4);
    });
builder.Services.AddAuthorization(options => options.AddPolicy(PortalPolicies.ManageQuestions,
    policy => policy.RequireRole(User.AdminRole, User.TeacherRole)));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await AdminSetup.EnsureCreatedAsync(app.Services, app.Configuration);
}
else
{
    app.UseExceptionHandler("/Account/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapHub<ExamActivityHub>("/hubs/exam-activity", options => options.CloseOnAuthenticationExpiration = true);
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
