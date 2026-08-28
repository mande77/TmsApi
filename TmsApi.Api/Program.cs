using System.Threading.RateLimiting;
using System.Text;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TmsApi.Api.Authorization;
using TmsApi.Api.Filters;
using TmsApi.Api.Hubs; // 👈 SignalR Hub Namespace ተጨምሯል
using TmsApi.Api.Middleware;
using TmsApi.Api.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Infrastructure.Identity;
using TmsApi.Infrastructure.Services;

namespace TmsApi.Api
{
#pragma warning disable CA1050
    public partial class Program
#pragma warning restore CA1050
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    var jwtKey = builder.Configuration["Jwt:Key"];
                    if (string.IsNullOrWhiteSpace(jwtKey))
                    {
                        throw new InvalidOperationException("JWT signing key is missing. Set Jwt:Key in user secrets.");
                    }

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        RoleClaimType = ClaimTypes.Role,
                        NameClaimType = ClaimTypes.NameIdentifier
                    };

                    // SignalR: WebSocket connections pass JWT via query string
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;
                            if (!string.IsNullOrEmpty(accessToken) &&
                                path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                            }
                            return Task.CompletedTask;
                        }
                    };
                })
                .AddScheme<AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);

            builder.Services.AddAuthorization();

            // Resource-based authorization: Instructors can only edit their own courses
            builder.Services.AddAuthorizationBuilder()
                .AddPolicy("CanEditCourse", policy =>
                    policy.Requirements.Add(new CourseInstructorRequirement()));

            builder.Services.AddSingleton<IAuthorizationHandler, CourseInstructorHandler>();

            builder.Services.AddIdentityCore<TmsUser>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<TmsDbContext>();

            builder.Services.AddScoped<TokenService>();

            // 1. CORS Policy Setup for Angular Frontend
            var allowedOrigins = builder.Configuration
                .GetSection("AllowedOrigins").Get<string[]>()
                ?? new[] { "http://localhost:4200" };

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("TmsClient", policy =>
                {
                    policy.SetIsOriginAllowed(origin =>
                    {
                        if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                        {
                            if (uri.Scheme == "http" &&
                                (uri.Host == "localhost" || uri.Host == "127.0.0.1"))
                            {
                                return true;
                            }
                        }

                        return allowedOrigins.Contains(origin);
                    })
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
                });
            });

            builder.Services.AddControllers(options => { options.Filters.Add<AuditLogFilter>(); });

            // 🚨 [ማስተካከያ 1]: SignalR ን በ Dependency Injection መመዝገብ
            builder.Services.AddSignalR();

            builder.Services.AddHybridCache(options =>
            {
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(10),
                    LocalCacheExpiration = TimeSpan.FromMinutes(2)
                };
            });

            builder.Services.AddRateLimiter(options =>
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    var (partitionKey, tier) = ApiKeyResolver.Resolve(httpContext);
                    return tier switch
                    {
                        ApiKeyTier.Paid => RateLimitPartition.GetTokenBucketLimiter(
                            $"paid:{partitionKey}",
                            _ => new TokenBucketRateLimiterOptions
                            {
                                TokenLimit = 200,
                                TokensPerPeriod = 100,
                                ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                                QueueLimit = 0,
                                AutoReplenishment = true
                            }),
                        ApiKeyTier.Free => RateLimitPartition.GetTokenBucketLimiter(
                            $"free:{partitionKey}",
                            _ => new TokenBucketRateLimiterOptions
                            {
                                TokenLimit = 30,
                                TokensPerPeriod = 10,
                                ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                                QueueLimit = 0,
                                AutoReplenishment = true
                            }),
                        _ => RateLimitPartition.GetTokenBucketLimiter(
                            $"anon:{partitionKey}",
                            _ => new TokenBucketRateLimiterOptions
                            {
                                TokenLimit = 10,
                                TokensPerPeriod = 5,
                                ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                                QueueLimit = 0,
                                AutoReplenishment = true
                            })
                    };
                });

                options.AddConcurrencyLimiter("transcripts", opt =>
                {
                    opt.PermitLimit = 5;
                    opt.QueueLimit = 20;
                    opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                });

                // Auth endpoint limiter: max 5 login attempts per minute
                options.AddFixedWindowLimiter("AuthLimiter", opt =>
                {
                    opt.PermitLimit = 5;
                    opt.Window = TimeSpan.FromMinutes(1);
                    opt.QueueLimit = 0;
                });

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, ct) =>
                {
                    var retryAfter = "10";
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ts))
                    {
                        retryAfter = ((int)ts.TotalSeconds).ToString();
                    }

                    context.HttpContext.Response.Headers.RetryAfter = retryAfter;
                    context.HttpContext.Response.ContentType = "application/problem+json";
                    await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Title = "Rate limit exceeded",
                        Detail = $"Too many requests. Retry after {retryAfter} seconds.",
                        Status = StatusCodes.Status429TooManyRequests,
                        Type = "https://tms.local/errors/rate_limit_exceeded"
                    }, ct);
                };
            });

            builder.Services
                .AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                    options.ApiVersionReader = new UrlSegmentApiVersionReader();
                })
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

            builder.Services.AddOpenApi("v1",
                options => { options.ShouldInclude = (description) => description.GroupName == "v1"; });

            builder.Services.AddOpenApi("v2",
                options => { options.ShouldInclude = (description) => description.GroupName == "v2"; });

            builder.Services.AddDbContext<TmsDbContext>(options =>
            {
                options.UseNpgsql(
                    builder.Configuration.GetConnectionString("TmsDatabase"));

                options.LogTo(Console.WriteLine, LogLevel.Information);
                options.EnableSensitiveDataLogging();
            });

            // =========================================================
            // 2. Application Services Dependency Injection Registrations
            // =========================================================
            builder.Services.AddScoped<Application.Interfaces.ICourseService, CourseService>();
            builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
            builder.Services.AddHostedService<EnrollmentWorker>();

            builder.Services.AddExceptionHandler<TmsGlobalExceptionHandler>();
            builder.Services.AddProblemDetails();
            builder.Services.AddHealthChecks()
                .AddDbContextCheck<TmsDbContext>();

            // Antiforgery token service
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-XSRF-TOKEN";
                options.FormFieldName = "__RequestVerificationToken";
                options.Cookie.HttpOnly = true;
                // SameAsRequest → Secure on HTTPS, plain over localhost HTTP.
                // `Always` throws when GetAndStoreTokens runs over http:// in dev.
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = SameSiteMode.Strict;
            });

            builder.Host.UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                // Skip ValidateOnBuild in test environment to avoid
                // conflicts when WebApplicationFactory swaps the DB provider
                options.ValidateOnBuild = !builder.Environment.IsEnvironment("Testing");
            });

            var app = builder.Build();

            app.UseExceptionHandler();
            app.UseStatusCodePages();

            app.UseMiddleware<RequestLoggingMiddleware>();
            app.UseMiddleware<V1DeprecationMiddleware>();

            // Security response headers
            app.Use(async (context, next) =>
            {
                context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
                context.Response.Headers.Append("X-Frame-Options", "DENY");
                context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
                context.Response.Headers.Append(
                    "Content-Security-Policy",
                    "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline';");
                await next();
            });

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();

                app.MapScalarApiReference(options =>
                {
                    options.Title = "TMS API Documentation";
                    options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
                });
            }

            app.UseHttpsRedirection();

            app.UseRouting();
            app.UseCors("TmsClient");
            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            // Antiforgery Cookie Middleware - Pipeline order is critical
            app.Use(async (context, next) =>
            {
                if (context.User.Identity?.IsAuthenticated == true || context.Request.Cookies.ContainsKey("tms_auth"))
                {
                    var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
                    var tokens = antiforgery.GetAndStoreTokens(context);

                    context.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
                    {
                        HttpOnly = false, // MUST be false for client access
                        Secure = !builder.Environment.IsDevelopment(),
                        SameSite = SameSiteMode.Strict
                    });
                }
                await next(context);
            });

            app.MapControllers();

            // 🚨 [ማስተካከያ 2]: SignalR Hub Route Mapping
            app.MapHub<TmsHub>("/hubs/tms").RequireCors("TmsClient");

            app.MapHealthChecks("/health");

            app.MapGet("/api/error", () => { throw new TmsDatabaseException("Simulated database failure"); });

            app.MapGet("/api/assessments/results", () =>
            {
                return Results.Ok(new
                {
                    courseCode = "CS-101",
                    studentId = "S-001",
                    letterGrade = "A"
                });
            }).RequireAuthorization();

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<TmsDbContext>();

                // Only run relational migrations when using a real database provider
                if (context.Database.IsRelational())
                {
                    context.Database.Migrate();
                }
                else
                {
                    // InMemory provider (used in tests) — just ensure schema exists
                    context.Database.EnsureCreated();
                }

                if (!context.Students.Any())
                {
                    var students = new List<Student>
                    {
                        new Student
                        {
                            RegistrationNumber = "TMS-2026-0001",
                            Name = "Alice Smith",
                            GPA = 3.8m,
                            IsActive = true
                        },
                        new Student
                        {
                            RegistrationNumber = "TMS-2026-0002",
                            Name = "Bob Jones",
                            GPA = 2.9m,
                            IsActive = true
                        }
                    };

                    context.Students.AddRange(students);
                    context.SaveChanges();

                    var courses = new List<Course>
                    {
                        new Course
                        {
                            Code = "CS-101",
                            Title = "Introduction to Computer Science",
                            MaxCapacity = 30
                        },
                        new Course
                        {
                            Code = "CS-201",
                            Title = "Data Structures",
                            MaxCapacity = 25
                        }
                    };

                    context.Courses.AddRange(courses);
                    context.SaveChanges();

                    var enrollments = new List<Enrollment>
                    {
                        new Enrollment
                        {
                            StudentId = students[0].Id,
                            CourseId = courses[0].Id,
                            Status = "Approved",
                            Grade = 4.0m
                        },
                        new Enrollment
                        {
                            StudentId = students[1].Id,
                            CourseId = courses[1].Id,
                            Status = "Approved",
                            Grade = 3.5m
                        }
                    };

                    context.Enrollments.AddRange(enrollments);
                    context.SaveChanges();
                }

                // ===========================================
                // Idempotent demo seeding (runs every startup)
                // ===========================================

                // DB-401 is at maximum capacity (1/1) — used to demo the
                // 409 ProblemDetails rejection when enrolling in a full course.
                if (!context.Courses.Any(c => c.Code == "DB-401"))
                {
                    var db401 = new Course
                    {
                        Code = "DB-401",
                        Title = "Database Internals",
                        MaxCapacity = 1
                    };

                    context.Courses.Add(db401);
                    context.SaveChanges();

                    // Fill it to maximum capacity so enrollments are rejected
                    var anyStudent = context.Students.FirstOrDefault();
                    if (anyStudent != null)
                    {
                        context.Enrollments.Add(new Enrollment
                        {
                            StudentId = anyStudent.Id,
                            CourseId = db401.Id,
                            Status = "Approved"
                        });
                        context.SaveChanges();
                    }
                }

                // WEB-201 has no enrollments — safe to delete, used to demo
                // a successful optimistic delete (no rollback).
                if (!context.Courses.Any(c => c.Code == "WEB-201"))
                {
                    context.Courses.Add(new Course
                    {
                        Code = "WEB-201",
                        Title = "Web Development Fundamentals",
                        MaxCapacity = 20
                    });
                    context.SaveChanges();
                }

                // Seed identity roles and default users (admin, instructor)
                // Only seed identity users when using a real database (not InMemory tests)
                if (context.Database.IsRelational())
                {
                    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<TmsUser>>();
                    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                    await DataSeeder.SeedIdentityAsync(userManager, roleManager);
                }
            }

            app.Run();
        }
    }

#pragma warning disable CA1050
    public class EnrollmentWorker : BackgroundService
#pragma warning restore CA1050
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EnrollmentWorker> _logger;

        public EnrollmentWorker(IServiceScopeFactory scopeFactory, ILogger<EnrollmentWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        _ = scope.ServiceProvider.GetRequiredService<IEnrollmentService>();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred processing enrollment background worker.");
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

#pragma warning disable CA1050
    public class TmsGlobalExceptionHandler : IExceptionHandler
#pragma warning restore CA1050
    {
        private readonly ILogger<TmsGlobalExceptionHandler> _logger;

        public TmsGlobalExceptionHandler(ILogger<TmsGlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);

            var (statusCode, title, type) = exception switch
            {
                TmsDatabaseException => (
                    StatusCodes.Status500InternalServerError,
                    "Database Error",
                    "https://tms.local/errors/database-error"),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "https://tms.local/errors/internal-server-error")
            };

            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = title,
                Detail = exception.Message,
                Status = statusCode,
                Type = type,
                Instance = httpContext.Request.Path
            }, cancellationToken);

            return true;
        }
    }

    [Serializable]
#pragma warning disable CA1050
    public class TmsDatabaseException : Exception
#pragma warning restore CA1050
    {
        public TmsDatabaseException()
        {
        }

        public TmsDatabaseException(string message)
            : base(message)
        {
        }

        public TmsDatabaseException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

// Expose Program to WebApplicationFactory<Program> in TmsApi.Tests
#pragma warning disable CA1050
public partial class Program { }
#pragma warning restore CA1050
}