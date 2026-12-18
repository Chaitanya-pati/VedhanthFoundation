namespace VedhanthFoundation.ViewModels;

public sealed record GallerySlide(string Url, string Alt, string? Caption);

public sealed class GalleryCarouselViewModel
{
    public string Label { get; init; } = "Photo gallery";

    public IReadOnlyList<GallerySlide> Slides { get; init; } = Array.Empty<GallerySlide>();
}
