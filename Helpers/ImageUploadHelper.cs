namespace CadenceStore.Helpers;

public static class ImageUploadHelper
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long MaxBytes = 2 * 1024 * 1024;

    // Returns an error message, or null when the file is fine (or no file was chosen).
    public static string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return "Image must be a .jpg, .jpeg, .png, .webp or .gif file.";
        if (file.Length > MaxBytes)
            return "Image must be 2 MB or smaller.";
        return null;
    }

    // Saves to wwwroot/images/<subFolder>/ and returns the web path, or null if no file was chosen.
    public static async Task<string?> SaveAsync(IFormFile? file, IWebHostEnvironment env, string subFolder)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var folder = Path.Combine(env.WebRootPath, "images", subFolder);
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/images/{subFolder}/{fileName}";
    }
}
