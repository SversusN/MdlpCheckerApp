using MdlpCheckerApp.Models;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MdlpCheckerApp.Services;

public class MdlpApiClient
{
    private readonly HttpClient _httpClient;
    private const string Url = "https://mobile.api.crpt.ru/mobile/check";

    public MdlpApiClient()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    /// <summary>
    /// Параллельно проверяет список кодов с ограничением количества одновременных запросов.
    /// Порядок результатов соответствует порядку входных кодов.
    /// </summary>
    public async Task<List<CheckResult>> CheckManyAsync(
        IReadOnlyList<string> codes,
        int maxDegreeOfParallelism,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        if (maxDegreeOfParallelism < 1) maxDegreeOfParallelism = 1;

        var results = new CheckResult?[codes.Count];
        int processed = 0;

        using var semaphore = new SemaphoreSlim(maxDegreeOfParallelism);

        var tasks = codes.Select(async (code, index) =>
        {
            await semaphore.WaitAsync(ct);
            try
            {
                results[index] = await CheckCisAsync(code, ct);
                var done = Interlocked.Increment(ref processed);
                progress?.Report(done);
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        return [.. results.Select(r => r!)];
    }

    public async Task<CheckResult> CheckCisAsync(string cis, CancellationToken ct = default)
    {
        var payload = new { cis = cis, codeType = "datamatrix" };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(Url, payload, ct);
            var rawJson = await response.Content.ReadAsStringAsync(ct);
            var prettyJson = TryPrettify(rawJson);

            if (!response.IsSuccessStatusCode)
            {
                return new CheckResult
                {
                    Cis = cis,
                    Error = $"HTTP {(int)response.StatusCode}: {rawJson.Trim()}",
                    RawJson = prettyJson
                };
            }

            JsonObject? json;
            try
            {
                json = JsonNode.Parse(rawJson)?.AsObject();
            }
            catch
            {
                json = null;
            }

            if (json == null)
            {
                return new CheckResult
                {
                    Cis = cis,
                    Error = "Пустой или некорректный ответ от API",
                    RawJson = prettyJson
                };
            }

            // --- Парсим с fallback'ами под оба формата (drugsData / bioData) ---
            var drugsData = json["drugsData"]?.AsObject();
            var bioData = json["bioData"]?.AsObject();
            var codeResolveData = json["codeResolveData"]?.AsObject();

            // SGTIN
            var sgtin = drugsData?["sgtin"]?.GetValue<string>()
                ?? bioData?["codeData"]?.AsObject()?["sgtin"]?.GetValue<string>()
                ?? bioData?["sgtin"]?.GetValue<string>()
                ?? codeResolveData?["ais"]?.AsObject()?["serial"]?.GetValue<string>()
                ?? "неизвестно";

            // ProductName
            var productName = drugsData?["prodDescLabel"]?.GetValue<string>()
                ?? json["productName"]?.GetValue<string>()
                ?? bioData?["productName"]?.GetValue<string>()
                ?? bioData?["name"]?.GetValue<string>()
                ?? "неизвестно";

            // Status (raw)
            var rawStatus = drugsData?["status"]?.GetValue<string>()
                ?? json["status"]?.GetValue<string>()
                ?? bioData?["status"]?.GetValue<string>()
                ?? "неизвестно";

            // OuterStatus
            var outerStatus = json["outerStatus"]?.GetValue<string>()
                ?? bioData?["status"]?.GetValue<string>()
                ?? "";

            // EmissionType
            int? emissionType = null;
            if (drugsData?["sourceType"] != null && drugsData["sourceType"] is JsonValue jv1 && jv1.TryGetValue<int>(out var et1))
                emissionType = et1;
            else if (bioData != null)
            {
                var etNode = bioData["productProperty"]?.AsObject()?["emissionType"];
                if (etNode is JsonValue jv2 && jv2.TryGetValue<int>(out var et2))
                    emissionType = et2;
            }

            // wrongDocs
            var wrongDocs = json["wrongDocs"]?.GetValue<bool>() ?? false;

            // SalePoint (кратко: название + адрес)
            var salePointName = json["salePointData"]?.AsObject()?["storeName"]?.GetValue<string>() ?? "";
            var salePointAddr = json["salePointData"]?.AsObject()?["address"]?.GetValue<string>() ?? "";
            var salePoint = string.IsNullOrEmpty(salePointName)
                ? ""
                : string.IsNullOrEmpty(salePointAddr) ? salePointName : $"{salePointName} | {salePointAddr}";

            return new CheckResult
            {
                Cis = cis,
                Sgtin = sgtin,
                ProductName = productName,
                RawStatus = rawStatus,
                Status = StatusTranslator.Translate(rawStatus, emissionType),
                OuterStatus = StatusTranslator.Translate(outerStatus),
                WrongDocs = wrongDocs ? "да" : "нет",
                SalePoint = salePoint,
                RawJson = prettyJson
            };
        }
        catch (TaskCanceledException)
        {
            return new CheckResult { Cis = cis, Error = "Таймаут запроса", RawJson = "" };
        }
        catch (Exception ex)
        {
            return new CheckResult { Cis = cis, Error = $"Исключение: {ex.Message}", RawJson = "" };
        }
    }

    private static string TryPrettify(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
        }
        catch
        {
            return json;
        }
    }
}
