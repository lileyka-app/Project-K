using Microsoft.Extensions.DependencyInjection;

namespace ProjectK.BusinessLogic.Shared.Services;

/// <summary>
/// A service resolved from the request's scope the first time it is used, not when its holder is built.
/// The kurin and identity doors ask each other (offices decide rights, rights decide what a tag shows),
/// so a door that built its services eagerly would close a cycle the container refuses.
/// </summary>
internal sealed class LazyService<T> : Lazy<T>
    where T : notnull
{
    public LazyService(IServiceProvider services)
        : base(services.GetRequiredService<T>)
    {
    }
}
