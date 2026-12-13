using System.Text;
using Capstone.Core.Models;
using Capstone.Core.Wiring;
using Microsoft.AspNetCore.Routing;
using SharpQuest.Contracts;

namespace Capstone.Api.Wiring;

public sealed class Lab10Wiring : ILab10Wiring
{
    private readonly Lab02Wiring _lab02 = new();
    private readonly Lab04Wiring _lab04 = new();

    public IItemStore CreateStore() => _lab02.CreateStore();
    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);
    public IItemMapper CreateMapper() => _lab02.CreateMapper();
    public IReadOnlyList<Type> KindTypes => _lab04.KindTypes;
    public IItem CreateOfKind(int kindIndex, int seed) => _lab04.CreateOfKind(kindIndex, seed);

    public void AddServices(IServiceCollection services)
        => services.AddSingleton<IItemStore>(_ => _lab02.CreateStore());

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiConventions.ItemsRoute, (IItemStore store) =>
            Results.Json(store.All().Select(ToDto).ToList(), contentType: "application/json"));

        endpoints.MapGet($"{ApiConventions.ItemsRoute}/{{id}}",
            (string id, IItemStore store) =>
            {
                var item = store.FindById(id);
                return item is null
                    ? Results.NotFound()
                    : Results.Json(ToDto(item), contentType: "application/json");
            });

        endpoints.MapPost(ApiConventions.ItemsRoute, async (HttpRequest request, IItemStore store, IConfiguration config) =>
        {
            if (!HasValidKey(request, config))
                return Results.Unauthorized();

            if (!request.HasJsonContentType())
                return Results.BadRequest();

            string json;
            try
            {
                using var reader = new StreamReader(request.Body, Encoding.UTF8);
                json = await reader.ReadToEndAsync();
            }
            catch
            {
                return Results.BadRequest();
            }

            var item = _lab02.CreateMapper().FromJson(json);
            if (item is null)
                return Results.BadRequest();
            if (store.FindById(item.Id) is not null)
                return Results.Conflict();

            try
            {
                store.Add(item);
            }
            catch (ArgumentException)
            {
                return Results.Conflict();
            }

            var location = $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(item.Id)}";
            return Results.Created(location, ToDto(item));
        });

        endpoints.MapDelete($"{ApiConventions.ItemsRoute}/{{id}}",
            (string id, IItemStore store, HttpRequest request, IConfiguration config) =>
            {
                if (!HasValidKey(request, config))
                    return Results.Unauthorized();

                return store.Remove(id) ? Results.NoContent() : Results.NotFound();
            });
    }

    private static bool HasValidKey(HttpRequest request, IConfiguration config)
    {
        var expected = config[ApiConventions.ApiKeySetting];
        if (string.IsNullOrWhiteSpace(expected))
            return false;

        return request.Headers.TryGetValue(ApiConventions.ApiKeyHeader, out var supplied)
            && supplied.Count == 1
            && string.Equals(supplied[0], expected, StringComparison.Ordinal);
    }

    private static ItemDTO ToDto(IItem item)
    {
        var inventoryItem = (Item)item;
        return new ItemDTO
        {
            Id = inventoryItem.Id,
            DisplayName = inventoryItem.DisplayName,
            Category = inventoryItem.Category,
            RequiredLevel = inventoryItem.RequiredLevel
        };
    }
}
