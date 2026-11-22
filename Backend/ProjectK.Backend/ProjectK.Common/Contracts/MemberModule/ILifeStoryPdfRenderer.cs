using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Contracts.MemberModule;

/// <summary>Draws a person's life story as a PDF; the library lives in the infrastructure, as for the kurin's report.</summary>
public interface ILifeStoryPdfRenderer
{
    /// <summary>The PDF bytes; the time it was made is printed in <paramref name="timeZoneId"/>, or UTC.</summary>
    byte[] Render(LifeStoryDataModel story, string? timeZoneId = null);
}
