using System.Diagnostics;

namespace Vpr.Desktop;

internal static class TaskImageLoader
{
    public static Image? TryLoad(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;

        var candidates = GetCandidates(imagePath.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in candidates)
        {
            if (!File.Exists(candidate))
                continue;

            try
            {
                using var stream = new FileStream(candidate, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var source = Image.FromStream(stream);
                return new Bitmap(source);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException)
            {
                Debug.WriteLine($"Не удалось загрузить изображение '{candidate}': {ex}");
            }
        }

        Debug.WriteLine($"Файл изображения задания не найден: '{imagePath}'.");
        return null;
    }

    private static IEnumerable<string> GetCandidates(string imagePath)
    {
        if (Path.IsPathRooted(imagePath))
            yield return imagePath;

        var roots = new[]
        {
            AppDomain.CurrentDomain.BaseDirectory,
            Application.StartupPath,
            Directory.GetCurrentDirectory()
        };
        var subdirectories = new[]
        {
            string.Empty,
            "picters",
            "Images",
            Path.Combine("Assets", "Images"),
            Path.Combine("Vpr.Data", "Images")
        };

        foreach (var root in roots)
        {
            foreach (var subdirectory in subdirectories)
                yield return Path.Combine(root, subdirectory, imagePath);

            var fileName = Path.GetFileName(imagePath);
            if (!string.IsNullOrEmpty(fileName))
                yield return Path.Combine(root, "Images", fileName);
        }
    }
}
