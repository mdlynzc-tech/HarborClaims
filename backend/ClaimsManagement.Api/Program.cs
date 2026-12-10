using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ClaimsManagement.Api;
using ClaimsManagement.Api.Middleware;
using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using ClaimsManagement.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
    throw new InvalidOperationException("This assessment supports local Development/Testing only; public hosting is prohibited.");
builder.WebHost.UseUrls("http://127.0.0.1:5099");
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOptions<JwtSettings>().Bind(builder.Configuration.GetSection("Jwt"))
    .Validate(s => Encoding.UTF8.GetByteCount(s.Key) >= 32, "Configure Jwt:Key using development user-secrets or Jwt__Key; at least 32 bytes required.")
    .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer) && !string.IsNullOrWhiteSpace(s.Audience), "JWT issuer and audience are required.").ValidateOnStart();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<IOptions<JwtSettings>>((o, settings) =>
{
    var s = settings.Value;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s.Key)),
        ValidateIssuer = true, ValidIssuer = s.Issuer, ValidateAudience = true, ValidAudience = s.Audience,
        ValidateLifetime = true, RequireExpirationTime = true, ClockSkew = TimeSpan.Zero,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
    };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async ctx =>
        {
            if (!Guid.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) { ctx.Fail("Invalid identity."); return; }
            var db = ctx.HttpContext.RequestServices.GetRequiredService<ClaimsDbContext>();
            var role = ctx.Principal?.FindFirstValue(ClaimTypes.Role);
            if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.Role.ToString() == role, ctx.HttpContext.RequestAborted))
                ctx.Fail("Account or role is no longer available.");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddCors(o => o.AddPolicy("local", policy => policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<ClaimsDbContext>((sp, o) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var path = config["Database:Path"] ?? Path.Combine(builder.Environment.ContentRootPath, "harborclaims.db");
    o.UseSqlite($"Data Source={path};Foreign Keys=True;Default Timeout=10");
});
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenIssuer, TokenIssuer>();
builder.Services.AddScoped<IClaimsService, ClaimsService>();
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddSingleton<EventQueue>();
builder.Services.AddSingleton<IEventPublisher>(sp => sp.GetRequiredService<EventQueue>());
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Harbor Claims local API", Version = "v1", Description = "Fictional assessment. No real payments or notifications." });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] });
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages(async ctx =>
{
    var status = ctx.HttpContext.Response.StatusCode;
    await ctx.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
    {
        HttpContext = ctx.HttpContext,
        ProblemDetails = new ProblemDetails { Status = status, Title = status switch { 401 => "Authentication required", 403 => "Access denied", 404 => "Not found", 429 => "Too many login attempts", _ => "Request failed" },
            Extensions = { ["traceId"] = ctx.HttpContext.TraceIdentifier } }
    });
});
app.UseCors("local");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", application = "Harbor Claims", mode = "local-only" })).AllowAnonymous();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await db.Database.MigrateAsync();
    await DemoSeeder.Seed(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(),
        scope.ServiceProvider.GetRequiredService<IClaimsService>(), app.Configuration.GetValue("Seed:Claims", true));
}
app.Run();
public partial class Program { }
