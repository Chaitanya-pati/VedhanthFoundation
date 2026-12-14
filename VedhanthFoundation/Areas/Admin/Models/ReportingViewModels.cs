using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Areas.Admin.Models;

public sealed class SelectOption
{
    public SelectOption(string value, string label)
    {
        Value = value;
        Label = label;
    }

    public string Value { get; }
    public string Label { get; }
}

public sealed class ReportPageViewModel
{
    public ReportResult? Result { get; init; }
    public ReportDescriptor? Descriptor { get; init; }
    public AdminScope Scope { get; init; } = AdminScope.None;
    public ReportRange Range { get; init; } = ReportRange.Last30Days;
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public string? Status { get; init; }
    public string? Category { get; init; }
    public string? Search { get; init; }
    public string? Sort { get; init; }
    public bool Descending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public IReadOnlyList<SelectOption> StatusOptions { get; init; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> CategoryOptions { get; init; } = Array.Empty<SelectOption>();
    public bool DataUnavailable { get; init; }
    public string? Error { get; init; }

    public string QueryString(int? page = null, bool? print = false)
    {
        var parts = new List<string>();
        void Add(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) parts.Add($"{key}={Uri.EscapeDataString(value)}");
        }

        Add("range", Range.ToString());
        Add("from", From?.ToString("yyyy-MM-dd"));
        Add("to", To?.ToString("yyyy-MM-dd"));
        Add("status", Status);
        Add("category", Category);
        Add("search", Search);
        Add("sort", Sort);
        Add("desc", Descending ? "true" : "false");
        Add("page", (page ?? Page).ToString());
        Add("pageSize", PageSize.ToString());
        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }
}

public sealed class AuditPageViewModel
{
    public IReadOnlyList<AuditLog> Entries { get; init; } = Array.Empty<AuditLog>();
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
    public int TotalCount { get; init; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public string? Search { get; init; }
    public string? Action { get; init; }
    public string? Outcome { get; init; }
    public string? EntityType { get; init; }
    public string? UserId { get; init; }
    public int? Days { get; init; }
    public string? Sort { get; init; }
    public bool Descending { get; init; } = true;
    public IReadOnlyList<string> EntityTypes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<(string Id, string Name)> Actors { get; init; } = Array.Empty<(string, string)>();
    public bool DataUnavailable { get; init; }
    public AdminScope Scope { get; init; } = AdminScope.None;

    public string QueryString(int? page = null)
    {
        var parts = new List<string>();
        void Add(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) parts.Add($"{key}={Uri.EscapeDataString(value)}");
        }

        Add("search", Search);
        Add("action", Action);
        Add("outcome", Outcome);
        Add("entityType", EntityType);
        Add("userId", UserId);
        Add("days", Days?.ToString());
        Add("sort", Sort);
        Add("desc", Descending ? "true" : "false");
        Add("page", (page ?? Page).ToString());
        Add("pageSize", PageSize.ToString());
        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }
}
