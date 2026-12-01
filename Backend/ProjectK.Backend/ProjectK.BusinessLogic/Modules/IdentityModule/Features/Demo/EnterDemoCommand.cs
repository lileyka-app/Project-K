using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Demo;

/// <summary>
/// Signs a visitor into the demo kurin as whoever holds <paramref name="Seat"/> there. No password:
/// the data is a fixture that is put back every night, and the controller that sends this exists
/// only in the Demo environment.
/// </summary>
public sealed record EnterDemoCommand(DemoSeat Seat) : IRequest<ServiceResult<LoginUserDto>>;

internal sealed class EnterDemoCommandHandler(
    IHostEnvironment environment,
    UserManager<AppUser> userManager,
    IUnitOfWork unitOfWork,
    DemoSeatService seats,
    ILoginResponseService loginResponseService,
    IActivityLogService activityLogger)
    : IRequestHandler<EnterDemoCommand, ServiceResult<LoginUserDto>>
{
    /// <summary>The only environment where a password-less sign-in is a feature rather than a hole.</summary>
    public const string Environment = "Demo";

    /// <summary>The demo kurin is the one the seeder numbers first.</summary>
    private const int DemoKurinNumber = 1;

    public async Task<ServiceResult<LoginUserDto>> Handle(EnterDemoCommand request, CancellationToken cancellationToken)
    {
        // The controller is absent outside Demo; this is the second line, for a host built without
        // that provider.
        if (!string.Equals(environment.EnvironmentName, Environment, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<LoginUserDto>.Failure(ResultType.NotFound, IdentityErrors.NotDemo, "There is no demo here.");
        }

        var kurin = await unitOfWork.Kurins.GetByNumberAsync(Krai.Ukraine, DemoKurinNumber, cancellationToken);
        if (kurin is null)
        {
            return ServiceResult<LoginUserDto>.Failure(ResultType.NotFound, IdentityErrors.NoDemoKurin, "The demo kurin is not seeded.");
        }

        var role = request.Seat switch
        {
            DemoSeat.Zvyazkovyi => DevRole.Zvyazkovyi,
            DemoSeat.Vykhovnyk => DevRole.Vykhovnyk,
            DemoSeat.Youth => DevRole.Member,
            _ => throw new ArgumentOutOfRangeException(nameof(request))
        };

        var account = await seats.FindAsync(role, kurin.KurinKey, excludeAccountKey: null, cancellationToken);
        if (account is null)
        {
            return ServiceResult<LoginUserDto>.Failure(ResultType.NotFound, IdentityErrors.NoAccountForSeat, $"Nobody in the demo kurin holds {request.Seat}.");
        }

        account.ActiveKurinKey = kurin.KurinKey;
        await userManager.UpdateAsync(account);

        var login = await loginResponseService.CreateAsync(account, cancellationToken);

        activityLogger.LogAudit(
            action: "Demo.Enter",
            targetUserId: account.Id,
            reason: $"Demo seat {request.Seat} in kurin {kurin.KurinKey}.");

        return new ServiceResult<LoginUserDto>(ResultType.Success, login);
    }
}
