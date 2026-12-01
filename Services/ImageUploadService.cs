using System.Buffers.Binary;
using System.IO.Compression;

namespace StudentHub.Services;

public sealed class ImageUploadService(IWebHostEnvironment environment, ILogger<ImageUploadService> logger)
    : IImageUploadService
{
    public const long MaximumFileSize = 2 * 1024 * 1024;
    private const int MaximumDimension = 8000;
    private const long MaximumPixels = 40_000_000;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };
    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png" };
    private readonly string _uploadRoot = Path.GetFullPath(Path.Combine(environment.WebRootPath, "uploads", "students"));

    public async Task<ImageUploadResult> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
            return ImageUploadResult.Failure("Бос файлды жүктеуге болмайды.");
        if (file.Length > MaximumFileSize)
            return ImageUploadResult.Failure("Суреттің өлшемі 2 МБ-тан аспауы керек.");

        var suppliedExtension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!AllowedExtensions.Contains(suppliedExtension))
            return ImageUploadResult.Failure("Тек JPEG және PNG форматындағы суреттерге рұқсат етіледі.");
        if (!AllowedMimeTypes.Contains(file.ContentType))
            return ImageUploadResult.Failure("Файлдың MIME түрі JPEG немесе PNG болуы керек.");

        byte[] bytes;
        await using (var input = file.OpenReadStream())
        using (var buffer = new MemoryStream())
        {
            await input.CopyToAsync(buffer, cancellationToken);
            if (buffer.Length > MaximumFileSize)
                return ImageUploadResult.Failure("Суреттің өлшемі 2 МБ-тан аспауы керек.");
            bytes = buffer.ToArray();
        }

        var image = Inspect(bytes);
        if (image is null)
            return ImageUploadResult.Failure("Таңдалған файл жарамды сурет емес.");

        var expectedMime = image.Value.Extension == ".png" ? "image/png" : "image/jpeg";
        var suppliedIsJpeg = suppliedExtension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || suppliedExtension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);
        var actualIsJpeg = image.Value.Extension == ".jpg";
        if (!file.ContentType.Equals(expectedMime, StringComparison.OrdinalIgnoreCase) || suppliedIsJpeg != actualIsJpeg)
            return ImageUploadResult.Failure("Файл кеңейтімі, MIME түрі және нақты форматы сәйкес емес.");
        if (image.Value.Width <= 0 || image.Value.Height <= 0 || image.Value.Width > MaximumDimension || image.Value.Height > MaximumDimension ||
            (long)image.Value.Width * image.Value.Height > MaximumPixels)
            return ImageUploadResult.Failure("Суреттің пиксель өлшемі рұқсат етілген шектен үлкен.");

        Directory.CreateDirectory(_uploadRoot);
        var fileName = $"{Guid.NewGuid():N}{image.Value.Extension}";
        var destination = Path.Combine(_uploadRoot, fileName);
        await File.WriteAllBytesAsync(destination, bytes, cancellationToken);
        return ImageUploadResult.Success($"/uploads/students/{fileName}");
    }

    public Task DeleteAsync(string? webPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(webPath)) return Task.CompletedTask;
        var fileName = Path.GetFileName(webPath);
        if (!string.Equals(webPath.Replace('\\', '/'), $"/uploads/students/{fileName}", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(fileName))
        {
            logger.LogWarning("Қауіпсіз емес сурет жолын жою әрекеті тоқтатылды: {Path}", webPath);
            return Task.CompletedTask;
        }

        var candidate = Path.GetFullPath(Path.Combine(_uploadRoot, fileName));
        if (!candidate.StartsWith(_uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;
        if (File.Exists(candidate)) File.Delete(candidate);
        return Task.CompletedTask;
    }

    private static (string Extension, int Width, int Height)? Inspect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(PngSignature)) return InspectPng(bytes);
        return InspectJpeg(bytes);
    }

    private static (string Extension, int Width, int Height)? InspectPng(ReadOnlySpan<byte> bytes)
    {
        var offset = 8;
        var width = 0; var height = 0; var colorType = -1;
        var sawHeader = false; var sawData = false; var sawEnd = false;
        using var compressed = new MemoryStream();
        while (offset + 12 <= bytes.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(bytes[offset..(offset + 4)]);
            if (length < 0 || offset + 12L + length > bytes.Length) return null;
            var type = bytes[(offset + 4)..(offset + 8)];
            var data = bytes[(offset + 8)..(offset + 8 + length)];
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(bytes[(offset + 8 + length)..(offset + 12 + length)]);
            if (Crc32(type, data) != expectedCrc) return null;
            if (type.SequenceEqual("IHDR"u8))
            {
                if (sawHeader || offset != 8 || length != 13) return null;
                width = BinaryPrimitives.ReadInt32BigEndian(data[..4]); height = BinaryPrimitives.ReadInt32BigEndian(data[4..8]);
                if (data[8] != 8 || data[10] != 0 || data[11] != 0 || data[12] != 0) return null;
                colorType = data[9]; sawHeader = true;
            }
            else if (type.SequenceEqual("IDAT"u8)) { if (!sawHeader || sawEnd) return null; compressed.Write(data); sawData = true; }
            else if (type.SequenceEqual("IEND"u8)) { if (length != 0) return null; sawEnd = true; offset += 12; break; }
            offset += 12 + length;
        }
        if (!sawHeader || !sawData || !sawEnd || offset != bytes.Length || width <= 0 || height <= 0) return null;
        var channels = colorType switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
        if (channels == 0 || width > MaximumDimension || height > MaximumDimension || (long)width * height > MaximumPixels) return null;
        var expectedLength = ((long)width * channels + 1) * height;
        if (expectedLength > int.MaxValue) return null;
        try
        {
            compressed.Position = 0;
            using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
            var buffer = new byte[8192]; long decoded = 0; int read;
            while ((read = zlib.Read(buffer)) > 0) { decoded += read; if (decoded > expectedLength) return null; }
            if (decoded != expectedLength) return null;
        }
        catch (InvalidDataException) { return null; }
        return (".png", width, height);
    }

    private static (string Extension, int Width, int Height)? InspectJpeg(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 16 || bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[^2] != 0xFF || bytes[^1] != 0xD9) return null;
        var offset = 2;
        var width = 0; var height = 0; var sawStartOfScan = false;
        while (offset + 4 <= bytes.Length)
        {
            if (bytes[offset] != 0xFF) { offset++; continue; }
            while (offset < bytes.Length && bytes[offset] == 0xFF) offset++;
            if (offset >= bytes.Length) break;
            var marker = bytes[offset++];
            if (marker is 0xD8 or 0xD9 || marker is >= 0xD0 and <= 0xD7) continue;
            if (offset + 2 > bytes.Length) break;
            var length = BinaryPrimitives.ReadUInt16BigEndian(bytes[offset..(offset + 2)]);
            if (length < 2 || offset + length > bytes.Length) return null;
            if (marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF)
            {
                if (length < 7) return null;
                height = BinaryPrimitives.ReadUInt16BigEndian(bytes[(offset + 3)..(offset + 5)]);
                width = BinaryPrimitives.ReadUInt16BigEndian(bytes[(offset + 5)..(offset + 7)]);
            }
            if (marker == 0xDA) { sawStartOfScan = true; break; }
            offset += length;
        }
        return sawStartOfScan && width > 0 && height > 0 && bytes.Length - offset > 8 ? (".jpg", width, height) : null;
    }

    private static uint Crc32(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in first) crc = UpdateCrc(crc, value);
        foreach (var value in second) crc = UpdateCrc(crc, value);
        return ~crc;
    }

    private static uint UpdateCrc(uint crc, byte value)
    {
        crc ^= value;
        for (var bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        return crc;
    }
}
