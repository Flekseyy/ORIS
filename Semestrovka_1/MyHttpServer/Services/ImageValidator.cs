using MyHttpServer.Framework.Handlers;
using MyHttpServer.Interfaces;

namespace MyHttpServer.Services;

public sealed class ImageValidator : IImageValidator
{
    private const int MaxSizeBytes = 5 * 1024 * 1024; 
    public string? Validate(UploadedFile? image)
    {
        if (image is null) return null;

        return image.Length switch
        {
            0 => "Файл изображения пустой.",
            > MaxSizeBytes => "Файл слишком большой. Максимум 5 МБ.",
            _ => ImageFormat.DetectMime(image.Content) is null
                ? "Недопустимый формат изображения. Разрешены JPG, PNG, WEBP и AVIF."
                : null
        };
    }
}