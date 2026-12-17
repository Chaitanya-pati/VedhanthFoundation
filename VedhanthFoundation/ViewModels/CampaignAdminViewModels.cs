using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class CampaignFormViewModel
{
    public CampaignInput Campaign { get; set; } = Empty();

    public static CampaignInput Empty() => new(
        Title: string.Empty,
        Slug: null,
        Tagline: null,
        ShortDescription: null,
        Story: null,
        TargetAmount: 0,
        RaisedAmount: 0,
        StartsAtUtc: null,
        EndsAtUtc: null,
        IsUrgent: false,
        DonationsEnabled: true,
        CampaignState: VedhanthFoundation.Models.Enums.CampaignStatus.Draft,
        Status: VedhanthFoundation.Models.Enums.ContentStatus.Draft,
        IsFeatured: false,
        DisplayOrder: 0,
        ShowOnWebsite: true,
        CoverMediaId: null,
        CoverImageAlt: null,
        SeoTitle: null,
        SeoDescription: null,
        CoverImage: null);

    public static CampaignFormViewModel From(FundraisingCampaign c) => new()
    {
        Campaign = new CampaignInput(
            c.Title,
            c.Slug,
            c.Tagline,
            c.ShortDescription,
            c.Story,
            c.TargetAmount,
            c.RaisedAmount,
            c.StartsAtUtc,
            c.EndsAtUtc,
            c.IsUrgent,
            c.DonationsEnabled,
            c.CampaignState,
            c.Status,
            c.IsFeatured,
            c.DisplayOrder,
            c.ShowOnWebsite,
            c.CoverMediaId,
            c.CoverMedia?.AltText,
            c.SeoTitle,
            c.SeoDescription,
            null)
    };
}
