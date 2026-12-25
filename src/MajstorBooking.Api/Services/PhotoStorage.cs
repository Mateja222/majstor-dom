using MajstorBooking.Api.Common;

namespace MajstorBooking.Api.Services;

/// <summary>Čuva slike na disku. Naziv fajla je uvek nasumičan, a vrsta se određuje po sadržaju.</summary>
public class PhotoStorage
{
    public const string UrlPrefix = "/uploads/";
    public const long MaxRequestBytes = MaxFileBytes + 100_000;
    private const long MaxFileBytes = 8 * 1024 * 1024;

    /// <summary>Slike koje vide svi: profil i radovi majstora.</summary>
    public string Root { get; }
    /// <summary>Slike uz zahteve. Nisu dostupne direktnim linkom, nego samo kroz API učesnicima zahteva.</summary>
    public string PrivateRoot { get; }

    public PhotoStorage(IConfiguration config, IWebHostEnvironment env)
    {
        Root = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["UploadsPath"] ?? "uploads"));
        PrivateRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["PrivateUploadsPath"] ?? "uploads-private"));
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(PrivateRoot);
    }

    public async Task<string> SaveAsync(IFormFile file, bool isPrivate = false)
    {
        if (file.Length > MaxFileBytes)
            throw AppException.BadRequest("Slika može imati najviše 8 MB.");

        await using var input = file.OpenReadStream();
        var header = new byte[12];
        var read = await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        var extension = DetectExtension(header.AsSpan(0, read))
            ?? throw AppException.BadRequest("Fajl mora biti slika u formatu JPG, PNG ili WebP.");

        input.Position = 0;
        var name = $"{Guid.NewGuid():N}{extension}";
        await using var output = File.Create(Path.Combine(isPrivate ? PrivateRoot : Root, name));
        await input.CopyToAsync(output);
        return name;
    }

    public void Delete(string? name, bool isPrivate = false)
    {
        if (name is not null) File.Delete(Path.Combine(isPrivate ? PrivateRoot : Root, name));
    }

    public static string ContentType(string name) => Path.GetExtension(name) switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg"
    };

    private static string? DetectExtension(ReadOnlySpan<byte> h)
    {
        if (h.StartsWith((byte[])[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (h.StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (h.Length >= 12 && h.StartsWith("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
