using System.Collections.Generic;
using System.Text.Json;

namespace Cinema.Api.Models.Responses;

internal sealed record EventResponse(
    long Version,
    string Type,
    JsonElement Data,
    IReadOnlyDictionary<string, string> Metadata);
