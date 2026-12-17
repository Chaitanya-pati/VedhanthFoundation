using Microsoft.Extensions.Configuration;

namespace VedhanthFoundation.Services.Seo;

public static class SeoIndexPolicy
{
    public static bool AllowIndexing(string environmentName, IConfiguration configuration)
    {
        var configured = configuration.GetValue<bool?>("Seo:AllowIndexing");
        return AllowIndexing(
            string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase),
            configured);
    }

    public static bool AllowIndexing(bool isProduction, bool? configuredOverride) =>
        configuredOverride ?? isProduction;

    public static bool IsNoIndexPath(string? path)
    {
        var value = (path ?? string.Empty).Trim();
        if (value.Length > 1) value = value.TrimEnd('/');
        if (value.Length == 0) value = "/";

        if (value.StartsWith("/status/", StringComparison.OrdinalIgnoreCase)) return true;

        return value.Equals("/admin", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/admin/", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("/track", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/track/", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("/home/status", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/home/status/", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("/home/error", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/home/error/", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/request-help/received", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/request-help/thanks", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/volunteer/thanks", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/donate/thanks", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("/health", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("/health/", StringComparison.OrdinalIgnoreCase);
    }
}
