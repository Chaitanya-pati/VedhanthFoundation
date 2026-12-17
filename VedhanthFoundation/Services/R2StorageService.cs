using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace VedhanthFoundation.Services;

/// <summary>
/// Settings for the Cloudflare R2 object storage. Values come from configuration
/// (appsettings.json "R2" section or environment variables like R2__AccessKeyId).
/// </summary>
public sealed class R2Options
{
    public const string SectionName = "R2";

    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    /// <summary>Cloudflare account id. Used to derive the endpoint when Endpoint is empty.</summary>
    public string AccountId { get; set; } = string.Empty;
    /// <summary>S3 endpoint, e.g. https://&lt;accountid&gt;.r2.cloudflarestorage.com. Derived from AccountId when empty.</summary>
    public string Endpoint { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;
    /// <summary>Folder inside the bucket where uploaded objects are stored (e.g. "website"). Empty stores at the bucket root.</summary>
    public string Folder { get; set; } = "uploads";
    /// <summary>Optional public base URL override (custom domain or the bucket's r2.dev URL). When empty it is derived from Endpoint as "Endpoint/Bucket".</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AccessKeyId)
        && !string.IsNullOrWhiteSpace(SecretAccessKey)
        && !string.IsNullOrWhiteSpace(Bucket)
        && (!string.IsNullOrWhiteSpace(Endpoint) || !string.IsNullOrWhiteSpace(AccountId));

    /// <summary>
    /// True when the resolved base URL is a public host (r2.dev URL or custom domain) the
    /// browser can load directly. The S3 API host (*.r2.cloudflarestorage.com) is always
    /// private, so those URLs are served through the app's /media proxy instead.
    /// </summary>
    public bool HasPublicHost
    {
        get
        {
            var baseUrl = ResolvePublicBaseUrl();
            if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)) return false;
            return !uri.Host.EndsWith(".r2.cloudflarestorage.com", StringComparison.OrdinalIgnoreCase);
        }
    }

    public string ServiceEndpoint => string.IsNullOrWhiteSpace(Endpoint)
        ? $"https://{AccountId.Trim()}.r2.cloudflarestorage.com"
        : Endpoint.Trim().TrimEnd('/');

    public string NormalizedBucket => Bucket.Trim().Trim('/');

    public string NormalizedFolder => (Folder ?? string.Empty).Trim().Trim('/');

    /// <summary>The configured endpoint with any duplicate trailing "/bucket" removed.</summary>
    public string EndpointBase
    {
        get
        {
            var endpoint = ServiceEndpoint;
            var bucket = NormalizedBucket;
            if (bucket.Length > 0 && endpoint.EndsWith("/" + bucket, StringComparison.OrdinalIgnoreCase))
                endpoint = endpoint[..^(bucket.Length + 1)].TrimEnd('/');
            return endpoint;
        }
    }

    /// <summary>
    /// Public base URL objects are served from. Uses PublicBaseUrl when set, otherwise derives it
    /// from Endpoint as "Endpoint/Bucket" (a public host such as r2.dev or a custom domain is used
    /// as-is because it already points at the bucket).
    /// </summary>
    public string? ResolvePublicBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(PublicBaseUrl)) return PublicBaseUrl.Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(Bucket) || string.IsNullOrWhiteSpace(ServiceEndpoint)) return null;
        var endpoint = ServiceEndpoint;
        var bucket = NormalizedBucket;
        if (endpoint.EndsWith("/" + bucket, StringComparison.OrdinalIgnoreCase)) return endpoint;
        if (endpoint.Contains(".r2.cloudflarestorage.com", StringComparison.OrdinalIgnoreCase))
            return $"{endpoint}/{bucket}";
        return endpoint;
    }
}

/// <summary>
/// Uploads and deletes objects in a Cloudflare R2 bucket through its S3-compatible API,
/// signing requests with AWS Signature Version 4 (region "auto", service "s3").
/// Deliberately dependency-free: R2 needs nothing beyond plain HTTP + SigV4.
/// </summary>
public sealed record R2ObjectResult(byte[] Content, string ContentType);

public interface IR2StorageService
{
    bool IsConfigured { get; }
    /// <summary>Public URL of an object when a public base URL is configured, else null.</summary>
    string? PublicUrl(string key);
    /// <summary>Object key inside the bucket with the configured folder prefix applied.</summary>
    string BuildObjectKey(string relativeKey);
    Task<bool> PutObjectAsync(string key, byte[] content, string contentType, CancellationToken ct = default);
    Task<bool> DeleteObjectAsync(string key, CancellationToken ct = default);
    /// <summary>Reads an object through the signed S3 API. Returns null when the object is missing.</summary>
    Task<R2ObjectResult?> GetObjectAsync(string key, CancellationToken ct = default);
}

public sealed class R2StorageService : IR2StorageService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly R2Options _options;
    private readonly ILogger<R2StorageService> _logger;

    public R2StorageService(Microsoft.Extensions.Options.IOptions<R2Options> options, ILogger<R2StorageService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => _options.IsConfigured;

    public string? PublicUrl(string key)
    {
        var baseUrl = _options.ResolvePublicBaseUrl();
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key)) return null;
        return $"{baseUrl}/{NormalizeRelativeKey(key)}";
    }

    public string BuildObjectKey(string relativeKey)
    {
        var key = NormalizeRelativeKey(relativeKey);
        var folder = _options.NormalizedFolder;
        if (folder.Length == 0) return key;
        if (key.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)) return key;
        return $"{folder}/{key}";
    }

    /// <summary>Normalizes a relative key: no leading slash, no legacy "wwwroot/" segment, no duplicate slashes.</summary>
    public static string NormalizeRelativeKey(string? relativeKey)
    {
        var key = (relativeKey ?? string.Empty).Replace('\\', '/').Trim();
        while (key.StartsWith('/')) key = key[1..];
        if (key.StartsWith("wwwroot/", StringComparison.OrdinalIgnoreCase))
            key = key["wwwroot/".Length..];
        while (key.Contains("//")) key = key.Replace("//", "/");
        return key;
    }

    public async Task<bool> PutObjectAsync(string key, byte[] content, string contentType, CancellationToken ct = default)
    {
        if (!IsConfigured) return false;
        return await SendAsync(HttpMethod.Put, key, content, contentType, ct).ConfigureAwait(false);
    }

    public async Task<bool> DeleteObjectAsync(string key, CancellationToken ct = default)
    {
        if (!IsConfigured) return false;
        return await SendAsync(HttpMethod.Delete, key, Array.Empty<byte>(), null, ct).ConfigureAwait(false);
    }

    private async Task<bool> SendAsync(HttpMethod method, string key, byte[] content, string? contentType, CancellationToken ct)
    {
        try
        {
            using var request = BuildSignedRequest(method, key, content, contentType);
            using var response = await Http.SendAsync(request, ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode) return true;

            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            _logger.LogWarning("R2 {Method} {Key} failed with {Status}: {Body}", method.Method, key, (int)response.StatusCode, Summarize(body));
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "R2 {Method} {Key} threw an exception.", method.Method, key);
            return false;
        }
    }

    public async Task<R2ObjectResult?> GetObjectAsync(string key, CancellationToken ct = default)
    {
        if (!IsConfigured) return null;
        try
        {
            using var request = BuildSignedRequest(HttpMethod.Get, key, Array.Empty<byte>(), null);
            using var response = await Http.SendAsync(request, ct).ConfigureAwait(false);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                _logger.LogWarning("R2 GET {Key} failed with {Status}: {Body}", key, (int)response.StatusCode, Summarize(body));
                return null;
            }
            var bytes = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            return new R2ObjectResult(bytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "R2 GET {Key} threw an exception.", key);
            return null;
        }
    }

    private HttpRequestMessage BuildSignedRequest(HttpMethod method, string key, byte[] content, string? contentType)
    {
        var endpoint = new Uri(_options.EndpointBase);
        var canonicalUri = CanonicalUri(endpoint.AbsolutePath, _options.Bucket, key);
        var url = new Uri($"{endpoint.Scheme}://{endpoint.Host}{(endpoint.Port is 80 or 443 ? string.Empty : $":{endpoint.Port}")}{canonicalUri}");

        var now = DateTime.UtcNow;
        var amzDate = now.ToString("yyyyMMdd'T'HHmmss'Z'");
        var dateStamp = now.ToString("yyyyMMdd");
        var payloadHash = Sha256Hex(content);

        var host = endpoint.Authority;
        var signedHeaders = "host;x-amz-content-sha256;x-amz-date";
        var canonicalHeaders =
            $"host:{host}\n" +
            $"x-amz-content-sha256:{payloadHash}\n" +
            $"x-amz-date:{amzDate}\n";

        var canonicalRequest = string.Join("\n",
            method.Method,
            canonicalUri,
            string.Empty,
            canonicalHeaders,
            signedHeaders,
            payloadHash);

        var scope = $"{dateStamp}/auto/s3/aws4_request";
        var stringToSign = string.Join("\n",
            "AWS4-HMAC-SHA256",
            amzDate,
            scope,
            Sha256Hex(Encoding.UTF8.GetBytes(canonicalRequest)));

        var signingKey = Hmac(Hmac(Hmac(Hmac(Encoding.UTF8.GetBytes($"AWS4{_options.SecretAccessKey}"), dateStamp), "auto"), "s3"), "aws4_request");
        var signature = ToHex(Hmac(signingKey, stringToSign));

        var request = new HttpRequestMessage(method, url);
        request.Headers.Host = host;
        request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
        request.Headers.TryAddWithoutValidation("Authorization",
            $"AWS4-HMAC-SHA256 Credential={_options.AccessKeyId}/{scope}, SignedHeaders={signedHeaders}, Signature={signature}");
        if (contentType is not null)
            request.Content = new ByteArrayContent(content) { Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType) } };
        else if (content.Length > 0)
            request.Content = new ByteArrayContent(content);
        return request;
    }

    private static string CanonicalUri(string endpointPath, string bucket, string key)
    {
        var raw = $"{endpointPath.TrimEnd('/')}/{bucket.Trim('/')}/{key.Trim('/')}";
        var encoded = string.Join("/", raw.Split('/').Select(Uri.EscapeDataString));
        return encoded.Length == 0 ? "/" : encoded.StartsWith('/') ? encoded : "/" + encoded;
    }

    private static string Summarize(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return string.Empty;
        try
        {
            var doc = XDocument.Parse(body);
            return doc.Root?.Value ?? body;
        }
        catch
        {
            return body.Length <= 300 ? body : body[..300];
        }
    }

    private static string Sha256Hex(byte[] data)
    {
        var hash = SHA256.HashData(data);
        return ToHex(hash);
    }

    private static byte[] Hmac(byte[] key, string value) =>
        new HMACSHA256(key).ComputeHash(Encoding.UTF8.GetBytes(value));

    private static string ToHex(byte[] data) => Convert.ToHexString(data).ToLowerInvariant();
}
