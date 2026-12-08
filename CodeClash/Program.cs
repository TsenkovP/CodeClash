using Microsoft.AspNetCore.HttpOverrides;
using CodeClash.Hubs;
using CodeClash.Data;
using CodeClash.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CodeClash.Services.Data;
using CodeClash.Services.Data.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddHttpClient<IGitHubService, GitHubService>();
builder.Services.AddScoped<ILeaderboardExportService, LeaderboardExportService>();
builder.Services.AddScoped<ICertificateService, CertificateService>();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddSignalR();

var sqlServerConn = builder.Configuration.GetConnectionString("DefaultConnection");
var hasRealSqlServer = !string.IsNullOrWhiteSpace(sqlServerConn) &&
                       !sqlServerConn.Contains("Server=(localdb)", StringComparison.OrdinalIgnoreCase) &&
                       !sqlServerConn.Contains("Server=localhost", StringComparison.OrdinalIgnoreCase);

var useSqlite = (builder.Environment.IsDevelopment() &&
                 !string.Equals(builder.Configuration["DatabaseProvider"], "SqlServer", StringComparison.OrdinalIgnoreCase))
                || (!builder.Environment.IsDevelopment() && !hasRealSqlServer);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useSqlite)
    {
        var sqlitePath = Directory.Exists("/tmp") && !OperatingSystem.IsMacOS() ? "/tmp/CodeClash.db" : "CodeClash.db";
        options.UseSqlite($"Data Source={sqlitePath}");
    }
    else
    {
        options.UseSqlServer(sqlServerConn);
    }
});

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGoogle(options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.CallbackPath = "/signin-google";
        });
}

builder.Services.AddScoped<ICompetitionService, CompetitionService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<ISubmissionService, SubmissionService>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IArenaService, ArenaService>();
builder.Services.AddScoped<IProblemDocumentImportService, ProblemDocumentImportService>();

// Регистрация на шрифт с поддръжка на кирилица за QuestPDF (Linux / Azure)
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
var arialFontPath = Path.Combine(AppContext.BaseDirectory, "Fonts", "Arial.ttf");
if (File.Exists(arialFontPath))
{
    using var fontStream = File.OpenRead(arialFontPath);
    QuestPDF.Drawing.FontManager.RegisterFontFromStream(fontStream);
}

var app = builder.Build();

// Инициализиране и попълване на базата данни с роли, потребители и примерни данни
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        if (context.Database.IsSqlite())
        {
            await context.Database.EnsureCreatedAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
        }
        await DbInitializer.SeedAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Грешка при инициализиране на базата данни.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error/500");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");

var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownNetworks.Clear();
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.MapHub<LeaderboardHub>("/hubs/leaderboard");

app.Run();