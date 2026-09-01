using Microsoft.Extensions.Logging;
using PhysicianNotes.Application.UseCases.GeneratePhysicianNote;
using PhysicianNotes.Domain.Clinical;
using PhysicianNotes.Domain.Recording;
using System.Text.Json;

namespace PhysicianNotes.Infrastructure.Clinical;

public sealed class Icd10CodeLookup(
    HttpClient httpClient, ILogger<Icd10CodeLookup> logger) : IIcd10CodeLookup
{
    private readonly HttpClient _httpClient = httpClient;
    private const int TotalIndex = 0;
    private const int CodesIndex = 1;
    private const int DisplayStringsIndex = 3;

    private const int NameFieldIndex = 1;

    public async Task<List<Icd10Code>?> GetIcd10CodeAsync(
        RecordingId recordingId, List<string> clinicalDescriptions, CancellationToken ct)
    {
        var results = new Dictionary<string, Icd10Code>();

        foreach (var description in clinicalDescriptions)
        {
            if (string.IsNullOrWhiteSpace(description))
                continue;

            var query =
                $"search?terms={Uri.EscapeDataString(description)}&sf=code,name&df=code,name&maxList=1";

            using var response = await _httpClient.GetAsync(query);

            if (!response.IsSuccessStatusCode)
                continue;

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);

            var root = document.RootElement;
            var total = root[TotalIndex].GetInt32();

            if (total == 0)
            {
                logger.LogInformation(
                    "RecordingId: {RecordingId} No ICD-10 code matched for description {Description}",
                    recordingId, description);
                continue;
            }

            var code = root[CodesIndex][0].GetString();
            var name = root[DisplayStringsIndex][0][NameFieldIndex].GetString();

            if (code is null || results.ContainsKey(code))
                continue;

            logger.LogInformation(
                "RecordingId: {RecordingId} ICD-10 code {Icd10Code} matched for description {Description}",
                recordingId, code, description);

            results[code] = new Icd10Code
            {
                Code = code,
                Description = name ?? description
            };
        }

        return results.Count > 0 ? results.Values.ToList() : null;
    }
}