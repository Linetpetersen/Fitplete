using Fitplete.API.Errors;
using Fitplete.Application.Cycle;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Application.Training.Services;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Services;
using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Services;
using Fitplete.Application.Nutrition.Meals.Interfaces;
using Fitplete.Application.Nutrition.Meals.Services;
using Fitplete.Application.Nutrition.Goals.Interfaces;
using Fitplete.Application.Nutrition.Goals.Services;
using Fitplete.Application.Nutrition.MealCatalog;
using Fitplete.Infrastructure.Persistence;
using Fitplete.Infrastructure.Repositories;
using Fitplete.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

string connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

builder.Services.AddDbContext<FitpleteDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRefreshSessionRepository, RefreshSessionRepository>();

builder.Services.AddScoped<IPasswordHasher, IdentityPasswordHasher>();
builder.Services.AddSingleton<IRefreshTokenService, RefreshTokenService>();

builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICycleRepository, CycleRepository>();
builder.Services.AddScoped<CycleService>();

builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<ExerciseService>();
builder.Services.AddScoped<IWorkoutTemplateRepository, WorkoutTemplateRepository>();
builder.Services.AddScoped<IWorkoutTemplateExerciseCatalog, WorkoutTemplateExerciseCatalog>();
builder.Services.AddScoped<WorkoutTemplateService>();
builder.Services.AddScoped<IWorkoutSessionRepository, WorkoutSessionRepository>();
builder.Services.AddScoped<WorkoutSessionService>();

builder.Services.AddScoped<IFoodRepository, FoodRepository>();
builder.Services.AddScoped<FoodService>();
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();
builder.Services.AddScoped<RecipeService>();
builder.Services.AddScoped<IMealEntryRepository, MealEntryRepository>();
builder.Services.AddScoped<MealService>();
builder.Services.AddScoped<INutritionGoalRepository, NutritionGoalRepository>();
builder.Services.AddScoped<NutritionGoalService>();
builder.Services.AddScoped<IMealCatalogQuery, MealCatalogQuery>();

string jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

string jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is missing.");

byte[] signingKey = Convert.FromBase64String(jwtKey);

if (signingKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes.");
}

builder.Services.AddSingleton<ITokenService>(provider =>
{
    return new JwtTokenService(
        jwtIssuer,
        jwtAudience,
        jwtKey);
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
