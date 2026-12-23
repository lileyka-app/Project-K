using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace ProjectK.Infrastructure.Integrations.Blobs;

/// <summary>
/// What an upload becomes before it is stored: a picture decoded within bounds and written again as the
/// scenario wants it (JPEG or PNG), or a PDF let in by its signature. Nothing but what this returns is
/// ever written to the container.
/// </summary>
internal sealed partial class PhotoEncodingService(ILogger? logger = null)
{
    private readonly ILogger _logger = logger ?? NullLogger.Instance;

    /// <summary>
    /// Decodes only what <c>ImageUploadRules</c> accepts. The format is told by the bytes, not the
    /// declared content type, so with the default configuration a TIFF sent as image/png reached the
    /// TIFF decoder; metadata (EXIF, ICC) is never used here, and its parsers are where the open
    /// ImageSharp 3.x advisories sit. Later releases fix them, but from 3.2 on they build only with a paid
    /// Six Labors licence key, so the package stays on 3.1.12 and the advisories are suppressed in the project file.
    /// </summary>
    private static readonly DecoderOptions PhotoDecoding = new()
    {
        Configuration = new Configuration(new PngConfigurationModule(), new JpegConfigurationModule(), new WebpConfigurationModule()),
        SkipMetadata = true
    };

    /// <summary>
    /// The most pixels a picture may have before it is decoded. Size on the wire says little: a
    /// 1 MB PNG of 16k×16k flat colour decodes to a gigabyte. 40 MP is a 48 MP phone photo's
    /// binned output with room to spare, about 160 MB once decoded.
    /// </summary>
    internal const long MaxDecodedPixels = 40_000_000;

    internal async Task<PreparedBlobUploadModel> PrepareUploadAsync(
        Stream photoStream,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        return uploadContext.ProcessingMode switch
        {
            BlobUploadProcessingMode.CompressToJpeg => await PrepareJpegUploadAsync(photoStream, fileName, uploadContext, cancellationToken).ConfigureAwait(false),
            BlobUploadProcessingMode.EncodeAsPng => await PreparePngUploadAsync(photoStream, fileName, uploadContext, cancellationToken).ConfigureAwait(false),
            BlobUploadProcessingMode.KeepPdf => await PreparePdfUploadAsync(photoStream, uploadContext, cancellationToken).ConfigureAwait(false),
            _ => throw new ArgumentOutOfRangeException(nameof(uploadContext), uploadContext.ProcessingMode, "Unsupported blob upload processing mode.")
        };
    }

    internal async Task<PreparedBlobUploadModel> PrepareUploadAsync(
        byte[] photoBytes,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        await using var ms = new MemoryStream(photoBytes, writable: false);
        return await PrepareUploadAsync(ms, fileName, uploadContext, cancellationToken).ConfigureAwait(false);
    }

    internal async Task<(byte[] ProcessedBytes, string FinalExtension)> CompressImageAsync(byte[] photoBytes, string fileName, CancellationToken cancellationToken)
    {
        await using var ms = new MemoryStream(photoBytes, writable: false);
        var upload = await PrepareJpegUploadAsync(ms, fileName, BlobUploadContextModel.MemberPhoto, cancellationToken)
            .ConfigureAwait(false);

        return (upload.ProcessedBytes, upload.FinalExtension);
    }

    private async Task<PreparedBlobUploadModel> PrepareJpegUploadAsync(
        Stream photoStream,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        try
        {
            using var image = await LoadBoundedAsync(photoStream, cancellationToken).ConfigureAwait(false);

            // Resize if too large (max 1920x1920)
            const int MaxDimension = 1920;
            if (image.Width > MaxDimension || image.Height > MaxDimension)
            {
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Mode = ResizeMode.Max,
                    Size = new Size(MaxDimension, MaxDimension)
                }));
            }

            // Compress and convert to JPEG to ensure small size (Quality 75 is a good balance)
            using var msCompressed = new MemoryStream();
            var encoder = new JpegEncoder { Quality = 75 };
            await image.SaveAsync(msCompressed, encoder, cancellationToken).ConfigureAwait(false);

            byte[] processedBytes = msCompressed.ToArray();

            LogImageCompressedToBytes(_logger, fileName, processedBytes.Length);

            return new PreparedBlobUploadModel(processedBytes, ".jpg", uploadContext.ContentType); // Force extension to jpg since we encoded as jpeg
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Nothing but a decoded image is ever written. A file that failed to decode used to be
            // stored under its own extension and content type — while the container was public, an
            // .html or .svg upload became a page served from the storage domain.
            LogUploadedFileIsNotADecodable(_logger, ex, fileName);
            throw new InvalidOperationException("Uploaded file is not a valid image.", ex);
        }
    }

    /// <summary>Reads the header first and decodes only a picture within <see cref="MaxDecodedPixels"/>.</summary>
    internal static async Task<Image> LoadBoundedAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (!stream.CanSeek)
        {
            var buffered = new MemoryStream();
            await stream.CopyToAsync(buffered, cancellationToken).ConfigureAwait(false);
            buffered.Position = 0;
            stream = buffered;
        }

        var start = stream.Position;
        var info = await Image.IdentifyAsync(PhotoDecoding, stream, cancellationToken).ConfigureAwait(false);
        if ((long)info.Width * info.Height > MaxDecodedPixels)
        {
            throw new InvalidOperationException($"The picture has more than {MaxDecodedPixels} pixels.");
        }

        stream.Position = start;
        return await Image.LoadAsync(PhotoDecoding, stream, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// A PDF is not decoded like a picture, so it is let in only by its signature: a file that does
    /// not start with %PDF- is refused, whatever its name or declared type. That is a check of the
    /// first five bytes, not of the document, so the blob is stored as a download.
    /// </summary>
    private static async Task<PreparedBlobUploadModel> PreparePdfUploadAsync(
        Stream stream,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
        var bytes = ms.ToArray();
        if (!IsPdf(bytes))
        {
            throw new InvalidOperationException("Uploaded file is not a PDF.");
        }

        return new PreparedBlobUploadModel(bytes, ".pdf", uploadContext.ContentType);
    }

    internal static bool IsPdf(ReadOnlySpan<byte> bytes) =>
        bytes.Length > 5 && bytes[..5].SequenceEqual("%PDF-"u8);

    private async Task<PreparedBlobUploadModel> PreparePngUploadAsync(
        Stream photoStream,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        try
        {
            using var image = await LoadBoundedAsync(photoStream, cancellationToken).ConfigureAwait(false);
            using var msPng = new MemoryStream();
            await image.SaveAsync(msPng, new PngEncoder(), cancellationToken).ConfigureAwait(false);

            var processedBytes = msPng.ToArray();
            LogImageEncodedAsPNG(_logger, fileName, processedBytes.Length);

            return new PreparedBlobUploadModel(processedBytes, ".png", uploadContext.ContentType);
        }
        catch (Exception ex)
        {
            LogFailedToEncodeImageAsPNG(_logger, ex, fileName);
            throw new InvalidOperationException("Uploaded file is not a valid image.", ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Image {FileName} compressed to {CompressedSize} bytes")]
    private static partial void LogImageCompressedToBytes(ILogger logger, string fileName, int compressedSize);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Uploaded file {FileName} is not a decodable image.")]
    private static partial void LogUploadedFileIsNotADecodable(ILogger logger, Exception exception, string fileName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Image {FileName} encoded as PNG: {ProcessedSize} bytes")]
    private static partial void LogImageEncodedAsPNG(ILogger logger, string fileName, int processedSize);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to encode image {FileName} as PNG.")]
    private static partial void LogFailedToEncodeImageAsPNG(ILogger logger, Exception exception, string fileName);
}
