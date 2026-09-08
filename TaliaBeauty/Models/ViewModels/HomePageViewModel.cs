namespace TaliaBeauty.Models.ViewModels;

public sealed class HomePageViewModel
{
    public IReadOnlyList<Service> Services { get; init; } = [];
    public IReadOnlyList<GalleryItem> Gallery { get; init; } = [];
    public IReadOnlyList<Testimonial> Testimonials { get; init; } = [];
}
