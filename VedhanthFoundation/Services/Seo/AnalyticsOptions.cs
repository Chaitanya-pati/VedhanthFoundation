namespace VedhanthFoundation.Services.Seo;

public sealed class AnalyticsOptions
{
    public const string SectionName = "Analytics";

    public bool Enabled { get; set; }
    public string? Ga4MeasurementId { get; set; }
    public string? GtmContainerId { get; set; }
    public bool RequireConsent { get; set; }
    public bool TrackOutboundLinks { get; set; } = true;
}
