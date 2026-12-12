using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Handlers;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using BreakdwonMachine.Repositories;
using BreakdwonMachine.Services;
using BreakdwonMachine.Testing.DataGenerators;
using BreakdwonMachine.Testing.DataGenerators.Generators;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;

namespace BreakdwonMachine.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<WebClientOptions>()
            .Bind(configuration.GetSection(WebClientOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<LocalTimeOptions>()
            .Bind(configuration.GetSection(LocalTimeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ListQueryOptions>()
            .Bind(configuration.GetSection(ListQueryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DashboardOptions>()
            .Bind(configuration.GetSection(DashboardOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContextPool<AppDbContext>((serviceProvider, options) =>
        {
            var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            options.UseSqlServer(dbOptions.ConnectionString);

            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
            else
            {
                options.EnableThreadSafetyChecks(false);
            }
        });

        var jwtSettings = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.RequireSuperAdmin, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.SuperAdmin))
            .AddPolicy(AuthPolicies.RequireAdminOrSuperAdmin, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.SuperAdmin, UserRoles.Admin))
            .AddPolicy(AuthPolicies.RequireVerifiedUser, policy =>
                policy.RequireAuthenticatedUser())
            .AddPolicy(AuthPolicies.RequireLeaderProduction, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.LeaderProduction))
            .AddPolicy(AuthPolicies.RequireManagerProduction, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.ManagerProduction))
            .AddPolicy(AuthPolicies.RequireLeaderMaintenance, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.LeaderMaintenance))
            .AddPolicy(AuthPolicies.RequireManagerMaintenance, policy =>
                policy.RequireAuthenticatedUser().RequireRole(UserRoles.ManagerMaintenance))
            .AddPolicy(AuthPolicies.RequireProductionOrMaintenance, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    UserRoles.LeaderProduction,
                    UserRoles.ManagerProduction,
                    UserRoles.LeaderMaintenance,
                    UserRoles.ManagerMaintenance))
            .AddPolicy(AuthPolicies.RequireMaintenance, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    UserRoles.LeaderMaintenance,
                    UserRoles.ManagerMaintenance));

        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IClientContextResolver, ClientContextResolver>();
        services.AddSingleton<IRefreshTokenCookieService, RefreshTokenCookieService>();
        services.AddSingleton<DashboardWindowCalculator>();
        services.AddSingleton<TimeRangeResolver>();
        services.AddSingleton<CursorCodec>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<ILineRepository, LineRepository>();
        services.AddScoped<IMachineRepository, MachineRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IDamageReportRepository, DamageReportRepository>();
        services.AddScoped<IRepairScheduleRepository, RepairScheduleRepository>();
        services.AddScoped<IKytReportRepository, KytReportRepository>();
        services.AddScoped<IRepairLogRepository, RepairLogRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IMaintenanceExportRepository, MaintenanceExportRepository>();
        services.AddScoped<IDamageReportTrackingRepository, DamageReportTrackingRepository>();

        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<ILineService, LineService>();
        services.AddScoped<IMachineService, MachineService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IDamageReportService, DamageReportService>();
        services.AddScoped<IRepairScheduleService, RepairScheduleService>();
        services.AddScoped<IKytReportService, KytReportService>();
        services.AddScoped<IRepairLogService, RepairLogService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IMaintenanceExportService, MaintenanceExportService>();
        services.AddScoped<IDamageReportTrackingService, DamageReportTrackingService>();

        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
            };
        });

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database");

        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Masukkan JWT Access Token Anda."
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        var webClientOptions = configuration.GetSection(WebClientOptions.SectionName).Get<WebClientOptions>() ?? new();
        var isDevOrTesting = environment.IsDevelopment() || environment.IsEnvironment("Testing");

        services.AddCors(options =>
        {
            if (isDevOrTesting)
            {
                options.AddPolicy(CorsPolicies.DevAndTesting, policy =>
                    policy.SetIsOriginAllowed(_ => true)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials());
            }

            if (webClientOptions.AllowedOrigins.Length > 0)
            {
                options.AddPolicy(CorsPolicies.WebClient, policy =>
                    policy.WithOrigins(webClientOptions.AllowedOrigins)
                          .WithHeaders("Authorization", "Content-Type", "X-Client-Type")
                          .WithMethods("GET", "POST", "PUT", "DELETE")
                          .AllowCredentials());
            }
        });

        if (isDevOrTesting)
        {
            services.AddOptions<TestDataGeneratorOptions>()
                .Bind(configuration.GetSection(TestDataGeneratorOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton<DamageReportGenerator>();
            services.AddSingleton<RepairScheduleGenerator>();
            services.AddSingleton<KytReportGenerator>();
            services.AddSingleton<RepairLogGenerator>();
            services.AddScoped<TestDataGeneratorService>();
            services.AddScoped<TestDataCleanupService>();
        }

        return services;
    }
}