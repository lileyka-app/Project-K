using Microsoft.Extensions.Logging;
using Moq;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.Shared;
using ProjectK.Infrastructure.Integrations.Blobs;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace ProjectK.Infrastructure.Tests.Integrations.Blobs;

public class AzureBlobPhotoServiceTests
{
    private readonly AzureBlobPhotoService _service;
    private readonly Mock<ILogger<AzureBlobPhotoService>> _loggerMock;

    public AzureBlobPhotoServiceTests()
    {
        _loggerMock = new Mock<ILogger<AzureBlobPhotoService>>();

        // Provide a dummy connection string to satisfy the constructor
        var options = new BlobStorageOptions
        {
            ConnectionString = "DefaultEndpointsProtocol=https;AccountName=dummy;AccountKey=dummykey;EndpointSuffix=core.windows.net",
            ContainerName = "test-photos"
        };

        _service = new AzureBlobPhotoService(options, Mock.Of<IBlobReadLinkService>(), _loggerMock.Object);
    }

    [Fact]
    public async Task CompressImageAsync_ShouldResizeAndCompressLargeImage()
    {
        // Arrange
        // Generate a large 3000x3000 image
        using var rawImage = new Image<Rgba32>(3000, 3000);

        // Fill with some data to ensure it has a measurable size
        var rnd = new Random(42);
        rawImage.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                Span<Rgba32> pixelRow = accessor.GetRowSpan(y);
                for (int x = 0; x < pixelRow.Length; x++)
                {
                    pixelRow[x] = new Rgba32((byte)rnd.Next(255), (byte)rnd.Next(255), (byte)rnd.Next(255));
                }
            }
        });

        using var msOriginal = new MemoryStream();
        await rawImage.SaveAsJpegAsync(msOriginal, new JpegEncoder { Quality = 100 });
        byte[] originalBytes = msOriginal.ToArray();

        // Act
        var result = await new PhotoEncodingService().CompressImageAsync(originalBytes, "test.png", CancellationToken.None);

        // Assert
        Assert.Equal(".jpg", result.FinalExtension);
        Assert.True(result.ProcessedBytes.Length < originalBytes.Length, "The compressed image should be smaller than the original uncompressed image.");

        // Verify the dimensions were resized to max 1920x1920
        using var processedImage = Image.Load(result.ProcessedBytes);
        Assert.True(processedImage.Width <= 1920);
        Assert.True(processedImage.Height <= 1920);
    }

    [Fact]
    public async Task CompressImageAsync_ShouldRefuse_WhenFileIsNotAnImage()
    {
        // A file that does not decode used to be stored as it came, under its own extension and
        // content type — while the container was public, the storage domain served whatever was uploaded.
        byte[] invalidImageBytes = new byte[] { 0x01, 0x02, 0x03, 0x04 }; // Invalid image header
        string fileName = "document.pdf";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new PhotoEncodingService().CompressImageAsync(invalidImageBytes, fileName, CancellationToken.None));
    }

    [Fact]
    public async Task CompressImageAsync_ShouldRefuse_ATiffSentAsAPhoto()
    {
        // Only PNG, JPEG and WebP are decoded: the TIFF decoder is where ImageSharp 3.x advisories sit,
        // and the declared content type is no guard, since the format is told by the bytes.
        using var image = new Image<Rgba32>(4, 4);
        using var tiff = new MemoryStream();
        await image.SaveAsync(tiff, new SixLabors.ImageSharp.Formats.Tiff.TiffEncoder());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new PhotoEncodingService().CompressImageAsync(tiff.ToArray(), "photo.png", CancellationToken.None));
    }

    [Fact]
    public async Task CompressImageAsync_ShouldMaintainSizeIfAlreadySmall()
    {
        // Arrange
        // Generate a small 100x100 image
        using var rawImage = new Image<Rgba32>(100, 100);
        using var msOriginal = new MemoryStream();
        await rawImage.SaveAsJpegAsync(msOriginal, new JpegEncoder { Quality = 75 });
        byte[] originalBytes = msOriginal.ToArray();

        // Act
        var result = await new PhotoEncodingService().CompressImageAsync(originalBytes, "small.jpg", CancellationToken.None);

        // Assert
        Assert.Equal(".jpg", result.FinalExtension);

        // Verify dimensions remained the same
        using var processedImage = Image.Load(result.ProcessedBytes);
        Assert.Equal(100, processedImage.Width);
        Assert.Equal(100, processedImage.Height);
    }

    [Fact]
    public async Task PrepareUploadAsync_ShouldKeepMemberPhotosAsJpeg()
    {
        // Arrange
        using var rawImage = new Image<Rgba32>(120, 80);
        using var msOriginal = new MemoryStream();
        await rawImage.SaveAsPngAsync(msOriginal, new PngEncoder());
        var originalBytes = msOriginal.ToArray();

        // Act
        var result = await new PhotoEncodingService().PrepareUploadAsync(
            originalBytes,
            "avatar.png",
            BlobUploadContextModel.MemberPhoto,
            CancellationToken.None);

        // Assert
        Assert.Equal(".jpg", result.FinalExtension);
        Assert.Equal("image/jpeg", result.ContentType);
        using var processedImage = Image.Load(result.ProcessedBytes);
        Assert.Equal(120, processedImage.Width);
        Assert.Equal(80, processedImage.Height);
    }

    [Fact]
    public async Task PrepareUploadAsync_ShouldEncodeGroupSilhouetteAsPng()
    {
        // Arrange
        using var rawImage = new Image<Rgba32>(64, 64);
        rawImage[0, 0] = new Rgba32(255, 0, 0, 0);
        using var msOriginal = new MemoryStream();
        await rawImage.SaveAsJpegAsync(msOriginal, new JpegEncoder { Quality = 90 });
        var originalBytes = msOriginal.ToArray();

        // Act
        var result = await new PhotoEncodingService().PrepareUploadAsync(
            originalBytes,
            "silhouette.jpg",
            BlobUploadContextModel.GroupSilhouette,
            CancellationToken.None);

        // Assert
        Assert.Equal(".png", result.FinalExtension);
        Assert.Equal("image/png", result.ContentType);
        using var processedImage = Image.Load(result.ProcessedBytes);
        Assert.Equal(64, processedImage.Width);
        Assert.Equal(64, processedImage.Height);
    }

    [Fact]
    public void BuildBlobName_ShouldUseScenarioFolderAndDate()
    {
        // Arrange
        var utcNow = new DateTime(2026, 5, 27, 10, 30, 0, DateTimeKind.Utc);

        // Act
        var memberBlobName = AzureBlobPhotoService.BuildBlobName(BlobUploadContextModel.MemberPhoto, ".jpg", utcNow);
        var silhouetteBlobName = AzureBlobPhotoService.BuildBlobName(BlobUploadContextModel.GroupSilhouette, ".png", utcNow);

        // Assert
        Assert.Matches(@"^member-photos/2026/05/27/[a-f0-9]{32}\.jpg$", memberBlobName);
        Assert.Matches(@"^group-silhouettes/2026/05/27/[a-f0-9]{32}\.png$", silhouetteBlobName);
    }

    [Fact]
    public async Task PrepareUploadAsync_ShouldRejectInvalidGroupSilhouetteImage()
    {
        // Arrange
        byte[] invalidImageBytes = new byte[] { 0x01, 0x02, 0x03, 0x04 };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => new PhotoEncodingService().PrepareUploadAsync(
                invalidImageBytes,
                "broken.webp",
                BlobUploadContextModel.GroupSilhouette,
                CancellationToken.None));
    }

    [Fact]
    public async Task LoadBoundedAsync_ShouldRefuse_APictureWithTooManyPixels_BeforeDecodingIt()
    {
        await using var stream = new MemoryStream(PngHeader(20_000, 20_000));

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
            () => PhotoEncodingService.LoadBoundedAsync(stream, CancellationToken.None));

        Assert.Contains("pixels", refusal.Message);
    }

    [Fact]
    public async Task LoadBoundedAsync_ShouldDecode_APictureWithinTheLimit()
    {
        using var source = new Image<Rgba32>(40, 30);
        await using var stream = new MemoryStream();
        await source.SaveAsPngAsync(stream);
        stream.Position = 0;

        using var image = await PhotoEncodingService.LoadBoundedAsync(stream, CancellationToken.None);

        Assert.Equal((40, 30), (image.Width, image.Height));
    }

    /// <summary>A PNG signature, IHDR and IEND: enough for the header to be read, nothing to decode.</summary>
    private static byte[] PngHeader(int width, int height)
    {
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var ihdr = new byte[13];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr, width);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), height);
        ihdr[8] = 8;
        Chunk(png, "IHDR", ihdr);
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream png, string type, byte[] data)
    {
        var length = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        png.Write(length);
        var body = new byte[4 + data.Length];
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(body, 0);
        data.CopyTo(body, 4);
        png.Write(body);
        var crc = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(body));
        png.Write(crc);
    }

    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
