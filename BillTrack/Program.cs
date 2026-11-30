using System.Globalization;
using BillTrack.Data;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Photino.NET;

namespace BillTrack;

class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var webOnly = args.Contains("--web", StringComparer.OrdinalIgnoreCase);
        var url = webOnly ? "http://127.0.0.1:5055" : "http://127.0.0.1:5189";

        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls(url);

        // MVC + Dependency Injection за DbContext
        builder.Services.AddControllersWithViews();
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

        var app = builder.Build();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
        }

        app.UseStaticFiles();

        var enUs = new CultureInfo("en-US");
        app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(enUs),
            SupportedCultures = new List<CultureInfo> { enUs },
            SupportedUICultures = new List<CultureInfo> { enUs }
        });

        app.UseRouting();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Dashboard}/{action=Index}/{id?}");

        // При стартиране: прилага миграциите и добавя примерни данни
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.Migrate();
            DbSeeder.SeedAsync(db).GetAwaiter().GetResult();
        }

        if (webOnly)
        {
            Console.WriteLine($"BillTrack Web running at {url} (Ctrl+C to stop)");
            app.Run();
            return;
        }

        // Стартира уеб сървъра във фонов режим за десктоп прозореца
        app.StartAsync().GetAwaiter().GetResult();

        var window = new PhotinoWindow()
            .SetTitle("BillTrack — Invoice & Client Manager")
            .SetUseOsDefaultSize(false)
            .SetSize(1280, 820)
            .Center()
            .SetIconFile(Path.Combine(AppContext.BaseDirectory, "billtrack.ico"))
            .Load(url);

        window.WaitForClose();

        app.StopAsync().GetAwaiter().GetResult();
    }
}
