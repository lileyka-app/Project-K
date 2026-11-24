namespace ProjectK.Common.Models.KurinModule;

/// <summary>The rendered звіт куреня and the name it is downloaded under.</summary>
public sealed record KurinReportPdfModel(byte[] Content, string FileName);
