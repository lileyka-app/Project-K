using ProjectK.Common.Models.AuditModule;

namespace ProjectK.Common.Contracts.AuditModule;

/// <summary>
/// The kurin's journal of who did what. A handler records its action <b>before</b> its own
/// <c>SaveChangesAsync</c>: the entry rides on that save, so the change and its entry are committed
/// together or not at all. Recording after the save would need a second one, and a change that
/// succeeded could then go unrecorded.
/// </summary>
public interface IAuditModule
{
    /// <summary>Adds an entry to the request's pending changes. Writes nothing on its own.</summary>
    Task RecordAsync(AuditModel record, CancellationToken cancellationToken = default);
}
