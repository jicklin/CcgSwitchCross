using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using CcgSwitchCross.Models;

namespace CcgSwitchCross.Services;

public class ApiService
{
    private readonly HttpClient _httpClient = new();

    public async Task<SpeedTestResult> SpeedTestAsync(ApiConfig config, CancellationToken ct = default)
    {
        var result = new SpeedTestResult { ConfigId = config.Id, Status = SpeedTestStatus.Testing };
        var sw = Stopwatch.StartNew();

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(10));

            var url = NormalizeBaseUrl(config.BaseUrl) + "/v1/models";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);

            using var response = await _httpClient.SendAsync(request, cts.Token);
            sw.Stop();

            if (response.IsSuccessStatusCode)
            {
                result.Status = SpeedTestStatus.Success;
                result.LatencyMs = sw.Elapsed.TotalMilliseconds;
            }
            else
            {
                result.Status = SpeedTestStatus.Failed;
                result.ErrorMessage = $"HTTP {(int)response.StatusCode}";
            }
        }
        catch (OperationCanceledException)
        {
            result.Status = SpeedTestStatus.Timeout;
            result.ErrorMessage = "Timeout";
        }
        catch (Exception ex)
        {
            result.Status = SpeedTestStatus.Failed;
            result.ErrorMessage = ex.Message.Length > 50 ? ex.Message[..50] : ex.Message;
        }

        result.TestedAt = DateTime.UtcNow;
        return result;
    }

    public async Task<List<SpeedTestResult>> SpeedTestAllAsync(IReadOnlyList<ApiConfig> configs, CancellationToken ct = default)
    {
        var tasks = configs.Select(c => SpeedTestAsync(c, ct));
        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    public async Task<List<ModelInfo>> FetchModelsAsync(ApiConfig config, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        var url = NormalizeBaseUrl(config.BaseUrl) + "/v1/models";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);

        using var response = await _httpClient.SendAsync(request, cts.Token);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cts.Token);
        var modelsResponse = JsonSerializer.Deserialize<ModelsResponse>(json);

        if (modelsResponse?.Data == null)
            return new List<ModelInfo>();

        return modelsResponse.Data
            .Select(d => new ModelInfo
            {
                Id = d.Id,
                OwnedBy = d.OwnedBy,
                Created = d.Created.HasValue
                    ? DateTimeOffset.FromUnixTimeSeconds(d.Created.Value).UtcDateTime
                    : null
            })
            .OrderBy(m => m.Id)
            .ToList();
    }

    private static string NormalizeBaseUrl(string url)
    {
        var u = url.Trim();
        while (u.EndsWith('/'))
            u = u[..^1];
        if (u.EndsWith("/v1"))
            u = u[..^3];
        return u;
    }
}
