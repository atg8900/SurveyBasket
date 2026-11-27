
using Hangfire;
using HangfireBasicAuthenticationFilter;
using Scalar.AspNetCore;
using Serilog;

namespace SurveyBasket.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                var builder = WebApplication.CreateBuilder(args);

                builder.Services.AddDependencies(builder.Configuration);

                builder.Host.UseSerilog((context, configuration) =>
                     configuration.ReadFrom.Configuration(context.Configuration)
                     );

                var app = builder.Build();

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableDocs"))
                {
                    app.MapOpenApi();
                    app.MapScalarApiReference();
                }
                app.UseSerilogRequestLogging();

                app.UseHttpsRedirection();

                app.UseHangfireDashboard(pathMatch: "/jobs", options: new DashboardOptions
                {
                    Authorization =
                     [
                         new HangfireCustomBasicAuthenticationFilter
                    {
                        User = app.Configuration.GetValue<string>(key: "HangfireSettings:Username"),
                        Pass = app.Configuration.GetValue<string>(key: "HangfireSettings:Password")
                    }
                     ],
                    DashboardTitle = "Survey Basket Dashboared"
                });
                var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();

                using var scope = scopeFactory.CreateScope();

                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                RecurringJob.AddOrUpdate(
                    "SendNewPollsNotification",
                    () => notificationService.SendNewPollsNotification(null),
                    Cron.Daily
                );

                app.UseCors();

                app.UseAuthorization();

                app.UseStaticFiles();
                app.MapControllers();
                app.UseExceptionHandler();
                app.UseRateLimiter();
                app.MapHealthChecks("health");
                app.Run();
            }
            catch (Exception ex)
            {
                File.WriteAllText(
                    Path.Combine(AppContext.BaseDirectory, "startup-error.txt"),
                    ex.ToString());
                throw;
            }
            
        }
    }
}
