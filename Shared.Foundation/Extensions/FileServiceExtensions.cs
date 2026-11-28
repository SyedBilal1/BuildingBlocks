namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering file services.
/// </summary>
public static class FileServiceExtensions
{
    private const string LicenseFileName = "Aspose.Total.NET.lic";
    private const string EmbeddedLicenseResourceName = "Shared.Foundation.Aspose.Total.NET.lic";

    private static bool _asposeLicenseApplied;
    private static readonly object _licenseLock = new();

    /// <summary>
    /// Indicates whether a valid Aspose.Cells license has been applied in the current process.
    /// </summary>
    public static bool IsAsposeLicenseApplied => _asposeLicenseApplied;

    /// <summary>
    /// Registers the Aspose.Cells Excel service with license initialization.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="requireLicense">When true, throws if a valid Aspose.Cells license cannot be loaded.</param>
    /// <param name="licensePath">Optional path to the Aspose.Cells license file.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddAsposeExcel(
        this IServiceCollection services,
        bool requireLicense = false,
        string? licensePath = null)
    {
        EnsureAsposeLicense(requireLicense, licensePath);

        services.TryAddScoped<IExcelService, AsposeExcelService>();
        return services;
    }

    /// <summary>
    /// Ensures the Aspose.Cells license is applied once from a runtime file or embedded resource.
    /// </summary>
    /// <param name="requireLicense">When true, throws if no valid license can be loaded.</param>
    /// <param name="licensePath">Optional explicit license file path.</param>
    /// <returns>True when a valid Aspose.Cells license is active; otherwise false.</returns>
    public static bool EnsureAsposeLicense(bool requireLicense = false, string? licensePath = null)
    {
        if (_asposeLicenseApplied)
        {
            return true;
        }

        lock (_licenseLock)
        {
            if (_asposeLicenseApplied)
            {
                return true;
            }

            Exception? lastFailure = null;
            foreach (var candidatePath in GetCandidateLicensePaths(licensePath))
            {
                if (!File.Exists(candidatePath))
                {
                    continue;
                }

                if (TryApplyFileLicense(candidatePath, out var fileException))
                {
                    _asposeLicenseApplied = true;
                    return true;
                }

                lastFailure ??= fileException;
            }

            if (TryApplyEmbeddedLicense(typeof(FileServiceExtensions).Assembly, EmbeddedLicenseResourceName, out var embeddedException))
            {
                _asposeLicenseApplied = true;
                return true;
            }

            lastFailure ??= embeddedException;

            if (requireLicense)
            {
                throw new InvalidOperationException(
                    $"Aspose.Cells license '{LicenseFileName}' could not be loaded or is invalid.",
                    lastFailure);
            }

            Trace.TraceWarning(
                "Aspose.Cells license initialization did not find a valid '{0}' license; evaluation mode remains active.",
                LicenseFileName);
            return false;
        }
    }

    private static IEnumerable<string> GetCandidateLicensePaths(string? explicitLicensePath)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(explicitLicensePath))
        {
            var resolvedExplicit = Path.IsPathRooted(explicitLicensePath)
                ? explicitLicensePath
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, explicitLicensePath));
            if (seen.Add(resolvedExplicit))
            {
                yield return resolvedExplicit;
            }
        }

        foreach (var root in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                continue;
            }

            var candidate = Path.GetFullPath(Path.Combine(root, LicenseFileName));
            if (seen.Add(candidate))
            {
                yield return candidate;
            }
        }
    }

    private static bool TryApplyFileLicense(string licenseFilePath, out Exception? failure)
    {
        try
        {
            using var stream = File.OpenRead(licenseFilePath);
            return TryApplyLicenseStream(stream, out failure);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failure = new InvalidOperationException(
                $"Failed to apply Aspose.Cells license from '{Path.GetFileName(licenseFilePath)}' ({exception.GetType().Name}).");
            return false;
        }
    }

    private static bool TryApplyEmbeddedLicense(Assembly assembly, string resourceName, out Exception? failure)
    {
        try
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                failure = null;
                return false;
            }

            return TryApplyLicenseStream(stream, out failure);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failure = new InvalidOperationException(
                $"Failed to apply embedded Aspose.Cells license resource ({exception.GetType().Name}).");
            return false;
        }
    }

    private static bool TryApplyLicenseStream(Stream stream, out Exception? failure)
    {
        try
        {
            var license = new License();
            license.SetLicense(stream);
            using var probe = new Workbook();
            if (probe.IsLicensed)
            {
                failure = null;
                return true;
            }

            failure = new InvalidOperationException("Aspose.Cells reported an unlicensed workbook state after SetLicense.");
            return false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failure = new InvalidOperationException(
                $"Aspose.Cells rejected the supplied license stream ({exception.GetType().Name}).");
            return false;
        }
    }
}
