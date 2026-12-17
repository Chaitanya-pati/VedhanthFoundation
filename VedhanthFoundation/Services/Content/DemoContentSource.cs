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
        AddressLine1 = "Plot No. 15 & 16, RS No. 61, Shahu Nagar Last Bus Stop",
        AddressLine2 = "Shri Ram Colony, Kangrali BK",
        City = "Belagavi",
        State = "Karnataka",
        PostalCode = "590010",
        Country = "India",
        PrimaryPhone = "+91-9724805192",
        PublicEmail = "contact@vedhanthfoundation.org",
        OfficeHours = "Monday–Sunday, 7:00 AM – 11:00 PM",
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

    public IReadOnlyList<ImpactStatistic> Statistics { get; } = new List<ImpactStatistic>();

    public IReadOnlyList<Trustee> Trustees { get; } = new List<Trustee>();

    public IReadOnlyList<Testimonial> Testimonials { get; } = new List<Testimonial>();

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

    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = new List<FundraisingCampaign>();

    public IReadOnlyList<WelfareDrive> Drives { get; } = new List<WelfareDrive>();
}
