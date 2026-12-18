using Microsoft.AspNetCore.Http.Features;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Services;
using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject {
    public class Program {
        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddScoped<IFileUploadService<FileUploadResult>, FileUploadService>();

            // The two storage strategies; the selector picks one by name
            builder.Services.AddScoped<Storages.InternalStorage>();
            builder.Services.AddScoped<Storages.ExternalStorage>();
            builder.Services.AddScoped<StorageSelector>();
            builder.Services.AddScoped<StorageContext>();

            builder.Services.AddControllers();

            // Configure FileSystem options from appsettings.json
            builder.Services.Configure<FileSystemOptions>(
                builder.Configuration.GetSection("FileSystem"));


            // Configure form options for file upload
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 100 * 1024 * 1024; // 100MB
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.

            app.UseHttpsRedirection();

            app.UseDefaultFiles();  // Serve index.html at root
            app.UseStaticFiles();

            app.MapControllers();

            app.Run();
        }
    }
}