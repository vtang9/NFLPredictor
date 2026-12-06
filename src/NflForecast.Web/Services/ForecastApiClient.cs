using System.Net.Http.Json;
using System.Text.Json;
using NflForecast.Contracts;

namespace NflForecast.Web.Services;

public sealed class ForecastApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient dataApi;
    private readonly HttpClient predictionApi;

    public ForecastApiClient(IHttpClientFactory clients)
    {
        dataApi = clients.CreateClient("football-data");
        predictionApi = clients.CreateClient("predictions");
    }

    public Task<IReadOnlyList<TeamDto>> GetTeamsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<TeamDto>>(dataApi, "/api/teams", cancellationToken);

    public Task<IReadOnlyList<GameDto>> GetGamesAsync(int season, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GameDto>>(dataApi, $"/api/games?season={season}", cancellationToken);

    public Task<IReadOnlyList<TeamWeekStatDto>> GetStatsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<TeamWeekStatDto>>(dataApi, "/api/team-stats", cancellationToken);

    public Task<IReadOnlyList<InjuryDto>> GetInjuriesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<InjuryDto>>(dataApi, "/api/injuries", cancellationToken);

    public Task<IReadOnlyList<PredictionDto>> GetPredictionsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PredictionDto>>(predictionApi, "/api/predictions", cancellationToken);

    public Task<T> PostAsync<T>(string path, object payload, CancellationToken cancellationToken = default) =>
        SendAsync<T>(dataApi, new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(payload) }, cancellationToken);

    public Task<PredictionDto> GeneratePredictionAsync(string gameId, CancellationToken cancellationToken = default) =>
        SendAsync<PredictionDto>(predictionApi,
            new HttpRequestMessage(HttpMethod.Post, $"/api/predictions/{Uri.EscapeDataString(gameId)}"),
            cancellationToken);

    private async Task<T> GetAsync<T>(HttpClient client, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        return await SendAsync<T>(client, request, cancellationToken);
    }

    private async Task<T> SendAsync<T>(HttpClient client, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await client.SendAsync(request, cancellationToken))
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var detail = string.IsNullOrWhiteSpace(body) ? response.ReasonPhrase : body;
                throw new HttpRequestException($"Service returned {(int)response.StatusCode}: {detail}", null, response.StatusCode);
            }

            return JsonSerializer.Deserialize<T>(body, JsonOptions)
                ?? throw new InvalidOperationException("The service returned an empty response.");
        }
    }
}
