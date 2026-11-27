using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using FluentValidation;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using SharpGrip.FluentValidation.AutoValidation.Mvc.Extensions;
using SurveyBasket.Api.Authentication;
using SurveyBasket.Api.Health;
using SurveyBasket.Api.Settings;
using SurveyBasket.Errors;
using SurveyBasket.OpenApiTransformers;
using System.Text;
using System.Threading.RateLimiting;

namespace SurveyBasket.Api
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration Configuration)
        {
            services.AddCors(options =>
                options.AddDefaultPolicy(builder =>
                    builder
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .WithOrigins(Configuration.GetSection("AllowedOrigins").Get<string[]>()!)
                )
            );

            services.AddControllers();
            services.AddHybridCache();                // cache
            services.AddOpenApi()                     //add swagger 
                    .AddServicesConfig(Configuration)             //for registering services
                    .AddMapsterConfig()             // for mapster 
                    .AddFluentValidationConfig()  //for valiadtion code 
                    .AddDbContextConfig(Configuration)// add datbase
                    .AddAuthenticationConfig(Configuration)       // For Authentication
                   .AddBackgroundJobsConfig(Configuration)       // Hangifire background job
                   .AddRateLimitingConfig()
                   .AddAPIVersionConfig()
                   .AddOpenApiServices();
            return services;
        }
        public static IServiceCollection AddMapsterConfig(this IServiceCollection services)
        {

            var MappingConfig = TypeAdapterConfig.GlobalSettings;
            MappingConfig.Scan(Assembly.GetExecutingAssembly());

            services.AddSingleton<IMapper>(new Mapper(MappingConfig));
            return services;
        }

        public static IServiceCollection AddFluentValidationConfig(this IServiceCollection services)
        {

            services.AddFluentValidationAutoValidation()
                            .AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
            return services;
        }

        public static IServiceCollection AddServicesConfig(this IServiceCollection services, IConfiguration configuration)
        {

            services.AddScoped(typeof(IPollService), typeof(PollService));
            services.AddScoped(typeof(IQuestionService), typeof(QuestionService));
            services.AddScoped(typeof(IVoteService), typeof(VoteService));
            services.AddScoped(typeof(IResultService), typeof(ResultService));
            services.AddScoped(typeof(IEmailSender), typeof(EmailService));
            services.AddScoped(typeof(INotificationService), typeof(NotificationService));
            services.AddScoped(typeof(IUserService), typeof(UserService));
            services.AddScoped(typeof(IRoleService), typeof(RoleService));

            services.AddHealthChecks()
             .AddSqlServer(name: "database", connectionString: configuration.GetConnectionString("DefaultConnection")!)
             .AddHangfire(options => { options.MinimumAvailableServers = 1; })
             .AddCheck<MailProviderHealthCheck>(name: "mail service");

            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddProblemDetails();
            services.AddHttpContextAccessor();
            return services;
        }



        public static IServiceCollection AddDbContextConfig(this IServiceCollection services, IConfiguration Configuration)
        {
            var ConnectionString = Configuration.GetConnectionString("DefaultConnection") ??
                throw new InvalidOperationException("Conection String 'DefaultConnection' not found");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(ConnectionString));

            return services;
        }

        private static IServiceCollection AddAuthenticationConfig(this IServiceCollection services, IConfiguration configuration)
        {

            services.AddScoped<IAuthService, AuthService>();

            services.AddIdentity<ApplicationUser, ApplicationRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
            services.AddTransient<IAuthorizationHandler, PermissionAuthorizationHandler>();
            services.AddTransient<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();

            services.AddSingleton<IJwtProvider, JwtProvider>();
            // services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
            services.AddOptions<JwtOptions>()
                    .BindConfiguration(JwtOptions.SectionName)
                    .ValidateDataAnnotations()
                     .ValidateOnStart();
            services.AddOptions<MailSettings>()
           .BindConfiguration(nameof(MailSettings))
           .ValidateDataAnnotations()
           .ValidateOnStart();
            var settings = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
             .AddJwtBearer(o =>
             {
                 o.SaveToken = true;
                 o.TokenValidationParameters = new TokenValidationParameters
                 {
                     ValidateIssuerSigningKey = true,
                     ValidateIssuer = true,
                     ValidateAudience = true,
                     ValidateLifetime = true,
                     IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings?.Key!)),
                     ValidIssuer = settings?.Issuer,
                     ValidAudience = settings?.Audience
                 };
             });
            services.Configure<IdentityOptions>(options =>
            {
                options.Password.RequiredLength = 8;
                options.SignIn.RequireConfirmedEmail = true;
                options.User.RequireUniqueEmail = true;
            });

            return services;
        }

        public static IServiceCollection AddBackgroundJobsConfig(this IServiceCollection services, IConfiguration configuration)
        {
            // Add Hangfire services.
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(configuration.GetConnectionString("HangfireConnection")));

            // Add the processing server as IHostedService
            services.AddHangfireServer();

            return services;
        }

        public static IServiceCollection AddRateLimitingConfig(this IServiceCollection services)
        {
            services.AddRateLimiter(rateLimiterOptions =>
            {
                rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                rateLimiterOptions.AddConcurrencyLimiter(policyName: RateLimiters.UserLimiter, options =>
                {
                    options.PermitLimit = 10;
                    options.QueueLimit = 5;
                    options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                });

            });

            return services;

        }

        public static IServiceCollection AddAPIVersionConfig(this IServiceCollection services)
        {
            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;

                options.ApiVersionReader = new HeaderApiVersionReader("x-api-version");
            })
              .AddApiExplorer(options =>
              {
                  options.GroupNameFormat = "'v'V";
                  options.SubstituteApiVersionInUrl = true;
              });
            return services;
        }

        private static IServiceCollection AddOpenApiServices(this IServiceCollection services)
        {
            var serviceProvider = services.BuildServiceProvider();
            var apiVersionDescriptionProvider = serviceProvider.GetRequiredService<IApiVersionDescriptionProvider>();

            foreach (var description in apiVersionDescriptionProvider.ApiVersionDescriptions)
            {
                services.AddOpenApi(description.GroupName, options =>
                {
                    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
                    options.AddDocumentTransformer(new ApiVersioningTransformer(description));
                });
            }

            return services;
        }


    }
}
