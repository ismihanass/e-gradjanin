using eGradjaninFBiH.Data;
using eGradjaninFBiH.Models;
using eGradjaninFBiH.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=egradjanin.db";
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (connection.Contains("Host=", StringComparison.OrdinalIgnoreCase) || connection.Contains("Server=", StringComparison.OrdinalIgnoreCase))
        options.UseNpgsql(connection);
    else options.UseSqlite(connection);
});
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.User.RequireUniqueEmail = true;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(o => { o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Home/AccessDenied"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax; o.SlidingExpiration = true; });
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<RequestWorkflowService>();
builder.Services.AddScoped<PdfDocumentService>();
builder.Services.AddSingleton<AiAssistantService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditService>();
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
app.UseHttpsRedirection(); app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync(); // Demo bootstrap. Use EF migrations for production deployments.
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Citizen", "Registrar", "Administrator" })
        if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    await SeedUser(users, "admin@egradjanin.demo", "Admin123!", "Demo administrator", "Administrator");
    await SeedUser(users, "sluzbenik@egradjanin.demo", "Sluzbenik123!", "Demo službenik", "Registrar");
    await SeedUser(users, "gradjanin@egradjanin.demo", "Gradjanin123!", "Demo građanin", "Citizen");
    var serviceCatalog = new[]
    {
        new AdministrativeService { Name="Izvod iz matične knjige rođenih", Category="Općina / Grad — matični ured", Description="Zahtjev za izdavanje izvoda iz matične knjige rođenih.", RequiredDocuments="Identifikacioni dokument; dodatna dokumentacija prema osnovu zahtjeva", Fee=8, EstimatedDays=3 },
        new AdministrativeService { Name="Uvjerenje o državljanstvu", Category="Općina / Grad — matični ured", Description="Zahtjev za izdavanje uvjerenja o državljanstvu.", RequiredDocuments="Identifikacioni dokument; dodatna dokumentacija prema osnovu zahtjeva", Fee=10, EstimatedDays=3 },
        new AdministrativeService { Name="Izvod iz matične knjige vjenčanih", Category="Općina / Grad — matični ured", Description="Zahtjev za izvod iz evidencije zaključenih brakova.", RequiredDocuments="Identifikacioni dokument; podaci o zaključenju braka", Fee=8, EstimatedDays=3 },
        new AdministrativeService { Name="Izvod iz matične knjige umrlih", Category="Općina / Grad — matični ured", Description="Zahtjev za izdavanje izvoda iz matične knjige umrlih.", RequiredDocuments="Identifikacioni dokument; podaci o upisanoj osobi", Fee=8, EstimatedDays=3 },
        new AdministrativeService { Name="Uvjerenje o prebivalištu", Category="MUP — lične evidencije", Description="Zahtjev za uvjerenje o prebivalištu ili boravištu.", RequiredDocuments="Identifikacioni dokument", Fee=5, EstimatedDays=2 },
        new AdministrativeService { Name="Potvrda o kućnoj listi", Category="MUP — lične evidencije", Description="Informativni zahtjev za potvrdu o članovima zajedničkog domaćinstva.", RequiredDocuments="Identifikacioni dokument; podaci o članovima domaćinstva", Fee=5, EstimatedDays=3 },
        new AdministrativeService { Name="Uvjerenje o nekažnjavanju", Category="Sud — sudska uvjerenja", Description="Informativni zahtjev za uvjerenje iz kaznene evidencije; nadležnost i postupak zavise od organa.", RequiredDocuments="Identifikacioni dokument; podaci potrebni za identifikaciju", Fee=10, EstimatedDays=5 },
        new AdministrativeService { Name="Uvjerenje da se ne vodi krivični postupak", Category="Sud — sudska uvjerenja", Description="Informativni zahtjev za uvjerenje nadležnog suda.", RequiredDocuments="Identifikacioni dokument; podaci potrebni za identifikaciju", Fee=10, EstimatedDays=5 },
        new AdministrativeService { Name="Potvrda o redovnom školovanju", Category="Obrazovne ustanove", Description="Zahtjev za potvrdu statusa učenika ili studenta.", RequiredDocuments="Identifikacioni dokument; naziv obrazovne ustanove", Fee=0, EstimatedDays=3 },
        new AdministrativeService { Name="Zahtjev za stipendiju", Category="Obrazovne ustanove", Description="Podnošenje informativnog zahtjeva za stipendiju ili učeničku podršku.", RequiredDocuments="Potvrda o školovanju; dokumentacija prema javnom pozivu", Fee=0, EstimatedDays=10 },
        new AdministrativeService { Name="Prijava promjene podataka", Category="MUP — lične evidencije", Description="Prijava izmjene ličnih ili kontakt podataka u okviru demo evidencije.", RequiredDocuments="Identifikacioni dokument; dokaz o promjeni, ako je potreban", Fee=0, EstimatedDays=5 },
        new AdministrativeService { Name="Zahtjev za ovjeru dokumenta", Category="Općina / Grad — opće upravne usluge", Description="Informativni zahtjev za ovjeru kopije ili potpisa kod nadležnog organa.", RequiredDocuments="Original dokumenta i kopija; identifikacioni dokument", Fee=3, EstimatedDays=2 },
        new AdministrativeService { Name="Zahtjev za izdavanje potvrde o činjenicama iz službene evidencije", Category="Općina / Grad — opće upravne usluge", Description="Zahtjev za potvrdu podataka koji se vode u nadležnoj službenoj evidenciji.", RequiredDocuments="Identifikacioni dokument; opis tražene činjenice", Fee=5, EstimatedDays=5 },
        new AdministrativeService { Name="Ostala službena potvrda", Category="Ostalo / zavisno od nadležnosti", Description="Demo obrazac za druge administrativne potvrde.", RequiredDocuments="Identifikacioni dokument; dokumentacija prema vrsti potvrde", Fee=0, EstimatedDays=5 }
    };
    // Kategorije predstavljaju uobičajeni prvi kontakt; stvarna nadležnost zavisi od mjesta, vrste evidencije i propisa.
    serviceCatalog.First(x => x.Name == "Uvjerenje o prebivalištu").Category = "MUP — prebivalište i lične evidencije";
    serviceCatalog.First(x => x.Name == "Uvjerenje o nekažnjavanju").Category = "MUP — kaznena evidencija";
    serviceCatalog.First(x => x.Name == "Uvjerenje da se ne vodi krivični postupak").Category = "Sud — sudska uvjerenja";
    serviceCatalog.First(x => x.Name == "Potvrda o redovnom školovanju").Category = "Obrazovne ustanove — škola / fakultet";
    serviceCatalog.First(x => x.Name == "Zahtjev za stipendiju").Category = "Općina / Grad ili kanton — stipendije";
    serviceCatalog.First(x => x.Name == "Prijava promjene podataka").Category = "MUP / matični ured — zavisno od podatka";
    serviceCatalog.First(x => x.Name == "Zahtjev za ovjeru dokumenta").Category = "Općina / Grad ili notar — ovjere";

    foreach (var service in serviceCatalog)
    {
        var existingService = await db.AdministrativeServices.FirstOrDefaultAsync(x => x.Name == service.Name);
        if (existingService is null) db.AdministrativeServices.Add(service);
        else existingService.Category = service.Category;
    }
    await db.SaveChangesAsync();
}
app.Run();

static async Task SeedUser(UserManager<ApplicationUser> manager, string email, string password, string name, string role)
{
    var user = await manager.FindByEmailAsync(email);
    if (user is null) { user = new ApplicationUser { UserName=email, Email=email, EmailConfirmed=true, FullName=name }; var result = await manager.CreateAsync(user, password); if (!result.Succeeded) throw new Exception(string.Join("; ", result.Errors.Select(e=>e.Description))); }
    if (!await manager.IsInRoleAsync(user, role)) await manager.AddToRoleAsync(user, role);
}
