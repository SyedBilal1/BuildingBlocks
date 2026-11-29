using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Shared.Foundation.Tests.Spatial;

internal static class LinuxSpatialiteSqliteResolver
{
    private static IntPtr _systemSqliteHandle;

    public static string? UnavailableReason { get; private set; }

    [ModuleInitializer]
    internal static void Initialize()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        if (!TryLoadFirst(SqliteCandidates, out var sqliteHandle))
        {
            UnavailableReason = "System libsqlite3.so.0 is not installed.";
            return;
        }

        if (!TryLoadFirst(SpatialiteCandidates, out _))
        {
            NativeLibrary.Free(sqliteHandle);
            UnavailableReason = "SpatiaLite native module (mod_spatialite.so) is not installed; install libsqlite3-mod-spatialite.";
            return;
        }

        // mod_spatialite.so on Linux links against system libsqlite3.so.0; redirect e_sqlite3 P/Invokes so a single SQLite runtime is used.
        _systemSqliteHandle = sqliteHandle;
        NativeLibrary.SetDllImportResolver(
            typeof(SQLitePCL.SQLite3Provider_e_sqlite3).Assembly,
            static (libraryName, _, _) =>
                string.Equals(libraryName, "e_sqlite3", StringComparison.Ordinal)
                    ? _systemSqliteHandle
                    : IntPtr.Zero);
    }

    private static readonly string[] SqliteCandidates =
    [
        "libsqlite3.so.0",
        "libsqlite3.so",
        "/usr/lib/x86_64-linux-gnu/libsqlite3.so.0",
        "/lib/x86_64-linux-gnu/libsqlite3.so.0",
        "/usr/lib/aarch64-linux-gnu/libsqlite3.so.0",
        "/lib/aarch64-linux-gnu/libsqlite3.so.0",
    ];

    private static readonly string[] SpatialiteCandidates =
    [
        "mod_spatialite.so",
        "mod_spatialite",
        "/usr/lib/x86_64-linux-gnu/mod_spatialite.so",
        "/usr/lib/aarch64-linux-gnu/mod_spatialite.so",
    ];

    private static bool TryLoadFirst(ReadOnlySpan<string> candidates, out IntPtr handle)
    {
        foreach (var candidate in candidates)
        {
            if (NativeLibrary.TryLoad(candidate, out handle))
            {
                return true;
            }
        }

        handle = IntPtr.Zero;
        return false;
    }
}
