using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>The name an account goes by where a person is shown by the account that acted, not by their member card.</summary>
internal sealed class AccountNameService
{
    private readonly IUnitOfWork _unitOfWork;

    public AccountNameService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <summary>First and last name, or the e-mail when the account has neither; nothing is read when no account is asked for.</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken)
    {
        if (userKeys.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var wanted = userKeys.ToHashSet();
        return (await _unitOfWork.Users.GetAllAsync(cancellationToken))
            .Where(user => wanted.Contains(user.Id))
            .ToDictionary(user => user.Id, user => PersonRules.FirstLast(user.FirstName, user.LastName) is { Length: > 0 } name ? name : user.Email ?? string.Empty);
    }
}
