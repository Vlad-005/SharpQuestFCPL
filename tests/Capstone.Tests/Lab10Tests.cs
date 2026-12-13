using System.Net;
using System.Net.Http.Json;
using Capstone.Api.Wiring;
using Capstone.Core.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public sealed class Lab10Tests
{
    private const string ApiKey = "test-api-key";
    private readonly Lab10Wiring _wiring = new();

    [Fact]
    public async Task Public_reads_and_key_protected_changes_work_over_http()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var store = new Inventory();
        store.Add(_wiring.CreateSample(1));
        await using var api = await Start(store);

        var listed = await api.Client.GetAsync(ApiConventions.ItemsRoute, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var listedItems = await listed.Content.ReadFromJsonAsync<List<ItemDTO>>(cancellationToken);
        Assert.NotNull(listedItems);
        Assert.Single(listedItems);

        var added = _wiring.CreateSample(2);
        using var unauthorized = new StringContent(_wiring.CreateMapper().ToJson(added), System.Text.Encoding.UTF8, "application/json");
        var noKey = await api.Client.PostAsync(ApiConventions.ItemsRoute, unauthorized, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, noKey.StatusCode);
        Assert.Null(store.FindById(added.Id));

        using var authorized = new StringContent(_wiring.CreateMapper().ToJson(added), System.Text.Encoding.UTF8, "application/json");
        authorized.Headers.Add(ApiConventions.ApiKeyHeader, ApiKey);
        var created = await api.Client.PostAsync(ApiConventions.ItemsRoute, authorized, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        Assert.NotNull(store.FindById(added.Id));

        var deletedRequest = new HttpRequestMessage(HttpMethod.Delete, $"{ApiConventions.ItemsRoute}/{added.Id}");
        deletedRequest.Headers.Add(ApiConventions.ApiKeyHeader, ApiKey);
        var deleted = await api.Client.SendAsync(deletedRequest, cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(store.FindById(added.Id));
    }

    [Fact]
    public async Task Invalid_json_and_unknown_ids_get_client_error_statuses()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var api = await Start(new Inventory());

        using var invalidJson = new StringContent("{", System.Text.Encoding.UTF8, "application/json");
        invalidJson.Headers.Add(ApiConventions.ApiKeyHeader, ApiKey);
        var badRequest = await api.Client.PostAsync(ApiConventions.ItemsRoute, invalidJson, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, badRequest.StatusCode);

        var missing = await api.Client.GetAsync($"{ApiConventions.ItemsRoute}/does-not-exist", cancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"{ApiConventions.ItemsRoute}/does-not-exist");
        deleteRequest.Headers.Add(ApiConventions.ApiKeyHeader, ApiKey);
        var deleteMissing = await api.Client.SendAsync(deleteRequest, cancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, deleteMissing.StatusCode);
    }

    private async Task<RunningApi> Start(IItemStore store)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing",
            ContentRootPath = Path.GetTempPath()
        });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(
            [new KeyValuePair<string, string?>(ApiConventions.ApiKeySetting, ApiKey)]);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        _wiring.AddServices(builder.Services);
        builder.Services.AddSingleton(store);

        var app = builder.Build();
        _wiring.MapEndpoints(app);
        await app.StartAsync(TestContext.Current.CancellationToken);
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return new RunningApi(app, new HttpClient { BaseAddress = new Uri(address) });
    }

    private sealed class RunningApi(WebApplication app, HttpClient client) : IAsyncDisposable
    {
        public HttpClient Client { get; } = client;

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.DisposeAsync();
        }
    }
}
