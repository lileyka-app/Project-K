namespace ProjectK.Common.Options.IdentityModule;

public sealed class SecurityMonitoringOptions
{
    public const string SectionName = "SecurityMonitoring";

    public int FailedLoginThreshold { get; set; } = 5;
    public int FailedMfaThreshold { get; set; } = 5;
    public TimeSpan FailedLoginWindow { get; set; } = TimeSpan.FromMinutes(10);
    public TimeSpan FailedMfaWindow { get; set; } = TimeSpan.FromMinutes(10);
    /// <summary>How long a network or browser an account used stays known after it was last seen.</summary>
    public TimeSpan IpChangeWindow { get; set; } = TimeSpan.FromDays(14);
}
