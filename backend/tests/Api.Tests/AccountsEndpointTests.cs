using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NeighbourhoodExplorer.Api.Features.Accounts.Contracts;
using NeighbourhoodExplorer.Etl.Database;
using Npgsql;
using Testcontainers.PostgreSql;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly string? providedConnectionString =
        Environment.GetEnvironmentVariable("TEST_DATABASE_CONNECTION_STRING");
    private readonly PostgreSqlContainer? container =
        string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_DATABASE_CONNECTION_STRING"))
            ? new PostgreSqlBuilder("postgis/postgis:16-3.4").Build()
            : null;

    public string ConnectionString =>
        providedConnectionString ?? container!.GetConnectionString();

    public string CaferagaNeighborhoodId { get; private set; } = string.Empty;

    public string FenerbahceNeighborhoodId { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        if (container is not null)
        {
            await container.StartAsync();
        }

        await using var dataSource = NpgsqlDataSource.Create(ConnectionString);
        await EtlSchema.EnsureAsync(dataSource, CancellationToken.None);

        var sourceId = $"account-tests-{Guid.NewGuid():N}";
        var provinceId = await InsertAreaAsync(
            dataSource,
            sourceId,
            "province",
            parentId: null,
            "İstanbul",
            "account-tests-province");
        var districtId = await InsertAreaAsync(
            dataSource,
            sourceId,
            "district",
            provinceId,
            "Kadıköy",
            "account-tests-district");
        var caferagaId = await InsertAreaAsync(
            dataSource,
            sourceId,
            "neighborhood",
            districtId,
            "Caferağa",
            "account-tests-caferaga");
        var fenerbahceId = await InsertAreaAsync(
            dataSource,
            sourceId,
            "neighborhood",
            districtId,
            "Fenerbahçe",
            "account-tests-fenerbahce");

        CaferagaNeighborhoodId = caferagaId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        FenerbahceNeighborhoodId = fenerbahceId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }

    private static async Task<long> InsertAreaAsync(
        NpgsqlDataSource dataSource,
        string sourceId,
        string level,
        long? parentId,
        string name,
        string sourceFeatureId)
    {
        await using var command = dataSource.CreateCommand("""
            INSERT INTO admin_area (
                parent_id, level, country_code, name, name_normalized,
                geometry, centroid, source_id, source_feature_id)
            VALUES (
                @parent_id, @level, 'TR', @name, @name_normalized,
                ST_GeomFromText('MULTIPOLYGON(((28 41,29 41,29 42,28 42,28 41)))', 4326),
                ST_GeomFromText('POINT(28.5 41.5)', 4326),
                @source_id, @source_feature_id)
            RETURNING id
            """);
        command.Parameters.AddWithValue("parent_id", (object?)parentId ?? DBNull.Value);
        command.Parameters.AddWithValue("level", level);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("name_normalized", name.ToLowerInvariant());
        command.Parameters.AddWithValue("source_id", sourceId);
        command.Parameters.AddWithValue("source_feature_id", sourceFeatureId);

        return Convert.ToInt64(await command.ExecuteScalarAsync(CancellationToken.None));
    }
}

public sealed class AccountsEndpointTests(PostgresContainerFixture database) : IClassFixture<PostgresContainerFixture>
{
    private const string ValidPassword = "une-phrase-de-passe-longue-42";

    [Fact]
    public async Task Registration_confirmation_login_and_favorites_work_end_to_end()
    {
        using var outbox = new TemporaryDirectory();
        using var factory = CreateFactory(database.ConnectionString, outbox.Path);
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        await RegisterAsync(client, email, "Camille", "fr");
        var confirmation = await ReadLatestConfirmationLinkAsync(outbox.Path);
        await ConfirmAsync(client, confirmation);

        var loginResponse = await PostAsync(client, "/api/v1/auth/login", new { email, password = ValidPassword });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        await EnsureCsrfTokenAsync(client);

        var me = await client.GetFromJsonAsync<MeResponse>("/api/v1/me");
        Assert.NotNull(me);
        Assert.Equal(email, me.Email);
        Assert.Equal("Camille", me.DisplayName);

        var emptyFavorites = await client.GetFromJsonAsync<FavoritesResponse>("/api/v1/me/favorites");
        Assert.NotNull(emptyFavorites);
        Assert.Empty(emptyFavorites.Items);

        var caferagaPath = $"/api/v1/me/favorites/neighborhood/{database.CaferagaNeighborhoodId}";
        var putResponse = await PutAsync(client, caferagaPath);
        Assert.Equal(HttpStatusCode.NoContent, putResponse.StatusCode);
        var secondPutResponse = await PutAsync(client, caferagaPath);
        Assert.Equal(HttpStatusCode.NoContent, secondPutResponse.StatusCode);

        var fenerbahcePath = $"/api/v1/me/favorites/neighborhood/{database.FenerbahceNeighborhoodId}";
        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(client, fenerbahcePath)).StatusCode);

        var favorites = await client.GetFromJsonAsync<FavoritesResponse>("/api/v1/me/favorites");
        Assert.NotNull(favorites);
        Assert.Equal(2, favorites.Items.Count);
        Assert.Contains(favorites.Items, item =>
            item.TargetId == database.CaferagaNeighborhoodId
            && item.Name == "Caferağa"
            && item.District == "Kadıköy");
        Assert.Contains(favorites.Items, item =>
            item.TargetId == database.FenerbahceNeighborhoodId
            && item.Name == "Fenerbahçe");

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(client, caferagaPath)).StatusCode);
        var afterDelete = await client.GetFromJsonAsync<FavoritesResponse>("/api/v1/me/favorites");
        Assert.NotNull(afterDelete);
        var remaining = Assert.Single(afterDelete.Items);
        Assert.Equal(database.FenerbahceNeighborhoodId, remaining.TargetId);
        Assert.Equal("Fenerbahçe", remaining.Name);
    }

    [Fact]
    public async Task Registration_does_not_reveal_whether_an_address_exists()
    {
        using var outbox = new TemporaryDirectory();
        using var factory = CreateFactory(database.ConnectionString, outbox.Path);
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        var first = await RegisterAsync(client, email, "Camille", "fr");
        var second = await RegisterAsync(client, email, "Autre nom", "en");

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
    }

    [Fact]
    public async Task Write_without_csrf_token_is_rejected()
    {
        using var outbox = new TemporaryDirectory();
        using var factory = CreateFactory(database.ConnectionString, outbox.Path);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = UniqueEmail(),
            displayName = "Camille",
            password = ValidPassword,
            locale = "fr",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("csrf_failed", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unknown_favorite_target_is_refused()
    {
        using var outbox = new TemporaryDirectory();
        using var factory = CreateFactory(database.ConnectionString, outbox.Path);
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        await RegisterAsync(client, email, "Camille", "fr");
        await ConfirmAsync(client, await ReadLatestConfirmationLinkAsync(outbox.Path));
        await PostAsync(client, "/api/v1/auth/login", new { email, password = ValidPassword });
        await EnsureCsrfTokenAsync(client);

        using var response = await PutAsync(client, "/api/v1/me/favorites/neighborhood/not-a-neighborhood-id");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("favorite_target_unknown", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Five_failed_attempts_lock_the_account()
    {
        using var outbox = new TemporaryDirectory();
        using var factory = CreateFactory(database.ConnectionString, outbox.Path);
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        await RegisterAsync(client, email, "Camille", "fr");
        await ConfirmAsync(client, await ReadLatestConfirmationLinkAsync(outbox.Path));

        for (var attempt = 0; attempt < 4; attempt++)
        {
            using var failed = await PostAsync(client, "/api/v1/auth/login", new
            {
                email,
                password = "wrong-password-42",
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        using var lockingAttempt = await PostAsync(client, "/api/v1/auth/login", new
        {
            email,
            password = "wrong-password-42",
        });
        Assert.Equal((HttpStatusCode)423, lockingAttempt.StatusCode);

        using var locked = await PostAsync(client, "/api/v1/auth/login", new
        {
            email,
            password = ValidPassword,
        });

        Assert.Equal((HttpStatusCode)423, locked.StatusCode);
    }

    [Fact]
    public async Task Administrator_lists_accounts_and_removes_one_without_deleting_its_own()
    {
        using var outbox = new TemporaryDirectory();
        var adminEmail = UniqueEmail("admin");
        var memberEmail = UniqueEmail("member");
        using var factory = CreateFactory(database.ConnectionString, outbox.Path, adminEmail);
        using var adminClient = factory.CreateClient();
        using var memberClient = factory.CreateClient();

        await RegisterAsync(adminClient, adminEmail, "Admin", "en");
        await ConfirmAsync(adminClient, await ReadLatestConfirmationLinkAsync(outbox.Path));
        await RegisterAsync(memberClient, memberEmail, "Member", "fr");
        await ConfirmAsync(memberClient, await ReadLatestConfirmationLinkAsync(outbox.Path));

        using var adminLogin = await PostAsync(adminClient, "/api/v1/auth/login", new
        {
            email = adminEmail,
            password = ValidPassword,
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        await EnsureCsrfTokenAsync(adminClient);
        var adminProfile = await adminClient.GetFromJsonAsync<MeResponse>("/api/v1/me");
        Assert.NotNull(adminProfile);
        Assert.True(adminProfile.IsAdmin);

        using var memberLogin = await PostAsync(memberClient, "/api/v1/auth/login", new
        {
            email = memberEmail,
            password = ValidPassword,
        });
        Assert.Equal(HttpStatusCode.OK, memberLogin.StatusCode);
        var memberProfile = await memberLogin.Content.ReadFromJsonAsync<MeResponse>();
        Assert.NotNull(memberProfile);
        Assert.False(memberProfile.IsAdmin);
        await EnsureCsrfTokenAsync(memberClient);

        using var forbiddenList = await memberClient.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenList.StatusCode);
        using var forbiddenRemoval = await DeleteAsync(memberClient, $"/api/v1/admin/users/{memberProfile.UserId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRemoval.StatusCode);

        using var favorite = await PutAsync(
            memberClient,
            $"/api/v1/me/favorites/neighborhood/{database.CaferagaNeighborhoodId}");
        Assert.Equal(HttpStatusCode.NoContent, favorite.StatusCode);

        var accounts = await adminClient.GetFromJsonAsync<AdminUsersResponse>("/api/v1/admin/users");
        Assert.NotNull(accounts);
        Assert.Contains(accounts.Items, item => item.Email == adminEmail && item.IsAdmin);
        Assert.Contains(accounts.Items, item => item.Email == memberEmail && !item.IsAdmin);

        using var ownRemoval = await DeleteAsync(adminClient, $"/api/v1/admin/users/{adminProfile.UserId}");
        Assert.Equal((HttpStatusCode)409, ownRemoval.StatusCode);
        using var ownRemovalBody = JsonDocument.Parse(await ownRemoval.Content.ReadAsStringAsync());
        Assert.Equal("cannot_delete_self", ownRemovalBody.RootElement.GetProperty("code").GetString());

        using var unknownRemoval = await DeleteAsync(adminClient, $"/api/v1/admin/users/{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.NotFound, unknownRemoval.StatusCode);

        using var removal = await DeleteAsync(adminClient, $"/api/v1/admin/users/{memberProfile.UserId}");
        Assert.Equal(HttpStatusCode.NoContent, removal.StatusCode);

        var afterRemoval = await adminClient.GetFromJsonAsync<AdminUsersResponse>("/api/v1/admin/users");
        Assert.NotNull(afterRemoval);
        Assert.DoesNotContain(afterRemoval.Items, item => item.Email == memberEmail);
        Assert.Contains(afterRemoval.Items, item => item.Email == adminEmail);

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT (SELECT count(*) FROM "AspNetUsers" WHERE "Id" = @userId),
                   (SELECT count(*) FROM "UserProfile" WHERE "UserId" = @userId),
                   (SELECT count(*) FROM "Favorite" WHERE "UserId" = @userId)
            """,
            connection);
        command.Parameters.AddWithValue("userId", memberProfile.UserId);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(0L, reader.GetInt64(0));
        Assert.Equal(0L, reader.GetInt64(1));
        Assert.Equal(0L, reader.GetInt64(2));
    }

    private static WebApplicationFactory<Program> CreateFactory(
        string connectionString,
        string outboxPath,
        string? adminEmails = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder
                .UseSetting("DATABASE_CONNECTION_STRING", connectionString)
                .UseSetting("EMAIL_OUTBOX_PATH", outboxPath)
                .UseSetting("FRONTEND_BASE_URL", "http://localhost:5173");

            if (adminEmails is not null)
            {
                builder.UseSetting("ADMIN_EMAILS", adminEmails);
            }
        });

    private static string UniqueEmail(string prefix = "camille") => $"{prefix}+{Guid.NewGuid():N}@example.test";

    private static async Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string email,
        string displayName,
        string locale)
    {
        await EnsureCsrfTokenAsync(client);
        return await PostAsync(client, "/api/v1/auth/register", new
        {
            email,
            displayName,
            password = ValidPassword,
            locale,
        });
    }

    private static async Task ConfirmAsync(HttpClient client, Uri confirmationLink)
    {
        var query = confirmationLink.Query
            .TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(parts => parts[0], parts => Uri.UnescapeDataString(parts[1]));
        var userId = query["userId"];
        var token = query["token"];

        using var response = await PostAsync(client, "/api/v1/auth/confirm-email", new { userId, token });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<Uri> ReadLatestConfirmationLinkAsync(string outboxPath)
    {
        var latestFile = new DirectoryInfo(outboxPath)
            .GetFiles("*.txt")
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .First();

        var content = await File.ReadAllTextAsync(latestFile.FullName);
        var link = content
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .First(line => line.StartsWith("http", StringComparison.Ordinal));

        return new Uri(link);
    }

    private static async Task EnsureCsrfTokenAsync(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<CsrfResponse>("/api/v1/auth/csrf");
        Assert.NotNull(response);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", response.Token);
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync(path, body);

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string path) =>
        client.PutAsync(path, content: null);

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, string path) =>
        client.DeleteAsync(path);

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"neighbourhood-email-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
