using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Content;

/// <summary>
/// Development-only sample content. Every record here is a placeholder and is only
/// served when Content:UseDemoContent is enabled outside Production. Nothing in this
/// source may be published as an organisational claim.
/// </summary>
public sealed class DemoContentSource
{
    public OrganizationProfile Organization { get; } = new()
    {
        LegalName = "Vedhanth Janseva Foundation",
        DisplayName = "Vedhanth Janseva Foundation",
        RegistrationNumber = null,
        TaxExemptionReference = null,
        MissionStatement = "To serve elderly persons, children, students and families in need with dignity, care and consistent support.",
        VisionStatement = "A society where every individual has access to basic care, education and a life of dignity.",
        AboutSummary = "Vedhanth Janseva Foundation works alongside communities to provide elderly care, child welfare, education support, healthcare assistance and shelter support.",
        City = "Sample City",
        State = "Sample State",
        Country = "India",
        PrimaryPhone = "+91 00000 00000",
        PublicEmail = "contact@example.org",
        OfficeHours = "Monday to Saturday, 10:00 to 18:00",
        MapEmbedUrl = null,
        LastReviewedAtUtc = null
    };

    public HeroContent Hero { get; } = new()
    {
        Heading = "Every life deserves dignity, care and hope.",
        Subheading = "Serving communities with compassion",
        Description = "We work with elderly persons, children, students and families facing hardship — offering care, education support, healthcare access and a helping hand when it matters most.",
        PrimaryCtaLabel = "Donate Now",
        PrimaryCtaUrl = "/donate",
        SecondaryCtaLabel = "Request Help",
        SecondaryCtaUrl = "/request-help",
        TrustNote = "Registration and tax exemption details are published once verified",
        Status = ContentStatus.Published
    };

    public IReadOnlyList<WelfareService> Services { get; } = new List<WelfareService>
    {
        new()
        {
            Title = "Elderly Care", Slug = "elderly-care", Tagline = "Company, care and dignity in later years",
            Summary = "Support for elderly persons living alone or without family support — daily assistance, companionship and access to medical care.",
            Description = "Our elderly care programme connects isolated seniors with trained caregivers and volunteers. Support includes routine health check-ins, help with daily living, companionship visits and coordination with local medical services. Every case is assessed individually and follows a documented care plan.",
            IconName = "hand-heart", AccentColor = "#153D32", Category = AssistanceCategory.ElderlyCare,
            Status = ContentStatus.Published, DisplayOrder = 1, SeoTitle = "Elderly Care Support"
        },
        new()
        {
            Title = "Child Welfare", Slug = "child-welfare", Tagline = "Safety, nutrition and a protected childhood",
            Summary = "Care and protection support for children in vulnerable situations, including nutrition, school readiness and family support.",
            Description = "We work with families to keep children safe, nourished and in school. The programme covers nutritional support, school enrolment assistance, learning materials and coordination with local authorities where protection concerns arise.",
            IconName = "users", AccentColor = "#C49B59", Category = AssistanceCategory.ChildWelfare,
            Status = ContentStatus.Published, DisplayOrder = 2, SeoTitle = "Child Welfare Programmes"
        },
        new()
        {
            Title = "Student Education", Slug = "student-education", Tagline = "Keeping learning within reach",
            Summary = "Fee assistance, books, uniforms and mentoring for students whose families cannot carry the cost of education.",
            Description = "Education support is provided through verified school referrals. Assistance covers fees, stationery, uniforms and exam costs, with a mentor assigned to each student to track attendance and progress through the academic year.",
            IconName = "graduation-cap", AccentColor = "#2F5F4F", Category = AssistanceCategory.StudentEducation,
            Status = ContentStatus.Published, DisplayOrder = 3, SeoTitle = "Student Education Support"
        },
        new()
        {
            Title = "Healthcare", Slug = "healthcare", Tagline = "Access to treatment without delay",
            Summary = "Assistance with consultations, diagnostics and essential medicines for families facing medical hardship.",
            Description = "Healthcare assistance covers consultations, diagnostics and essential medicines through partner clinics. Requests are reviewed by a coordinator and, where needed, referred to specialists or hospital social-work teams.",
            IconName = "stethoscope", AccentColor = "#8C3B3B", Category = AssistanceCategory.Healthcare,
            Status = ContentStatus.Published, DisplayOrder = 4, SeoTitle = "Healthcare Assistance"
        },
        new()
        {
            Title = "Shelter & Rehabilitation", Slug = "shelter-rehabilitation", Tagline = "A safe place to begin again",
            Summary = "Short-term shelter support and rehabilitation planning for individuals and families without safe housing.",
            Description = "Shelter support is arranged through partner facilities for short stays, alongside a rehabilitation plan covering documentation, livelihood linkage and follow-up visits by a coordinator.",
            IconName = "home", AccentColor = "#3C5A73", Category = AssistanceCategory.ShelterAndRehabilitation,
            Status = ContentStatus.Published, DisplayOrder = 5, SeoTitle = "Shelter and Rehabilitation"
        }
    };

    public IReadOnlyList<ImpactStatistic> Statistics { get; } = new List<ImpactStatistic>
    {
        new() { Label = "Families supported", Value = "Sample", Context = "Verified figures publish once approved", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 1 },
        new() { Label = "Students in school", Value = "Sample", Context = "Verified figures publish once approved", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 2 },
        new() { Label = "Elderly persons assisted", Value = "Sample", Context = "Verified figures publish once approved", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 3 },
        new() { Label = "Volunteers engaged", Value = "Sample", Context = "Verified figures publish once approved", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 4 }
    };

    public IReadOnlyList<Trustee> Trustees { get; } = new List<Trustee>
    {
        new() { FullName = "Trustee name pending approval", Role = "Trustee", Biography = "Profiles are published only after written approval from the foundation.", IsLeadership = true, Status = ContentStatus.Published, DisplayOrder = 1 },
        new() { FullName = "Trustee name pending approval", Role = "Trustee", Biography = "Profiles are published only after written approval from the foundation.", IsLeadership = true, Status = ContentStatus.Published, DisplayOrder = 2 },
        new() { FullName = "Trustee name pending approval", Role = "Trustee", Biography = "Profiles are published only after written approval from the foundation.", IsLeadership = true, Status = ContentStatus.Published, DisplayOrder = 3 }
    };

    public IReadOnlyList<Testimonial> Testimonials { get; } = new List<Testimonial>
    {
        new()
        {
            Quote = "Sample testimonial text used for layout preview only. Real statements are published with the author's written consent.",
            AuthorName = "Sample beneficiary",
            AuthorRole = "Community member",
            Status = ContentStatus.Published,
            DisplayOrder = 1
        }
    };

    public IReadOnlyList<CertificationDocument> Certifications { get; } = new List<CertificationDocument>
    {
        new() { Title = "12A Registration", BadgeLabel = "12A", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 1 },
        new() { Title = "80G Tax Exemption", BadgeLabel = "80G", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 2 },
        new() { Title = "CSR-1 Registration", BadgeLabel = "CSR-1", IsVerified = false, Status = ContentStatus.Published, DisplayOrder = 3 }
    };

    public IReadOnlyList<TransparencyDocument> TransparencyDocuments { get; } = new List<TransparencyDocument>
    {
        new() { Title = "Annual report (awaiting upload)", Category = "Annual report", Summary = "Approved reports are published here with their source documents.", Status = ContentStatus.Published, DisplayOrder = 1 },
        new() { Title = "Audited financial statement (awaiting upload)", Category = "Financials", Summary = "Audited statements appear here once signed by the auditor.", Status = ContentStatus.Published, DisplayOrder = 2 }
    };

    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = new List<FundraisingCampaign>
    {
        new()
        {
            Title = "Sample campaign — winter care kits",
            Slug = "sample-winter-care-kits",
            Tagline = "Layout preview campaign",
            ShortDescription = "A sample campaign used to preview the listing and detail layouts. Replace with an approved campaign before publishing.",
            Story = "This campaign exists only to preview the donation card, progress bar and detail page. Target and raised amounts are illustrative and are not claims about real fundraising.",
            TargetAmount = 500000m,
            RaisedAmount = 185000m,
            DonorCount = 42,
            CampaignState = CampaignStatus.Active,
            Status = ContentStatus.Published,
            Currency = "INR",
            IsUrgent = false
        },
        new()
        {
            Title = "Sample campaign — school supplies",
            Slug = "sample-school-supplies",
            Tagline = "Layout preview campaign",
            ShortDescription = "Second sample campaign for list and empty-state previews.",
            Story = "Illustrative content for design review only.",
            TargetAmount = 250000m,
            RaisedAmount = 250000m,
            DonorCount = 31,
            CampaignState = CampaignStatus.Completed,
            Status = ContentStatus.Published,
            Currency = "INR"
        }
    };

    public IReadOnlyList<WelfareDrive> Drives { get; } = new List<WelfareDrive>
    {
        new()
        {
            Title = "Sample activity — community health camp",
            Slug = "sample-community-health-camp",
            Tagline = "Layout preview activity",
            Summary = "Illustrative activity used to preview the editorial activity layout.",
            Story = "Sample content for design review only. Replace with approved activity records.",
            Location = "Sample location",
            DriveState = DriveStatus.Completed,
            Status = ContentStatus.Published,
            Category = AssistanceCategory.Healthcare
        },
        new()
        {
            Title = "Sample activity — school kit distribution",
            Slug = "sample-school-kit-distribution",
            Tagline = "Layout preview activity",
            Summary = "Illustrative activity used to preview the gallery grid.",
            Story = "Sample content for design review only.",
            Location = "Sample location",
            DriveState = DriveStatus.InProgress,
            Status = ContentStatus.Published,
            Category = AssistanceCategory.StudentEducation
        }
    };
}
