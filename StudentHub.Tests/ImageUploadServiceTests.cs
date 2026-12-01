using System.Buffers.Binary;
using System.IO.Compression;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using StudentHub.Services;
using Xunit;

namespace StudentHub.Tests;

public sealed class ImageUploadServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"studenthub-tests-{Guid.NewGuid():N}");
    private readonly ImageUploadService _service;

    public ImageUploadServiceTests()
    {
        Directory.CreateDirectory(_root);
        _service = new ImageUploadService(new TestEnvironment(_root), NullLogger<ImageUploadService>.Instance);
    }

    [Fact]
    public async Task ValidPng_IsStoredWithGuidName()
    {
        var result = await _service.SaveAsync(File(CreatePng(), "avatar.png", "image/png"));
        Assert.True(result.IsSuccess);
        Assert.Matches(@"^/uploads/students/[a-f0-9]{32}\.png$", result.WebPath!);
        Assert.True(System.IO.File.Exists(Path.Combine(_root, result.WebPath!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public async Task OversizedFile_IsRejected()
    {
        var result = await _service.SaveAsync(File(new byte[ImageUploadService.MaximumFileSize + 1], "large.png", "image/png"));
        Assert.False(result.IsSuccess); Assert.Contains("2 МБ", result.Error);
    }

    [Theory]
    [InlineData("avatar.svg", "image/svg+xml")]
    [InlineData("avatar.exe", "application/octet-stream")]
    public async Task ForbiddenExtension_IsRejected(string name, string mime)
    {
        var result = await _service.SaveAsync(File(CreatePng(), name, mime));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task FakePng_IsRejected()
    {
        var result = await _service.SaveAsync(File([137,80,78,71,13,10,26,10,1,2,3,4], "fake.png", "image/png"));
        Assert.False(result.IsSuccess); Assert.Contains("жарамды сурет емес", result.Error);
    }

    [Fact]
    public async Task MimeMismatch_IsRejected()
    {
        var result = await _service.SaveAsync(File(CreatePng(), "avatar.png", "image/jpeg"));
        Assert.False(result.IsSuccess); Assert.Contains("сәйкес емес", result.Error);
    }

    [Fact]
    public async Task Delete_DoesNotAcceptTraversalPath()
    {
        var outside = Path.Combine(_root, "outside.png"); await System.IO.File.WriteAllBytesAsync(outside, [1]);
        await _service.DeleteAsync("/uploads/students/../../outside.png");
        Assert.True(System.IO.File.Exists(outside));
    }

    private static FormFile File(byte[] bytes, string name, string mime)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "ProfileImage", name) { Headers = new HeaderDictionary(), ContentType = mime };
    }

    private static byte[] CreatePng()
    {
        using var output = new MemoryStream(); output.Write([137,80,78,71,13,10,26,10]);
        var header = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0,4), 1); BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4,4), 1); header[8]=8; header[9]=6;
        Chunk(output, "IHDR", header);
        using var compressed = new MemoryStream(); using (var z = new ZLibStream(compressed, CompressionLevel.SmallestSize, true)) z.Write([0, 40, 80, 120, 255]);
        Chunk(output, "IDAT", compressed.ToArray()); Chunk(output, "IEND", []); return output.ToArray();
    }

    private static void Chunk(Stream output, string type, byte[] data)
    {
        Span<byte> number = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(number, data.Length); output.Write(number);
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type); output.Write(typeBytes); output.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc(typeBytes.Concat(data).ToArray())); output.Write(number);
    }
    private static uint Crc(byte[] data) { var crc=0xFFFFFFFFu; foreach(var value in data){crc^=value;for(var i=0;i<8;i++)crc=(crc&1)!=0?(crc>>1)^0xEDB88320u:crc>>1;}return ~crc; }
    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

    private sealed class TestEnvironment(string webRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "StudentHub.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new PhysicalFileProvider(webRoot);
        public string WebRootPath { get; set; } = webRoot;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = webRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(webRoot);
    }
}
