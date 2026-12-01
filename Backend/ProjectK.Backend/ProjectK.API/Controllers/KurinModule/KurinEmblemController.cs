using Microsoft.AspNetCore.Http;
using ProjectK.API.Requests;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.API.Controllers.KurinModule;

/// <summary>
/// A senior kurin's emblem, shown instead of the УПЮ number plate.
/// </summary>
[Route("api/kurin/{kurinKey:guid}/emblem")]
[ApiController]
public class KurinEmblemController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Stores a senior kurin's emblem. Same types and size as a гурток's silhouette; a УПЮ kurin is
    /// refused.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPost]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Update, "route:kurinKey")]
    [RequestSizeLimit(ImageUploadRules.MaxRequestBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(KurinDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> UploadEmblem(Guid kurinKey, [FromForm] UploadImageRequest form, CancellationToken cancellationToken) =>
        this.SendImageAsync(
            form.File,
            (bytes, fileName) => mediator.Send(new UploadKurinEmblemCommand(kurinKey, bytes, fileName), cancellationToken),
            cancellationToken);

    /// <summary>Takes a senior kurin's emblem off.</summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpDelete]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Update, "route:kurinKey")]
    [ProducesResponseType(typeof(KurinDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEmblem(Guid kurinKey, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteKurinEmblemCommand(kurinKey), cancellationToken);
        return response.ToActionResult(this);
    }
}
