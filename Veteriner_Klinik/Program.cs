using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddHttpContextAccessor();//mcp için bunu ekledim.

builder.Services.AddHttpClient();//chatbot için ekledim.

//veri tabanı bağlantısı için gerekli kısım User Secret'e yazılmıştır. user secret'teki kodu okuyup bağlantıyı yapar.
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    //parolo kuralları
    o.Password.RequiredLength = 3;
    o.Password.RequireDigit = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.Password.RequiredUniqueChars = 1;
})

.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// MCP ve API istemcileri için Bearer Token kimlik doğrulama şeması
builder.Services.AddAuthentication()//mcp için bunu ekledim.
    .AddBearerToken(IdentityConstants.BearerScheme);

// Randevu iş kuralları tek serviste: MVC, API ve MCP aynı servisi kullanacak
builder.Services.AddScoped<IRandevuService, RandevuService>();//buraya ekledim.

builder.Services.AddScoped<IAsiService, AsiService>();//geminin dediğini buraya ekledim.

builder.Services.AddScoped<IHizmetService, HizmetService>();//bunlar 6a için eklediklerim.
builder.Services.AddScoped<IRaporService, RaporService>();

// MCP Sunucusu ve araçları
builder.Services//mcp için ekledim
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Giriş ve yetkisiz erişim sayfaları (2. günde AccountController'da yazacağız)
builder.Services.ConfigureApplicationCookie(o =>
{
    /*o.LoginPath = "/Hesap/Login";
    o.AccessDeniedPath = "/Hesap/AccessDenied";

    // /api ile başlayan isteklerde login/hata sayfasına yönlendirme yerine 401 ve 403 döndür
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };*/

    o.LoginPath = "/Hesap/Login";//mcp için ekledim
    o.AccessDeniedPath = "/Hesap/AccessDenied";

    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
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
app.UseStaticFiles();//uye foto ekleyince sayfada foto düzgün çıkmaz. 
app.UseRouting();

app.UseAuthentication();//önce Authentication (kimlik doğrulama) olmalı.
app.UseAuthorization();//kimlik doğrulandıktan sonra yetki verilmli.

app.MapStaticAssets();//derleme sırasında varolan dosyaları sunar. uye uygulama çalışırken foto eklediğinde gözükmez. bunu engellemek için
                      //UseStaticFiles ekeldim.
app.MapControllers();
//mcp içn ekledim.
// /mcp ucu Bearer token ile korunur
app.MapMcp("/mcp").RequireAuthorization(policy =>
{
    policy.AddAuthenticationSchemes(IdentityConstants.BearerScheme);
    policy.RequireAuthenticatedUser();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

//roller, admin ve klinik kaydı
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

app.Run();
