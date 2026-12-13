using DragaliaAPI.Database.Entities.Owned;
using DragaliaAPI.Features.Web.Settings;
using DragaliaAPI.Photon.Shared.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace DragaliaAPI.Features.CoOp;

internal sealed class PhotonStateApi : IPhotonStateApi
{
    public const string ClientName = "PhotonStateManager";
    public const string BetaClientName = "PhotonStateManagerBeta";

    private const string GameListEndpoint = "Get/GameList";
    private const string ByIdEndpoint = "Get/ById";
    private const string ByViewerIdEndpoint = "Get/ByViewerId";
    private const string IsHostEndpoint = "Get/IsHost";

    private readonly IHttpClientFactory httpClientFactory;
    private readonly SettingsService settingsService;

    private readonly Dictionary<long, ApiGame> cachedGames = new();

    private HttpClient? resolvedClient;

    public PhotonStateApi(IHttpClientFactory httpClientFactory, SettingsService settingsService)
    {
        this.httpClientFactory = httpClientFactory;
        this.settingsService = settingsService;
    }

    private async Task<HttpClient> GetClient()
    {
        if (this.resolvedClient is not null)
        {
            return this.resolvedClient;
        }

        PlayerSettings settings = await this.settingsService.GetSettings(CancellationToken.None);

        this.resolvedClient = this.httpClientFactory.CreateClient(
            settings.UseBetaCoOpServer ? BetaClientName : ClientName
        );

        return this.resolvedClient;
    }

    public async Task<IEnumerable<ApiGame>> GetAllGames()
    {
        HttpClient client = await this.GetClient();
        HttpResponseMessage response = await client.GetAsync(
            new Uri(GameListEndpoint, UriKind.Relative)
        );

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<IEnumerable<ApiGame>>()
            ?? Enumerable.Empty<ApiGame>();
    }

    public async Task<IEnumerable<ApiGame>> GetByQuestId(int questId)
    {
        Dictionary<string, string?> queryParams = new() { { nameof(questId), questId.ToString() } };
        Uri requestUri = new(
            QueryHelpers.AddQueryString(GameListEndpoint, queryParams),
            UriKind.Relative
        );

        HttpClient client = await this.GetClient();
        HttpResponseMessage response = await client.GetAsync(requestUri);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<IEnumerable<ApiGame>>()
            ?? Enumerable.Empty<ApiGame>();
    }

    public async Task<ApiGame?> GetGameById(int id)
    {
        Uri endpoint = new($"{ByIdEndpoint}/{id}", UriKind.Relative);

        HttpClient client = await this.GetClient();
        HttpResponseMessage response = await client.GetAsync(endpoint);

        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<ApiGame>();
    }

    public async Task<bool> GetIsHost(long viewerId)
    {
        Uri endpoint = new($"{IsHostEndpoint}/{viewerId}", UriKind.Relative);

        HttpClient client = await this.GetClient();
        HttpResponseMessage response = await client.GetAsync(endpoint);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<bool>();
    }

    public async Task<ApiGame?> GetGameByViewerId(long viewerId)
    {
        if (this.cachedGames.TryGetValue(viewerId, out ApiGame? game))
        {
            return game;
        }

        Uri endpoint = new($"{ByViewerIdEndpoint}/{viewerId}", UriKind.Relative);
        HttpClient client = await this.GetClient();
        HttpResponseMessage response = await client.GetAsync(endpoint);

        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        ApiGame apiGame =
            await response.Content.ReadFromJsonAsync<ApiGame>()
            ?? throw new JsonException("Deserialization failure");

        this.cachedGames[viewerId] = apiGame;

        return apiGame;
    }
}
