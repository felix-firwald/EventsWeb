
using EventsWeb.Api.Background;
using EventsWeb.Api.Middleware;
using EventsWeb.Core.Interface;
using EventsWeb.Services.DataAccess;
using EventsWeb.Services.Services;
using Microsoft.EntityFrameworkCore;

namespace EventsWeb.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();
            string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
            builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            Program.RegisterServicesLayer(builder.Services);
            builder.Host.UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            });
            WebApplication app = builder.Build();
            await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
            {
                AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await context.Database.EnsureCreatedAsync();
            }

            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
            app.MapControllers();
            await app.RunAsync();
        }
        private static void RegisterServicesLayer(IServiceCollection col)
        {
            col.AddScoped<IEventService, EventService>();
            col.AddScoped<IBookingService, BookingService>();
            col.AddHostedService<BookingBackgroundService>();
        }
    }
}
