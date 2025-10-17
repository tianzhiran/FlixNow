using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using FlixNow.Models; // 你自己项目的命名空间
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;



namespace FlixNow

{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            // 1. 注册 ASP.NET Core Identity
            

            builder.Services.AddAuthentication("Cookies")
            .AddCookie("Cookies", options =>
            {
                options.LoginPath = "/Account/Login";  // ????????
                options.AccessDeniedPath = "/Account/AccessDenied"; // ??
            });
            builder.Services.AddSession();

            // ?? TMDB ? HttpClient
            builder.Services.AddHttpClient("TMDB", client =>
            {
                var config = builder.Configuration;
                client.BaseAddress = new Uri(config["TMDB:BaseUrl"]);
            });

            builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
 

          

            var app = builder.Build();


            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseSession();

            app.UseAuthentication();

            app.UseAuthorization();
          

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
