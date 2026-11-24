using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectK.API.Extensions;
using ProjectK.API.Filters;
using ProjectK.API.Requests;
using ProjectK.API.Security;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.KurinModule.Requests;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.API.Controllers.KurinModule;

/// <summary>
/// Groups within a kurin, and the mentors assigned to them.
/// </summary>
[Route("api/group")]
[ApiController]
public class GroupController : ControllerBase
{
    private readonly IMediator _mediator;

    public GroupController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Returns one group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("{groupKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Read, "route:groupKey")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByKey(Guid groupKey)
    {
        var request = new GetGroupByKeyQuery(groupKey);
        var response = await _mediator.Send(request);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Answers whether a group exists, without returning it.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("exists/{groupKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Read, "route:groupKey")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Exists(Guid groupKey)
    {
        var request = new ExistsGroupByKeyQuery(groupKey);
        var response = await _mediator.Send(request);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Lists the groups of one kurin.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("~/api/kurin/{kurinKey:guid}/groups")]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Read, "route:kurinKey")]
    [ProducesResponseType(typeof(IEnumerable<GroupDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(Guid kurinKey)
    {
        var request = new GetGroupsQuery(kurinKey);
        var response = await _mediator.Send(request);
        return response.ToActionResult(this);
    }

    /// <summary>Old address of <see cref="GetAll"/>, kept for PWAs still on the previous build; drop in 1.5.</summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("groups")]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Read, "query:kurinKey")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public Task<IActionResult> GetAllByQuery([FromQuery] Guid kurinKey) => GetAll(kurinKey);

    /// <summary>
    /// Creates a group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPost]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Create, "arg:request.KurinKey")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest request)
    {
        var command = new UpsertGroupCommand(request.Name, request.KurinKey, request.Description);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Rewrites a group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPut("{groupKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Update, "route:groupKey")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(Guid groupKey, [FromBody] UpdateGroupRequest request)
    {
        var command = new UpsertGroupCommand(groupKey, request.Name, request.Description);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// The group's probe edition for its own page: the editions the catalogue offers the kurin's край,
    /// and this group with where each youth stands.
    /// </summary>
    /// <remarks>
    /// The same shape as <c>GET api/kurin/{kurinKey}/probe-editions</c>, held to whoever may switch the
    /// group, since the youths' standings are progress data.
    /// </remarks>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("{groupKey:guid}/probe-editions")]
    [ResourceAuthorize(ResourceType.GroupProbeEdition, ResourceAction.Update, "route:groupKey")]
    [ProducesResponseType(typeof(KurinProbeEditionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProbeEditions(Guid groupKey, CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new GetGroupProbeEditionsQuery(groupKey), cancellationToken);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Moves the group to another edition of the probe programme.
    /// </summary>
    /// <remarks>
    /// Never refused for who is in the group: a probe under way stays in its edition. Only an
    /// edition the catalogue offers the kurin's край is accepted (400 <c>ProbeEditionNotOffered</c>).
    /// </remarks>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPut("{groupKey:guid}/probe-edition")]
    [ResourceAuthorize(ResourceType.GroupProbeEdition, ResourceAction.Update, "route:groupKey")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetProbeEdition(Guid groupKey, [FromBody] SetGroupProbeEditionRequest request)
    {
        var response = await _mediator.Send(new SetGroupProbeEditionCommand(groupKey, request.Edition));
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Stores the group's silhouette image.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPost("{groupKey:guid}/silhouette")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Update, "route:groupKey")]
    [RequestSizeLimit(ImageUploadRules.MaxRequestBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> UploadSilhouette(Guid groupKey, [FromForm] UploadImageRequest form, CancellationToken cancellationToken) =>
        this.SendImageAsync(
            form.File,
            (bytes, fileName) => _mediator.Send(new UploadGroupSilhouetteCommand(groupKey, bytes, fileName), cancellationToken),
            cancellationToken);

    /// <summary>
    /// Removes the group's silhouette image.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpDelete("{groupKey:guid}/silhouette")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Update, "route:groupKey")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSilhouette(Guid groupKey, CancellationToken cancellationToken)
    {
        var command = new DeleteGroupSilhouetteCommand(groupKey);
        var response = await _mediator.Send(command, cancellationToken);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Dissolves a group. Its people stay in the kurin without a гурток; the гурток, its провід and
    /// that провід's history stay in the kurin's archive.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpDelete("{groupKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Delete, "route:groupKey")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(Guid groupKey)
    {
        var command = new DeleteGroupCommand(groupKey);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Lists the mentors assigned to a group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("{groupKey:guid}/mentors")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Read, "route:groupKey")]
    [ProducesResponseType(typeof(IEnumerable<MemberLookupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMentors(Guid groupKey)
    {
        var query = new GetGroupMentorsQuery(groupKey);
        var response = await _mediator.Send(query);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Lists mentor assignments across the whole kurin.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpGet("~/api/kurin/{kurinKey:guid}/mentor-assignments")]
    // Old address, kept for PWAs still on the previous build; drop in 1.5.
    [HttpGet("groups/{kurinKey:guid}/mentor-assignments")]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Read, "route:kurinKey")]
    [ProducesResponseType(typeof(IEnumerable<MentorAssignmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetKurinMentorAssignments(Guid kurinKey)
    {
        var query = new GetKurinMentorAssignmentsQuery(kurinKey);
        var response = await _mediator.Send(query);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Assigns a mentor to a group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpPost("{groupKey:guid}/mentors/{mentorUserKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Manage, "route:groupKey")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignMentor(Guid groupKey, Guid mentorUserKey)
    {
        var command = new AssignMentorCommand(mentorUserKey, groupKey);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Removes a mentor's assignment to a group.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [HttpDelete("{groupKey:guid}/mentors/{mentorUserKey:guid}")]
    [ResourceAuthorize(ResourceType.Group, ResourceAction.Manage, "route:groupKey")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeMentor(Guid groupKey, Guid mentorUserKey)
    {
        var command = new RevokeMentorCommand(mentorUserKey, groupKey);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Lists the members eligible to be assigned as mentors.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireKurinManagement)]
    [HttpGet("~/api/kurin/{kurinKey:guid}/mentor-candidates")]
    // Old address, kept for PWAs still on the previous build; drop in 1.5.
    [HttpGet("~/api/member/members/mentor-candidates/{kurinKey:guid}")]
    [ResourceAuthorize(ResourceType.Kurin, ResourceAction.Read, "route:kurinKey")]
    [ProducesResponseType(typeof(IEnumerable<MemberLookupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetKurinMentorCandidates(Guid kurinKey)
    {
        var request = new GetKurinMentorCandidatesQuery(kurinKey);
        var response = await _mediator.Send(request);
        return response.ToActionResult(this);
    }
}
