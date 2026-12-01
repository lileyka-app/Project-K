using MediatR;
using Microsoft.Extensions.Options;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Notifications;

public sealed record GetNotificationsQuery(bool UnreadOnly, int Take) : IRequest<ServiceResult<IReadOnlyList<AppNotificationDto>>>;

internal sealed class GetNotificationsQueryHandler
    : IRequestHandler<GetNotificationsQuery, ServiceResult<IReadOnlyList<AppNotificationDto>>>
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetNotificationsQueryHandler(
        INotificationService notificationService,
        ICurrentUserContext currentUserContext)
    {
        _notificationService = notificationService;
        _currentUserContext = currentUserContext;
    }

    public async Task<ServiceResult<IReadOnlyList<AppNotificationDto>>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserContext.UserId.HasValue)
        {
            return ServiceResult<IReadOnlyList<AppNotificationDto>>.Failure(ResultType.Unauthorized, NotificationsErrors.Unauthorized, "No one is signed in.");
        }

        var inbox = await _notificationService.GetInboxAsync(
            new NotificationListRequest
            {
                UnreadOnly = request.UnreadOnly,
                Take = request.Take
            },
            cancellationToken);

        return new ServiceResult<IReadOnlyList<AppNotificationDto>>(ResultType.Success, inbox);
    }
}

/// <summary>The key a browser subscribes with; <c>null</c> when this server sends no pushes.</summary>
public sealed record GetPushPublicKeyQuery : IRequest<ServiceResult<WebPushPublicKeyDto>>;

internal sealed class GetPushPublicKeyQueryHandler
    : IRequestHandler<GetPushPublicKeyQuery, ServiceResult<WebPushPublicKeyDto>>
{
    private readonly WebPushOptions _options;

    public GetPushPublicKeyQueryHandler(IOptions<WebPushOptions> options)
    {
        _options = options.Value;
    }

    public Task<ServiceResult<WebPushPublicKeyDto>> Handle(GetPushPublicKeyQuery request, CancellationToken cancellationToken)
    {
        var key = new WebPushPublicKeyDto { PublicKey = _options.IsConfigured ? _options.PublicKey!.Trim() : null };
        return Task.FromResult(new ServiceResult<WebPushPublicKeyDto>(ResultType.Success, key));
    }
}

public sealed record GetUnreadNotificationCountQuery : IRequest<ServiceResult<int>>;

internal sealed class GetUnreadNotificationCountQueryHandler
    : IRequestHandler<GetUnreadNotificationCountQuery, ServiceResult<int>>
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetUnreadNotificationCountQueryHandler(
        INotificationService notificationService,
        ICurrentUserContext currentUserContext)
    {
        _notificationService = notificationService;
        _currentUserContext = currentUserContext;
    }

    public async Task<ServiceResult<int>> Handle(
        GetUnreadNotificationCountQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserContext.UserId.HasValue)
        {
            return ServiceResult<int>.Failure(ResultType.Unauthorized, NotificationsErrors.Unauthorized, "No one is signed in.");
        }

        var count = await _notificationService.GetUnreadCountAsync(cancellationToken);
        return new ServiceResult<int>(ResultType.Success, count);
    }
}
