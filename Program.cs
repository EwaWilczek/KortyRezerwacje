using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using KortyRezerwacje.Data;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);
// Język polski: daty i dni tygodnia po polsku,
// ale liczby z kropką (żeby ceny z formularzy, np. 55.50, poprawnie się wczytywały)
var culture = new CultureInfo("pl-PL");
culture.NumberFormat = CultureInfo.InvariantCulture.NumberFormat;
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// Baza danych (SQLite)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity + role
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;   // bez potwierdzania maila
        options.Password.RequireNonAlphanumeric = false;  // prostsze hasła na potrzeby demo
    })
    .AddRoles<IdentityRole>()                 // włącza role (Admin / User)
    .AddUserManager<AppUserManager>()         // nasz UserManager - nadaje rolę User
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// SEED - role, konta testowe, terminy
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Konfiguracja potoku HTTP
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Routing dla panelu admina (Area "Admin"), np. /Admin/Dashboard
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

// Domyślny routing: /Kontroler/Akcja/id
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();