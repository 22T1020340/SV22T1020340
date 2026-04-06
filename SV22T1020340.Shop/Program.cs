using SV22T1020340.BusinessLayers;

var builder = WebApplication.CreateBuilder(args);

// ===== CONFIGURATION =====
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB") ?? "";
Configuration.Initialize(connectionString);

// ===== SERVICES =====
builder.Services.AddControllersWithViews();

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication (Cookie)
builder.Services.AddAuthentication("ShopCookie")
    .AddCookie("ShopCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

// ===== PIPELINE =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Serve ảnh từ thư mục Admin — dùng đường dẫn tuyệt đối
var adminImagesPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, "..", "SV22T1020340.Admin", "wwwroot", "images"));

if (Directory.Exists(adminImagesPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(adminImagesPath),
        RequestPath  = "/images"
    });
}
app.UseRouting();

app.UseSession();        // ← phải trước UseAuthentication
app.UseAuthentication(); // ← phải trước UseAuthorization
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();