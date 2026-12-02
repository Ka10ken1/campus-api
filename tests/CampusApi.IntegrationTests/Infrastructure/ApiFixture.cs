using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace CampusApi.IntegrationTests.Infrastructure;

public class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgis/postgis:16-3.4-alpine").Build();

    private ApiFactory _factory = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Configure(_postgres.GetConnectionString());

        _factory = new ApiFactory();

        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CampusDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public async Task<TestUser> CreateUserAsync(string displayName = "Test User")
    {
        var user = new User { Id = Guid.NewGuid(), DisplayName = displayName };

        await UseDbAsync(async db =>
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });

        await using var scope = _factory.Services.CreateAsyncScope();
        var tokens = await scope.ServiceProvider.GetRequiredService<ITokenService>().CreateTokensAsync(user.Id, CancellationToken.None);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        return new TestUser(user.Id, displayName, client, tokens.RefreshToken);
    }

    public HttpClient CreateAnonymousClient()
    {
        var client = _factory.CreateClient();
        var address = $"10.{Random.Shared.Next(256)}.{Random.Shared.Next(256)}.{Random.Shared.Next(1, 255)}";

        client.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.HeaderName, address);

        return client;
    }

    public FakeFileStorage Storage => _factory.Storage;

    public static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 1];
    public static readonly byte[] PdfBytes = "%PDF-1.7\nnotes"u8.ToArray();

    /// Uploads a file the way the app does: ask for a slot, put the bytes in storage, then complete it.
    public async Task<Guid> UploadAsync(TestUser user, byte[] bytes, string contentType = "image/jpeg", string fileName = "board.jpg")
    {
        var slot = await user.Client.PostAsJsonAsync("/files", new { fileName, contentType, sizeBytes = bytes.Length });
        slot.EnsureSuccessStatusCode();

        var fileId = (await slot.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("fileId").GetGuid();
        var storageKey = await UseDbAsync(db => db.FileObjects.Where(x => x.Id == fileId).Select(x => x.StorageKey).SingleAsync());

        Storage.Put(CampusApi.Storage.FileBucketKeys.Staging, storageKey, bytes, contentType);

        var complete = await user.Client.PostAsync($"/files/{fileId}/complete", null);
        complete.EnsureSuccessStatusCode();

        return fileId;
    }

    public async Task<TestUser> CreateAdminAsync()
    {
        var admin = await CreateUserAsync("Admin");

        await UseDbAsync(db => db.Users
            .Where(x => x.Id == admin.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.Role, UserRoleEnum.Admin)));

        return admin;
    }

    public async Task UseDbAsync(Func<CampusDbContext, Task> action)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        await action(scope.ServiceProvider.GetRequiredService<CampusDbContext>());
    }

    public async Task<T> UseDbAsync<T>(Func<CampusDbContext, Task<T>> action)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<CampusDbContext>());
    }

    private static void Configure(string connectionString)
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", connectionString);
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "q8Zr2vN5xYb7LmP0aTkWc3HdJf6GuE9sRiVoXnA4Bt1=");
        Environment.SetEnvironmentVariable("FileStorage__Endpoint", "http://localhost:9");
        Environment.SetEnvironmentVariable("FileStorage__AccessKeyId", "test");
        Environment.SetEnvironmentVariable("FileStorage__SecretAccessKey", "test");
        Environment.SetEnvironmentVariable("FileStorage__CreateBucketsOnStartup", "false");
        Environment.SetEnvironmentVariable("RabbitMq__Host", "127.0.0.1");
        Environment.SetEnvironmentVariable("RabbitMq__Port", "1");
    }
}
