using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var jwt = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32)
    throw new InvalidOperationException(
        "Podesite Jwt:Key (najmanje 32 karaktera), npr. kroz promenljivu okruženja Jwt__Key.");

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(config.GetConnectionString("Default")));

builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LocalClock>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<PhotoStorage>();
var travel = config.GetSection("Travel").Get<TravelOptions>() ?? new TravelOptions();
builder.Services.AddSingleton(travel);
void ConfigureMaps(HttpClient http)
{
    http.Timeout = TimeSpan.FromSeconds(6);
    http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", travel.UserAgent);
}
builder.Services.AddHttpClient<GeocodingService>(ConfigureMaps);
builder.Services.AddHttpClient<TravelService>(ConfigureMaps);
builder.Services.AddScoped<RouteService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<CraftsmanProfileService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.SigningKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        // Blokada važi odmah, a ne tek kad token istekne.
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async c =>
            {
                var db = c.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var id = c.Principal!.UserId();
                if (!await db.Users.AnyAsync(u => u.Id == id && u.BlockedAtUtc == null))
                    c.Fail("Nalog ne postoji ili je blokiran.");
            }
        };
    });
builder.Services.AddAuthorization();

// Ograničava pogađanje lozinki: broj pokušaja u minuti po IP adresi.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("AuthRequestsPerMinute", 20),
            Window = TimeSpan.FromMinutes(1)
        }));
    // Čuva javni servis za mape od prevelikog broja upita.
    o.AddPolicy("geo", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("AddressSearchesPerMinute", 15),
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(config.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Majstor Dom API", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Nalepite token dobijen prijavom (bez reči Bearer)."
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
});

var app = builder.Build();

// Pravi bazu pri prvom pokretanju i primenjuje nove migracije.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    if (config["Admin:Email"] is { Length: > 0 } adminEmail)
        await scope.ServiceProvider.GetRequiredService<AuthService>()
            .EnsureAdminAsync(adminEmail, config["Admin:Password"] ?? "");
    // Izmišljeni majstori služe samo za razvoj i nikad se ne upisuju u produkciji.
    if (app.Environment.IsDevelopment() && config.GetValue<bool>("SeedDemoData"))
        ActivatorUtilities.CreateInstance<DemoData>(scope.ServiceProvider).Seed();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Gotov frontend (izvor je u folderu web/) služi se iz wwwroot na istoj adresi kao API.
app.UseDefaultFiles();
// "no-cache" znači da pregledač svaki put pita da li ima novije verzije, pa se izmene vide odmah.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});

// Slike majstora su van wwwroot, jer se wwwroot briše pri svakoj izgradnji frontenda.
var photos = app.Services.GetRequiredService<PhotoStorage>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(photos.Root),
    RequestPath = PhotoStorage.UrlPrefix.TrimEnd('/'),
    OnPrepareResponse = c =>
    {
        // Naziv slike je jedinstven i sadržaj se ne menja, pa sme trajno da se pamti.
        c.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        c.Context.Response.Headers.XContentTypeOptions = "nosniff";
    }
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
// Adrese kao što je /zahtevi/5 razrešava frontend.
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});

app.Run();
