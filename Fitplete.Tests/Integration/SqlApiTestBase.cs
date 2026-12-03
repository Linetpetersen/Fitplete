using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Fitplete.API.Controllers;
using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Meals.DTOs;
using Fitplete.Application.Training.DTOs;
using Fitplete.Domain.Nutrition.Meals;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Fitplete.Tests.Integration;

[NonParallelizable, Category("SqlIntegration")]
public abstract class SqlApiTestBase
{
    private const string DatabasePrefix = "Fitplete_Test_Api_";
    protected const string Password = "FitpleteTest123!";

    private string? _databaseName;
    private DbContextOptions<FitpleteDbContext>? _databaseOptions;
    private ApiFactory? _factory;
    private HttpClient? _client;

    protected virtual IInterceptor? DatabaseInterceptor => null;

    [OneTimeSetUp]
    public async Task StartApiAsync()
    {
        string? configuredConnection = Environment.GetEnvironmentVariable("FITPLETE_SQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(configuredConnection))
        {
            Assert.Ignore("Set FITPLETE_SQL_TEST_CONNECTION to run against a disposable SQL Server database.");
        }

        _databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        string connectionString = new SqlConnectionStringBuilder(configuredConnection!)
        {
            InitialCatalog = _databaseName
        }.ConnectionString;

        _databaseOptions = new DbContextOptionsBuilder<FitpleteDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var database = OpenDatabase();
        await database.Database.EnsureCreatedAsync();

        _factory = new ApiFactory(connectionString, DatabaseInterceptor);
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [OneTimeTearDown]
    public async Task StopApiAsync()
    {
        try
        {
            _client?.Dispose();
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }
        }
        finally
        {
            if (_databaseOptions is not null)
            {
                await using var database = OpenDatabase();
                if (_databaseName is null || !_databaseName.StartsWith(DatabasePrefix, StringComparison.Ordinal) ||
                    database.Database.GetDbConnection().Database != _databaseName)
                {
                    throw new InvalidOperationException("Refusing to delete a database outside this fixture.");
                }

                await database.Database.EnsureDeletedAsync();
            }
        }
    }

    protected FitpleteDbContext OpenDatabase() =>
        new(_databaseOptions ?? throw new InvalidOperationException("The test database is not configured."));

    protected string CreateExpiredAccessToken(Guid userId) => _factory!.CreateExpiredAccessToken(userId);

    protected async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, object? body = null, string? accessToken = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client!.SendAsync(request);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.That(response.StatusCode, Is.EqualTo(expected), $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}");
        T? result = await response.Content.ReadFromJsonAsync<T>();
        Assert.That(result, Is.Not.Null);
        return result!;
    }

    protected async Task<T> GetAsync<T>(string path, TestAccount account)
    {
        using var response = await SendAsync(HttpMethod.Get, path, accessToken: account.AccessToken);
        return await ReadAsync<T>(response);
    }

    protected async Task<T> PostAsync<T>(string path, object body, TestAccount account)
    {
        using var response = await SendAsync(HttpMethod.Post, path, body, account.AccessToken);
        return await ReadAsync<T>(response, HttpStatusCode.Created);
    }

    protected async Task<TestAccount> RegisterAsync()
    {
        string email = $"fitplete-api-{Guid.NewGuid():N}@example.test";
        var registration = new RegisterUserRequest("Integration Tester", email, Password, new DateOnly(1995, 6, 10), null, null, null);
        using var created = await SendAsync(HttpMethod.Post, "/api/account/register", registration);
        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), "Register test account");

        using var loggedIn = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(email, Password));
        var session = await ReadAsync<LoginSessionResponse>(loggedIn);
        return new TestAccount(email, session.User.Id, session.AccessToken, session.RefreshToken);
    }

    protected Task<FoodResponse> AddFoodAsync(TestAccount account, string name, string? brand = null) =>
        PostAsync<FoodResponse>("/api/foods", new CreateFoodRequest(name, 100m, 4m, 10m, 2m, null, brand), account);

    protected Task<RecipeResponse> AddRecipeAsync(TestAccount account, string name, Guid foodId) =>
        PostAsync<RecipeResponse>("/api/recipes", new SaveCompleteRecipeRequest(name, 2, [new(foodId, 200m)]), account);

    protected Task<MealEntryResponse> AddMealAsync(TestAccount account, DateOnly date, MealItemType type, Guid sourceId) =>
        PostAsync<MealEntryResponse>("/api/meals", new CreateMealEntryRequest(date, MealType.Breakfast, type, sourceId, 1m, true), account);

    protected Task<ExerciseResponse> AddExerciseAsync(TestAccount account) =>
        PostAsync<ExerciseResponse>("/api/exercises", new CreateExerciseRequest("Integration row", MuscleGroup.Back, EquipmentType.Dumbbell), account);

    protected record TestAccount(string Email, Guid Id, string AccessToken, string RefreshToken);

    private sealed class ApiFactory(string connectionString, IInterceptor? interceptor)
        : WebApplicationFactory<AccountController>
    {
        private const string Issuer = "Fitplete.Integration";
        private const string Audience = "Fitplete.Integration.Client";
        private readonly byte[] _signingKey = RandomNumberGenerator.GetBytes(32);

        protected override IHost CreateHost(IHostBuilder builder)
        {
            // Minimal hosting reads these values before building the service provider.
            builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["environment"] = "Testing",
                ["ConnectionStrings:DefaultConnection"] = connectionString,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:Key"] = Convert.ToBase64String(_signingKey)
            }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            if (interceptor is not null)
            {
                builder.ConfigureTestServices(services =>
                    services.ConfigureDbContext<FitpleteDbContext>(options => options.AddInterceptors(interceptor)));
            }
        }

        public string CreateExpiredAccessToken(Guid userId)
        {
            var now = DateTime.UtcNow;
            var token = new JwtSecurityToken(
                Issuer,
                Audience,
                [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())],
                now.AddMinutes(-20),
                now.AddMinutes(-5),
                new SigningCredentials(new SymmetricSecurityKey(_signingKey), SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
