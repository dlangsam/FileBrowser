using TestProject_MapLarge.Configuration;

namespace TestProject {
    public class Program {
        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();

            // Configure FileSystem options from appsettings.json
            builder.Services.Configure<FileSystemOptions>(
                builder.Configuration.GetSection("FileSystem"));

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