using System;
using UnityEngine;

public static class UrlResolver
{
    /// <summary>
    /// Returns an absolute URL. If rawUrl is already absolute, returns it unchanged.
    /// Otherwise combines baseUrl + rawUrl (handling leading slash).
    /// </summary>
    public static string Resolve(string rawUrl, string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            Debug.LogWarning("[UrlResolver] Received empty URL.");
            return null;
        }

        if (Uri.TryCreate(rawUrl, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            return absolute.ToString();
        }

        var effectiveBase = string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost:8000" : baseUrl.TrimEnd('/');
        var path = rawUrl.StartsWith("/") ? rawUrl : "/" + rawUrl;
        return effectiveBase + path;
    }

    public static string AppendCacheBuster(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url;
        var separator = url.Contains("?") ? "&" : "?";
        return url + separator + "t=" + DateTime.UtcNow.Ticks;
    }
}
