using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Filters;
using AirlineTicketManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml; // 🔥 BẮT BUỘC

var builder = WebApplication.CreateBuilder(args);

// 🔥 SET LICENSE NGAY TỪ ĐẦU
ExcelPackage.License.SetNonCommercialPersonal("Airline System");

// Đăng ký HttpContextAccessor để lấy thông tin đăng nhập trong DbContext
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AirlineTicketManagementSystem.Services.EmailService>();

// MVC + Filter
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AuthFilter>();
});

// Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ChamCongService>();



var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();


app.UseAuthorization();

// Route
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=DangNhap}/{id?}");

app.Run();