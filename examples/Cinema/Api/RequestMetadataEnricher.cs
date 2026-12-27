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
        metadata["country"] = context.Request.Headers[CountryHeader].ToString().ToUpperInvariant();
        metadata["correlation_id"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    }
}
