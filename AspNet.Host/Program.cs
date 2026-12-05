
using System.Security.Claims;
using System.Text;

using AspNet.Api.Exceptions;
using AspNet.Api.Middlewares;
using AspNet.Api.Services.Auth;
using AspNet.Api.Settings;

using AspNet.BLL.Mapping;
using AspNet.BLL.Services.Auth;
using AspNet.BLL.Services.Products;
using AspNet.BLL.Services.Users;
using AspNet.BLL.Validators.Products;

using AspNet.Data;
using AspNet.Data.Identity;
using AspNet.Data.Repositories;
using AspNet.Data.Repositories.Interfaces;
using AspNet.Data.Repositories.UnitOfWork;
using AspNet.Data.Seed;

using AspNet.MVC.Services.Api;
using AspNet.MVC.Services.Users;

using FluentValidation;
using FluentValidation.AspNetCore;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace AspNet.Host;

public class Program
{
    private const string SmartAuthenticationScheme = "Smart";
    private const string JwtAuthenticationScheme =
        JwtBearerDefaults.AuthenticationScheme;

    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // =====================================================
        // API + MVC CONTROLLERS
        // =====================================================

        builder.Services
            .AddControllersWithViews()
            .AddApplicationPart(typeof(AspNet.Api.Program).Assembly)
            .AddApplicationPart(typeof(AspNet.MVC.Program).Assembly)
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var problemDetails = new ValidationProblemDetails(
                        context.ModelState)
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Validation Failed",
                        Detail = "One or more validation errors occurred.",
                        Instance = context.HttpContext.Request.Path
                    };

                    problemDetails.Extensions["traceId"] =
                        context.HttpContext.TraceIdentifier;

                    return new BadRequestObjectResult(problemDetails);
                };
            });

        // =====================================================
        // DATABASE
        // =====================================================

        var connectionString = builder.Configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        // =====================================================
        // REPOSITORIES
        // =====================================================

        builder.Services.AddScoped<IProductRepository, ProductRepository>();
        builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
        builder.Services.AddScoped<ITagRepository, TagRepository>();
        builder.Services.AddScoped<IProductDetailsRepository, ProductDetailsRepository>();
        builder.Services.AddScoped<IProductTagRepository, ProductTagRepository>();

        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

        // =====================================================
        // BLL SERVICES
        // =====================================================

        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<ITagService, TagService>();
        builder.Services.AddScoped<IProductDetailsService, ProductDetailsService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IRoleService, RoleService>();

        // =====================================================
        // IDENTITY
        // =====================================================

        builder.Services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        // =====================================================
        // JWT SETTINGS
        // =====================================================

        var jwtSettings = builder.Configuration
            .GetSection("JwtSettings")
            .Get<JwtSettings>()
            ?? throw new InvalidOperationException(
                "JWT settings are missing.");

        if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
            string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
            string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException(
                "JWT configuration is incomplete.");
        }

        if (Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT SecretKey must be at least 32 bytes for HS256.");
        }

        if (jwtSettings.ExpirationInMinutes <= 0)
        {
            throw new InvalidOperationException(
                "JWT ExpirationInMinutes must be greater than zero.");
        }

        builder.Services.Configure<JwtSettings>(
            builder.Configuration.GetSection("JwtSettings"));

        builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
        builder.Services.AddScoped<IAuthService, AuthService>();

        // =====================================================
        // AUTHENTICATION: COOKIE + JWT
        // =====================================================

        builder.Services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = SmartAuthenticationScheme;
                options.DefaultAuthenticateScheme = SmartAuthenticationScheme;
                options.DefaultChallengeScheme = SmartAuthenticationScheme;
            })
            .AddPolicyScheme(
                SmartAuthenticationScheme,
                "JWT or Cookie authentication",
                options =>
                {
                    options.ForwardDefaultSelector = context =>
                    {
                        var path = context.Request.Path;

                        return path.StartsWithSegments("/api")
                            ? JwtAuthenticationScheme
                            : CookieAuthenticationDefaults.AuthenticationScheme;
                    };
                })
            .AddCookie(
                CookieAuthenticationDefaults.AuthenticationScheme,
                options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Account/AccessDenied";

                    options.Cookie.Name = "AspNet.MVC.Auth";
                    options.Cookie.HttpOnly = true;

                    options.Cookie.SecurePolicy =
                        builder.Environment.IsDevelopment()
                            ? CookieSecurePolicy.SameAsRequest
                            : CookieSecurePolicy.Always;

                    options.Cookie.SameSite = SameSiteMode.Lax;

                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                })
            .AddJwtBearer(
                JwtAuthenticationScheme,
                options =>
                {
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = jwtSettings.Issuer,

                            ValidateAudience = true,
                            ValidAudience = jwtSettings.Audience,

                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.FromMinutes(1),

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

                            RoleClaimType = ClaimTypes.Role,
                            NameClaimType = ClaimTypes.Name
                        };
                });

        builder.Services.AddAuthorization();

        // =====================================================
        // AUTOMAPPER
        // =====================================================

        builder.Services.AddAutoMapper(cfg =>
        {
            cfg.AddMaps(typeof(ProductProfile).Assembly);
        });

        // =====================================================
        // FLUENT VALIDATION
        // =====================================================

        builder.Services.AddFluentValidationAutoValidation();

        builder.Services.AddValidatorsFromAssemblyContaining<
            ProductAddModelValidator>();

        // =====================================================
        // EXCEPTION HANDLING + MIDDLEWARE
        // =====================================================

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();

        builder.Services.AddTransient<RequestLoggingMiddleware>();

        // =====================================================
        // SWAGGER
        // =====================================================

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "AspNet API",
                Version = "v1",
                Description =
                    "ASP.NET Core Web API with Identity and JWT Authentication"
            });

            options.AddSecurityDefinition("Bearer",
                new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token."
                });

            options.AddSecurityRequirement(
                new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
        });

        // =====================================================
        // MVC HTTP CLIENTS
        // =====================================================

        var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"];

        if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
            !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttp &&
             apiUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "ApiSettings:BaseUrl must be a valid absolute HTTP or HTTPS URL.");
        }

        if (!apiBaseUrl.EndsWith('/'))
        {
            apiUri = new Uri(apiBaseUrl + "/");
        }

        builder.Services.AddHttpContextAccessor();

        builder.Services.AddTransient<JwtAuthorizationHandler>();

        // AccountController: unauthenticated API client
        builder.Services.AddHttpClient("Api", client =>
        {
            client.BaseAddress = apiUri;
        });

        // Products
        builder.Services.AddHttpClient<
            IProductApiService,
            ProductApiService>(client =>
            {
                client.BaseAddress = apiUri;
            })
            .AddHttpMessageHandler<JwtAuthorizationHandler>();

        // Categories
        builder.Services.AddHttpClient<
            ICategoryApiService,
            CategoryApiService>(client =>
            {
                client.BaseAddress = apiUri;
            })
            .AddHttpMessageHandler<JwtAuthorizationHandler>();

        // Tags
        builder.Services.AddHttpClient<
            ITagApiService,
            TagApiService>(client =>
            {
                client.BaseAddress = apiUri;
            })
            .AddHttpMessageHandler<JwtAuthorizationHandler>();

        // Product Details
        builder.Services.AddHttpClient<
            IProductDetailsApiService,
            ProductDetailsApiService>(client =>
            {
                client.BaseAddress = apiUri;
            })
            .AddHttpMessageHandler<JwtAuthorizationHandler>();

        // Users
        builder.Services.AddHttpClient<
            IUserApiService,
            UserApiService>(client =>
            {
                client.BaseAddress = apiUri;
            })
            .AddHttpMessageHandler<JwtAuthorizationHandler>();

        // =====================================================
        // BUILD APPLICATION
        // =====================================================

        var app = builder.Build();

        // =====================================================
        // MIDDLEWARE PIPELINE
        // =====================================================

        app.UseExceptionHandler();

        app.UseMiddleware<RequestLoggingMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }
        else
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();

        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        // API attribute routes
        app.MapControllers();

        // MVC conventional route
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Account}/{action=Login}/{id?}");

        // =====================================================
        // DATABASE SEEDING
        // =====================================================

        try
        {
            await DbSeeder.SeedAsync(app.Services);
            await IdentitySeeder.SeedAsync(app.Services);
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Database seeding failed.");
            throw;
        }

        app.Run();
    }
}
