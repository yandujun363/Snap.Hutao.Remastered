namespace Snap.Hutao.Remastered.Service.AI;

// Only DI registration metadata is replaced in this source-linked test assembly.
// The parameters are kept so linked production files compile unchanged; the values
// are exposed as properties instead of being silently discarded.
[AttributeUsage(AttributeTargets.Class)]
internal sealed class ServiceAttribute(Microsoft.Extensions.DependencyInjection.ServiceLifetime lifetime, Type contract) : Attribute
{
    public Microsoft.Extensions.DependencyInjection.ServiceLifetime Lifetime { get; } = lifetime;

    public Type Contract { get; } = contract;
}
