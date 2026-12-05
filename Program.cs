using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Services;
using Microsoft.AspNetCore.Authentication;
using VeterinerKlinigi.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantısı (appsettings.json'daki DefaultConnection)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection bulunamadı.");

builder.Services.AddDbContext<VeterinerContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity (kullanıcı ve rol sistemi)
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // Hocanın istediği "sau" şifresi kabul edilsin diye şifre kuralları gevşetildi
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<VeterinerContext>()
    .AddDefaultTokenProviders();

// Giriş yapılmadan korumalı bir sayfa açılırsa nereye yönlendirilecek?
builder.Services.ConfigureApplicationCookie(options =>
{
    // Sitenin kullanıcı tarafı (üye ve veteriner girişi) - bu sayfayı ileride yapacağız
    options.LoginPath = "/Hesap/Login";
    options.AccessDeniedPath = "/Hesap/Login";

    // İstenen sayfa [Authorize(Roles = "Admin")] ile mi korunuyor?
    bool AdminSayfasiMi(HttpContext http) =>
        http.GetEndpoint()?.Metadata
            .GetOrderedMetadata<AuthorizeAttribute>()
            .Any(a => a.Roles != null && a.Roles.Split(',').Contains(Roller.Admin)) == true;

    // Admin sayfasıysa yönetici giriş sayfasına, değilse sitenin giriş sayfasına gönder
    void Yonlendir(HttpContext http, string varsayilanAdres)
    {
        if (AdminSayfasiMi(http))
        {
            var donusAdresi = http.Request.Path + http.Request.QueryString;
            http.Response.Redirect("/AdminGiris?returnUrl=" + Uri.EscapeDataString(donusAdresi));
        }
        else
        {
            http.Response.Redirect(varsayilanAdres);
        }
    }

    options.Events.OnRedirectToLogin = context =>
    {
        Yonlendir(context.HttpContext, context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        Yonlendir(context.HttpContext, context.RedirectUri);
        return Task.CompletedTask;
    };

    // /api isteklerinde Login sayfasına yönlendirmek yerine 401 / 403 dön
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

});

builder.Services.AddAutoMapper(typeof(Program));

builder.Services.AddScoped<IRandevuService, RandevuService>();

// Swagger: yalnızca /api uçlarını belgeler
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Veteriner Kliniği API", Version = "v1" });
    c.DocInclusionPredicate((doc, api) => api.RelativePath != null && api.RelativePath.StartsWith("api/"));
});

// ================= MCP =================
builder.Services.AddHttpContextAccessor();

// /mcp için token doğrulama şeması (site çerezle çalışmaya devam eder)
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenHandler>(McpTokenHandler.SemaAdi, null);

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("McpErisimi", p => p
        .AddAuthenticationSchemes(McpTokenHandler.SemaAdi)
        .RequireAuthenticatedUser()
        .RequireRole(Roller.Uye));
});

builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<VeterinerMcpAraclari>();

builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

// Geliştirme ortamında test hesaplarını giriş yapılabilir hale getir
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await VeterinerKlinigi.Context.DemoHesapSeeder.CalistirAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Veteriner Kliniği API v1");
        c.DocumentTitle = "Veteriner Kliniği API";
    });
}


// Rolleri ve admin hesabını oluştur
using (var scope = app.Services.CreateScope())
{
    await SeedData.BaslatAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Default/Error");
    app.UseHsts();
}

app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseHttpsRedirection());
app.UseStaticFiles();

// Türkçe kültür (ondalık virgül, Türkçe tarih ve ay adları)
var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = new List<CultureInfo> { trKultur },
    SupportedUICultures = new List<CultureInfo> { trKultur }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// MCP ucu: yalnızca geçerli token'a sahip üyeler
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

// /admin yazınca panel açılsın
app.MapControllerRoute(
    name: "admin",
    pattern: "admin",
    defaults: new { controller = "Dashboard", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Default}/{action=Index}/{id?}");

app.Run();