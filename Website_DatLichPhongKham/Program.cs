using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<QlDatLichPhongKhamContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MyDB")));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<LichHenService>();
builder.Services.AddScoped<LichLamViecService>();
builder.Services.AddScoped<QuanTriService>();
builder.Services.AddScoped<BacSiService>();
builder.Services.AddScoped<BenhNhanService>();
builder.Services.AddScoped<DoiLichService>();
builder.Services.AddHostedService<DeXuatHetHanWorker>();
builder.Services.AddScoped<DonBaoBanService>();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.Configure<ClinicInfoOptions>(builder.Configuration.GetSection(ClinicInfoOptions.SectionName));

// Add authentication services
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Authentication/SignIn";
        options.AccessDeniedPath = "/Authentication/SignIn";
        options.Cookie.Name = "AuthCookie";
        options.Cookie.HttpOnly = true;
        options.LogoutPath = "/Authentication/SignOut";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
