using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.Common.Models.Shared;

public sealed record BlobUploadContextModel(
    string Folder,
    BlobUploadProcessingMode ProcessingMode,
    string ContentType)
{
    public static BlobUploadContextModel MemberPhoto { get; } =
        new(BlobUploadFolderRules.MemberPhotos, BlobUploadProcessingMode.CompressToJpeg, "image/jpeg");

    public static BlobUploadContextModel GroupSilhouette { get; } =
        new(BlobUploadFolderRules.GroupSilhouettes, BlobUploadProcessingMode.EncodeAsPng, "image/png");

    /// <summary>A senior kurin's emblem: kept as PNG like a silhouette, so its transparency survives.</summary>
    public static BlobUploadContextModel KurinEmblem { get; } =
        new(BlobUploadFolderRules.KurinEmblems, BlobUploadProcessingMode.EncodeAsPng, "image/png");

    /// <summary>A picture inside a third-probe project. Resized like a photo: it is read on a phone.</summary>
    public static BlobUploadContextModel ProbeProjectImage { get; } =
        new(BlobUploadFolderRules.ProbeProjectImages, BlobUploadProcessingMode.CompressToJpeg, "image/jpeg");

    /// <summary>The посвідка of a third-prober's camp as a photo or scan.</summary>
    public static BlobUploadContextModel ThirdProbeCertificateImage { get; } =
        new(BlobUploadFolderRules.ThirdProbeCertificates, BlobUploadProcessingMode.CompressToJpeg, "image/jpeg");

    /// <summary>The same посвідка as a PDF.</summary>
    public static BlobUploadContextModel ThirdProbeCertificatePdf { get; } =
        new(BlobUploadFolderRules.ThirdProbeCertificates, BlobUploadProcessingMode.KeepPdf, "application/pdf");

    /// <summary>
    /// A screenshot attached to a problem report. Re-encoded like everything else, so nothing but
    /// a decoded image is stored; never resized, a screenshot is read for detail.
    /// </summary>
    public static BlobUploadContextModel FeedbackScreenshot { get; } =
        new(BlobUploadFolderRules.FeedbackScreenshots, BlobUploadProcessingMode.EncodeAsPng, "image/png");
}
