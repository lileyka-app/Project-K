using ProjectK.BusinessLogic.Modules.AuditModule.Services;
using ProjectK.Common.Contracts.AuditModule;
using ProjectK.Common.Models.AuditModule;

namespace ProjectK.BusinessLogic.Modules.AuditModule;

/// <summary>The door of the kurin's journal: how every other module records what it did.</summary>
internal sealed class AuditModule : IAuditModule
{
    private readonly KurinAuditService _audit;

    public AuditModule(KurinAuditService audit)
    {
        _audit = audit;
    }

    public Task RecordAsync(AuditModel record, CancellationToken cancellationToken = default) =>
        _audit.RecordAsync(record, cancellationToken);
}
