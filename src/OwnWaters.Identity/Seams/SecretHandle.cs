using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OwnWaters.Identity;

/// <summary>
/// Opens a secret file and says where the open handle really leads. The handle is opened with <c>File.OpenHandle</c>;
/// <see cref="SecretPaths.ReadAsync"/> then requires a length of 1 to 64 KB from the handle (pipes and devices report 0,
/// sockets can't be opened, and .NET refuses folders). The real path comes from <c>/proc/self/fd</c> on Linux and
/// <c>GetFinalPathNameByHandleW</c> on Windows; on any other platform (macOS included) it can't be found, so nothing is
/// read.
/// </summary>
internal static class SecretHandle
{
    /// <summary>Opens <paramref name="path"/> for reading, or null on a platform where the open handle can't be checked.</summary>
    internal static SafeFileHandle? Open(string path) =>
        OperatingSystem.IsLinux() || OperatingSystem.IsWindows() ? File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;

    /// <summary>The real path the open handle leads to, or null when the platform can't say.</summary>
    internal static string? RealPathOf(SafeFileHandle handle)
    {
        if (OperatingSystem.IsWindows())
        {
            var buffer = new char[1024];
            var length = NativeMethods.GetFinalPathNameByHandleW(handle, buffer, buffer.Length, 0);
            if (length <= 0 || length >= buffer.Length)
            {
                return null;
            }

            var path = new string(buffer, 0, length);
            // \\?\C:\folder\name; a network path (\\?\UNC\...) is never one of ours.
            return path.StartsWith(@"\\?\", StringComparison.Ordinal) && !path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)
                ? path[4..]
                : null;
        }

        return OperatingSystem.IsLinux() ? new FileInfo($"/proc/self/fd/{handle.DangerousGetHandle()}").LinkTarget : null;
    }

    private static class NativeMethods
    {
#pragma warning disable SYSLIB1054
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, int length, int flags);
#pragma warning restore SYSLIB1054
    }
}
