namespace SharedFoundation.ContractGate.Configuration;

/// <summary>
/// Options controlling the development-only SharedFoundation.ContractGate extension capabilities introduced from PR 63554.
/// Bound from the <c>ContractGate</c> configuration section.
/// </summary>
public sealed class ContractGateOptions
{
    /// <summary>
    /// Configuration section name (<c>ContractGate</c>).
    /// </summary>
    public const string SectionName = "ContractGate";

    /// <summary>
    /// Enables <see cref="Shared.Foundation.Common.Middleware.TraceContextMiddleware"/> when
    /// <see cref="Shared.Foundation.Extensions.TraceContextExtensions.UseSharedFoundationTraceContext(IApplicationBuilder)"/> is called.
    /// Defaults to <see langword="true"/> in Development.
    /// </summary>
    public bool EnableTraceContext { get; set; } = true;

    /// <summary>
    /// Enables <see cref="Shared.Foundation.Extensions.OktaBearerOpenApiExtensions.AddSharedFoundationOktaSecurity(SwaggerGenOptions)"/>
    /// when registered through SharedFoundation.ContractGate.
    /// Defaults to <see langword="true"/> in Development.
    /// </summary>
    public bool EnableOktaOpenApiSecurity { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/>, registration or pipeline activation outside <c>Development</c> / <c>dev</c>
    /// throws an <see cref="InvalidOperationException"/> (fail-closed).
    /// </summary>
    public bool EnforceEnvironmentGuard { get; set; } = false;

    /// <summary>
    /// Binds <see cref="ContractGateOptions"/> from <paramref name="configuration"/> if provided,
    /// returning default options when the section is absent.
    /// </summary>
    public static ContractGateOptions Bind(IConfiguration? configuration)
    {
        var options = new ContractGateOptions();
        configuration?.GetSection(SectionName).Bind(options);
        return options;
    }
}

/// <summary>
/// Fail-closed runtime environment verifier ensuring <c>SharedFoundation.ContractGate</c>
/// is never activated in QA, UAT, Staging, or Production environments.
/// </summary>
public static class ContractGateEnvironmentGuard
{
    private static readonly HashSet<string> AllowedEnvironmentNames = new(StringComparer.OrdinalIgnoreCase)
    {
        Environments.Development,
        "dev",
    };

    /// <summary>
    /// Returns <see langword="true"/> only when the resolved environment is <c>Development</c> or <c>dev</c>.
    /// </summary>
    public static bool IsDevelopmentEnvironment(string? environmentName, IConfiguration? configuration = null)
    {
        var effectiveEnvironment = ResolveEnvironmentName(environmentName, configuration);
        return !string.IsNullOrWhiteSpace(effectiveEnvironment)
            && AllowedEnvironmentNames.Contains(effectiveEnvironment.Trim());
    }

    /// <summary>
    /// Returns <see langword="true"/> only when the <paramref name="environment"/> (or mapped configuration environment)
    /// is <c>Development</c> or <c>dev</c>.
    /// </summary>
    public static bool IsDevelopmentEnvironment(IHostEnvironment? environment, IConfiguration? configuration = null)
        => IsDevelopmentEnvironment(environment?.EnvironmentName, configuration);

    /// <summary>
    /// Throws an <see cref="InvalidOperationException"/> if the resolved environment is not <c>Development</c> or <c>dev</c>.
    /// </summary>
    public static void EnsureDevelopmentEnvironment(
        string? environmentName,
        IConfiguration? configuration,
        string callerName)
    {
        var effectiveEnvironment = ResolveEnvironmentName(environmentName, configuration);
        if (!IsDevelopmentEnvironment(effectiveEnvironment))
        {
            var displayEnv = string.IsNullOrWhiteSpace(effectiveEnvironment) ? "<empty>" : effectiveEnvironment;
            throw new InvalidOperationException(
                $"SharedFoundation.ContractGate ('{callerName}') is restricted to Development ('Development' or 'dev') environments and cannot be activated in environment '{displayEnv}'.");
        }
    }

    private static string? ResolveEnvironmentName(string? environmentName, IConfiguration? configuration)
    {
        var configuredEnvironment = configuration?["Environment"];
        if (!string.IsNullOrWhiteSpace(configuredEnvironment))
        {
            // If an explicit mapped Environment key is set (e.g. "dev", "qa", "uat", "prod"), both the host
            // environment (if non-default) and configured environment must be development-safe.
            if (!string.IsNullOrWhiteSpace(environmentName)
                && !AllowedEnvironmentNames.Contains(environmentName.Trim()))
            {
                return environmentName;
            }

            return configuredEnvironment;
        }

        return environmentName;
    }
}
