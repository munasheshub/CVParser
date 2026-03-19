using CVParser.Presentation.Components;
using CVParser.Presentation.Services;
using Microsoft.EntityFrameworkCore;

namespace CVParser.Presentation;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();
        
        builder.Services.AddRazorPages();
        
        // Database
        builder.Services.AddDbContext<CVParsingContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        // CV Parser Services
        builder.Services.AddScoped<IPdfReaderService, PdfReaderService>();
        builder.Services.AddScoped<ICVParserService, CVParserService>();
        builder.Services.AddHttpClient();

        var app = builder.Build();

        // Configure the HTTP request pipeline
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseAntiforgery();

        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.Run();
    }
}