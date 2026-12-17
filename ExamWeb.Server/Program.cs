using ExamWeb.Application.IService;
using ExamWeb.Application.Options;
using ExamWeb.Infrastructure.Data;
using ExamWeb.Infrastructure.Services;
using ExamWeb.Server.Services;
using ExamWeb.Server.Hubs;
using ExamWeb.Server.Options;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;

namespace ExamWeb.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            const long maxPdfUploadBytes = 50L * 1024 * 1024;
            var builder = WebApplication.CreateBuilder(args);
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Limits.MaxRequestBodySize = maxPdfUploadBytes;
            });
            var workspaceServerSettingsPath = Path.Combine(builder.Environment.ContentRootPath, "ExamWeb.Server");
            if (Directory.Exists(workspaceServerSettingsPath))
            {
                builder.Configuration
                    .AddJsonFile(Path.Combine(workspaceServerSettingsPath, "appsettings.json"), optional: true, reloadOnChange: true)
                    .AddJsonFile(Path.Combine(workspaceServerSettingsPath, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true)
                    .AddEnvironmentVariables();

                if (args.Length > 0)
                {
                    builder.Configuration.AddCommandLine(args);
                }
            }

            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();
            builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "DataProtectionKeys")));
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = maxPdfUploadBytes;
            });

            builder.Services.AddControllers()
                .AddJsonOptions(opt =>
                {
                    opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.SetIsOriginAllowed(_ => true) // Cho phép mọi Frontend Port kết nối
                          .AllowAnyMethod()              // Cho phép mọi phương thức (GET, POST, OPTIONS...)
                          .AllowAnyHeader()              // Cho phép mọi Header
                          .AllowCredentials();           // Cho phép đính kèm token bảo mật
                });
            });
            builder.Services.AddOpenApi();
            var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
            if (string.Equals(databaseProvider, "PostgreSql", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = builder.Configuration.GetConnectionString("PostgreSql")
                    ?? throw new InvalidOperationException("Set ConnectionStrings:PostgreSql to use PostgreSQL.");
                connectionString = PostgreSqlAppDbContext.WithRootCertificate(connectionString,
                    builder.Configuration["Database:PostgreSqlRootCertificate"]);
                builder.Services.AddDbContext<AppDbContext, PostgreSqlAppDbContext>(options =>
                    options.UseNpgsql(connectionString, databaseOptions => databaseOptions.EnableRetryOnFailure()));
            }
            else if (string.Equals(databaseProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = builder.Configuration.GetConnectionString("DefaultConnectionString");
                builder.Services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(connectionString, databaseOptions => databaseOptions.EnableRetryOnFailure()));
            }
            else
            {
                throw new InvalidOperationException("Database:Provider must be SqlServer or PostgreSql.");
            }
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<ITestService, TestService>();
            builder.Services.AddScoped<IStudentService, StudentService>();
            builder.Services.AddScoped<IOnlineClassService, OnlineClassService>();
            builder.Services.AddScoped<IScheduleService, ScheduleService>();
            builder.Services.AddScoped<IArenaService, ArenaService>();
            builder.Services.AddScoped<IChatService, ChatService>();
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<OnlineClassSocketManager>();
            builder.Services.AddSingleton<IOnlineClassRealtimeNotifier>(sp => sp.GetRequiredService<OnlineClassSocketManager>());
            builder.Services.AddSingleton<ArenaSocketManager>();
            builder.Services.AddSingleton<ChatPresenceTracker>();
            builder.Services.AddAuthorization();
            builder.Services.AddHealthChecks();
            builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
            builder.Services.Configure<AiSettings>(builder.Configuration.GetSection("AI"));
            builder.Services.AddHttpClient<IAiAssistantService, AiAssistantService>();

            var jwtSettings = builder.Configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["Key"] ?? string.Empty;
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, option =>
                {
                    option.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings["Issuer"],
                        ValidAudience = jwtSettings["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                        RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                        NameClaimType = System.Security.Claims.ClaimTypes.Name
                    };
                    option.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;
                            if (!string.IsNullOrWhiteSpace(accessToken) &&
                                (path.StartsWithSegments("/ws/online-class") ||
                                 path.StartsWithSegments("/ws/arena") ||
                                 path.StartsWithSegments("/hubs/chat")))
                            {
                                context.Token = accessToken;
                            }

                            return Task.CompletedTask;
                        },
                        OnAuthenticationFailed = context =>
                        {
                            if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                            {
                                context.Response.Headers["Token-Expired"] = "true";
                            }
                            return Task.CompletedTask;
                        }
                    };
                });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.Migrate();
                if (dbContext is PostgreSqlAppDbContext)
                {
                    BootstrapAdministrator(dbContext, app.Configuration);
                }
                else
                {
                    SeedDefaultAccounts(dbContext);
                }
            }

            var clientDistCandidates = new[]
            {
                Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "examweb.client", "dist")),
                Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "examweb.client", "dist"))
            };
            var clientDistPath = clientDistCandidates.FirstOrDefault(Directory.Exists) ?? clientDistCandidates[0];
            var hasClientDist = Directory.Exists(clientDistPath);

            if (hasClientDist)
            {
                var clientDistProvider = new PhysicalFileProvider(clientDistPath);
                app.UseDefaultFiles(new DefaultFilesOptions
                {
                    FileProvider = clientDistProvider
                });
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = clientDistProvider
                });
            }
            else
            {
                app.UseDefaultFiles();
                app.MapStaticAssets();
            }

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }
            else
            {
                app.UseHttpsRedirection();
            }

            app.UseWebSockets(new WebSocketOptions
            {
                KeepAliveInterval = TimeSpan.FromSeconds(30)
            });
            app.UseCors("AllowAll");
            app.UseAuthentication();
            app.UseAuthorization();
            

            app.Map("/ws/online-class", async context =>
            {
                var socketManager = context.RequestServices.GetRequiredService<OnlineClassSocketManager>();
                await socketManager.HandleConnectionAsync(context);
            });
            app.Map("/ws/arena", async context =>
            {
                var socketManager = context.RequestServices.GetRequiredService<ArenaSocketManager>();
                await socketManager.HandleConnectionAsync(context);
            });
            app.MapHub<ChatHub>("/hubs/chat");
            app.MapControllers();
            app.MapHealthChecks("/api/health").AllowAnonymous();

            if (hasClientDist)
            {
                app.MapMethods("/", [HttpMethods.Get, HttpMethods.Head], () =>
                    Results.File(Path.Combine(clientDistPath, "index.html"), "text/html; charset=utf-8"))
                    .AllowAnonymous();

                app.MapFallback(async context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        await context.Response.WriteAsJsonAsync(new { message = "API endpoint không tồn tại" });
                        return;
                    }

                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(Path.Combine(clientDistPath, "app.html"));
                });
            }
            else
            {
                app.MapFallbackToFile("/", "index.html");
                app.MapFallbackToFile("/app.html");
            }

            app.Run();
        }

        private static void SeedDefaultAccounts(AppDbContext dbContext)
        {
            SeedAccount(dbContext, "admin", "admin123", "Admin", "Thầy giáo");
            SeedAccount(dbContext, "user", "user123", "User", "Học sinh");
            dbContext.SaveChanges();
        }

        private static void BootstrapAdministrator(AppDbContext dbContext, IConfiguration configuration)
        {
            if (dbContext.Accounts.Any(account => account.Role == "Admin"))
            {
                return;
            }

            var username = configuration["BootstrapAdmin:Username"]?.Trim();
            var password = configuration["BootstrapAdmin:Password"];
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
            {
                throw new InvalidOperationException("Set BootstrapAdmin:Username and a BootstrapAdmin:Password of at least 12 characters for the first administrator.");
            }

            if (dbContext.Accounts.Any(account => account.Username == username))
            {
                throw new InvalidOperationException("The bootstrap administrator username is already in use.");
            }

            SeedAccount(dbContext, username, password, "Admin", "Thầy giáo");
            dbContext.SaveChanges();
        }

        private static void SeedAccount(
            AppDbContext dbContext,
            string username,
            string password,
            string role,
            string displayName)
        {
            if (dbContext.Accounts.Any(x => x.Username == username))
            {
                return;
            }

            var account = new Account(username, displayName, role);
            account.ChangePasswordHash(PasswordHashing.Hash(password));
            if (role == "User")
            {
                account.ChangeStudentInfo("10", "A1");
            }
            dbContext.Accounts.Add(account);
        }
    }
}
