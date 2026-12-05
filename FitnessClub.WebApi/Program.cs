using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using FluentValidation;
using LW4.FitnessClub.Data;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Filters;
using LW4.FitnessClub.Mapping;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;
using LW4.FitnessClub.Services;
using LW4.FitnessClub.Settings;
using LW4.FitnessClub.Validators;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// ---------- 0. Налаштування порту для Railway (змінна середовища PORT) ----------
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(int.Parse(port));
});

// ---------- 1. Налаштування з appsettings.json та Environment Variables ----------
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection(MongoDbSettings.SectionName));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<SeedSettings>(builder.Configuration.GetSection(SeedSettings.SectionName));
JwtSettings jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>();

// ---------- 2. MongoDB ----------
MongoMappingConfig.Register();
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.ConnectionString));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.DatabaseName));

// ---------- 3. Repository Layer (Scoped) ----------
builder.Services.AddScoped<ITrainerRepository, TrainerRepository>();
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<ITrainingSessionRepository, TrainingSessionRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// ---------- 4. Service Layer (Scoped) ----------
builder.Services.AddScoped<ITrainerService, TrainerService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ITrainingSessionService, TrainingSessionService>();
builder.Services.AddScoped<IClubService, ClubService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ---------- 5. AutoMapper, FluentValidation, обробка помилок ----------
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
builder.Services.AddValidatorsFromAssemblyContaining<BookSessionDtoValidator>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options => options.Filters.Add<FluentValidationFilter>())
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

// ---------- 6. JWT-автентифікація та авторизація за ролями ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = TokenService.CreateValidationParameters(jwtSettings, validateLifetime: true);
    });
builder.Services.AddAuthorization();

// ---------- 7. Swagger з підтримкою Bearer ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LW4 Fitness Club API",
        Version = "v1",
        Description = "Фітнес-клуб: тренери, абонементи, тренування. Controller → Service → Repository → MongoDB"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Вставте access token (без слова Bearer)"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var app = builder.Build();

// Наповнення MongoDB тестовими даними (якщо БД доступна та колекції порожні)
try
{
    await DataSeeder.SeedAsync(app.Services);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Пропущено початковий DataSeeder (перевірте MongoDb__ConnectionString).");
}

app.UseExceptionHandler();

// Swagger UI увімкнено безумовно (включно з Production на Railway)
app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "Fitness Club Web API (Variant 9)",
    environment = app.Environment.EnvironmentName,
    port,
    timestampUtc = DateTime.UtcNow
}));

app.MapControllers();

app.Run();

public partial class Program { }
