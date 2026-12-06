namespace final_project.Services
{
    public interface IImageSanitizer
    {
        Task<ImageSanitizationResult> SanitizeAsync(
            Stream source,
            long declaredLength,
            CancellationToken cancellationToken = default);
    }
}
