using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace VedhanthFoundation.Services.Seo;

public static class SeoViewDataExtensions
{
    public static void AddStructuredData(this ViewDataDictionary viewData, string json)
    {
        if (viewData["StructuredData"] is not List<string> blocks)
        {
            blocks = new List<string>();
            viewData["StructuredData"] = blocks;
        }

        blocks.Add(json);
    }

    public static void AddBreadcrumbs(this ViewDataDictionary viewData, ISiteSeoService seo,
        params SeoBreadcrumb[] breadcrumbs) => viewData.AddStructuredData(seo.BreadcrumbJsonLd(breadcrumbs));
}
