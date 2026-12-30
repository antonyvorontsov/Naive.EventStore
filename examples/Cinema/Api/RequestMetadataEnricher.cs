using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Naive.EventStore;

namespace Cinema.Api;

public sealed class RequestMetadataEnricher(IHttpContextAccessor accessor) : IMetadataEnricher
{
    public const string CountryHeader = "X-User-Country";

    public void Enrich(IDictionary<string, string> metadata)
    {
        var context = accessor.HttpContext ?? throw new InvalidOperationException("Expected an HTTP request.");
        if (context.Request.Headers.TryGetValue(CountryHeader, out var country))
        {
            metadata["country"] = country.ToString();
        }

        metadata["correlation_id"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    }
}
