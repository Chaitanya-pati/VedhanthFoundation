using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class CmsItemForm
{
    public Guid Id { get; set; }
    public bool ShowOnWebsite { get; set; }
    public int DisplayOrder { get; set; }

    public CmsItemInput ToInput() => new(Id, ShowOnWebsite, DisplayOrder);
}

public class CmsViewModel
{
    public CmsOverview Overview { get; set; } = new(Array.Empty<CmsItemRow>(), Array.Empty<CmsItemRow>());
    public bool CanEdit { get; set; }
}

public class CmsSectionModel
{
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EditBase { get; set; } = string.Empty;
    public string PublicBase { get; set; } = string.Empty;
    public string EmptyText { get; set; } = string.Empty;
    public IReadOnlyList<CmsItemRow> Items { get; set; } = Array.Empty<CmsItemRow>();
    public bool CanEdit { get; set; }
}
