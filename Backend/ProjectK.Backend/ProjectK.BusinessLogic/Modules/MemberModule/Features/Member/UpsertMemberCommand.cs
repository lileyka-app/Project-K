using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Events.MemberModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.Shared;
using MemberEntity = ProjectK.Common.Entities.MemberModule.Member;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

public sealed class UpsertMemberCommand : IRequest<ServiceResult<MemberDto>>, IParentContactsModel
{
    public Guid MemberKey { get; set; }
    public Guid? UserKey { get; set; }
    public Guid? KurinKey { get; set; }
    public Guid? GroupKey { get; set; }
    public bool CreateUserAccount { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? School { get; set; }
    public string? MotherFirstName { get; set; }
    public string? MotherLastName { get; set; }
    public string? MotherPhone { get; set; }
    public string? FatherFirstName { get; set; }
    public string? FatherLastName { get; set; }
    public string? FatherPhone { get; set; }
    public ICollection<PlastLevelHistoryDto> PlastLevelHistories { get; set; } = [];

    /// <inheritdoc cref="UpsertMemberProfileCommand.IsPlastunka"/>
    public bool? IsPlastunka { get; set; }

    /// <inheritdoc cref="UpsertMemberProfileCommand.CardExtras"/>
    public IDictionary<string, string>? CardExtras { get; set; }

    /// <inheritdoc cref="UpsertMemberProfileCommand.ApplyCardFields"/>
    public bool ApplyCardFields { get; set; }
    public bool RemoveProfilePhoto { get; set; }
    public Stream? BlobContent { get; set; }
    public string? BlobFileName { get; set; }
    public string? BlobContentType { get; set; }
}

/// <summary>
/// The one multipart form the UI submits reaches three separate use cases — the profile, the
/// photo and the account. This handler only decides the order and reports the outcome; every
/// rule about a member's data lives in the use case that owns it.
/// </summary>
internal sealed class UpsertMemberCommandHandler(
    IMediator mediator,
    IUnitOfWork unitOfWork,
    IBlobReadLinkService links,
    IIdentityModule accountProvisioning,
    ICurrentUserContext currentUserContext,
    IDomainEventPublisher events,
    IKurinModule kurinModule)
    : IRequestHandler<UpsertMemberCommand, ServiceResult<MemberDto>>
{
    private readonly IKurinModule _kurin = kurinModule;

    public async Task<ServiceResult<MemberDto>> Handle(
        UpsertMemberCommand request,
        CancellationToken cancellationToken)
    {
        var accountLink = await unitOfWork.Members.GetAccountLinkAsync(request.MemberKey, cancellationToken);

        // Only leadership hands out accounts, and never twice. Both are settled before anything
        // is written: a member created here and then refused an account would be a half-result
        // nobody asked for.
        var provisionAccount = request.CreateUserAccount
            && (accountLink is null || currentUserContext.IsLeadership());

        if (provisionAccount)
        {
            if (accountLink?.UserKey is not null)
            {
                return ServiceResult.Conflict(MemberErrors.AccountAlreadyLinked, "This member already has an account.");
            }

            var availability = await accountProvisioning.CheckAvailabilityAsync(request.Email, cancellationToken);
            if (availability != AccountAvailability.Available)
            {
                return ServiceResult.Conflict(MemberErrors.AccountEmailTaken, "This email is already used by another account or registration.");
            }
        }

        var profile = await mediator.Send(request.ToProfileCommand(), cancellationToken);
        if (profile.Type != ResultType.Success || profile.Data is null)
        {
            return Propagate(profile);
        }

        if (request.BlobContent is not null || request.RemoveProfilePhoto)
        {
            var photo = await mediator.Send(
                new SetMemberPhotoCommand(
                    profile.Data.MemberKey,
                    request.BlobContent,
                    request.BlobFileName,
                    request.RemoveProfilePhoto),
                cancellationToken);

            if (photo.Type != ResultType.Success)
            {
                return Propagate(photo);
            }
        }

        bool? invitationSent = null;

        if (profile.Data.AccountEmailToFollow)
        {
            var moved = await mediator.Send(
                new MoveMemberAccountEmailCommand(profile.Data.MemberKey),
                cancellationToken);

            // The profile is already written; a letter that did not go is reported, not failed on.
            if (moved.ErrorCode == MemberErrors.InvitationNotSent)
            {
                invitationSent = false;
            }
            else if (moved.Type != ResultType.Success)
            {
                return Propagate(moved);
            }
        }

        if (provisionAccount)
        {
            var account = await mediator.Send(
                new ProvisionMemberAccountCommand(profile.Data.MemberKey),
                cancellationToken);

            if (account.Type != ResultType.Success || account.Data is null)
            {
                return Propagate(account);
            }

            invitationSent = account.Data.Sent;
        }

        var member = await unitOfWork.Members.GetByKeyAsync(profile.Data.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult.InternalServerError(MemberErrors.MemberNotSaved, "The saved member could not be read back.");
        }

        if (!profile.Data.IsCreated
            && profile.Data.WasProfileVerifiedCurrent
            && member.ProfileVerificationStatus == MemberProfileVerificationStatus.VerifiedStale)
        {
            await PublishProfileWentStaleAsync(member, cancellationToken);
        }

        // The writer is answered like any reader: what they may not see stays kept, and unsaid.
        var offices = await _kurin.GetHeldByMemberAsync(member.MemberKey, cancellationToken);
        var response = member.ToDto(links, offices)
            .MaskFor(await accountProvisioning.ForViewerAsync(cancellationToken), profile.Data.GroupKey);
        response.InvitationSent = invitationSent;

        return profile.Data.IsCreated
            ? new ServiceResult<MemberDto>(
                ResultType.Created,
                response,
                CreatedAtActionName: "GetByKey",
                CreatedAtRouteValues: new { memberKey = response.MemberKey })
            : new ServiceResult<MemberDto>(ResultType.Success, response);
    }

    private static ServiceResult<MemberDto> Propagate<T>(ServiceResult<T> step) =>
        new ServiceResult.Failure(
            step.Type,
            step.ErrorCode ?? MemberErrors.MemberNotSaved,
            step.ErrorMessage ?? "The member could not be saved.");

    private Task PublishProfileWentStaleAsync(
        MemberEntity member,
        CancellationToken cancellationToken) =>
        events.PublishAsync(
            new MemberProfileWentStale(
                member.MemberKey,
                NameRules.FirstLast(member.FirstName, member.LastName),
                currentUserContext.UserId),
            cancellationToken);

}
