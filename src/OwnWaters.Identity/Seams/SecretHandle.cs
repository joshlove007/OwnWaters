using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace OwnWaters.Identity;

/// <summary>
/// Opens a secret file without ever waiting on it, and says where the open handle really leads. On Linux and macOS the
/// file is opened with <c>O_NONBLOCK | O_NOFOLLOW | O_CLOEXEC</c> and must be a regular file (<c>fstat</c>), so a pipe
/// or device can't hang the read. On Windows it must be a disk file (<c>GetFileType</c>). On any other platform, or an
/// architecture whose <c>struct stat</c> isn't known here (Linux x64 and Arm64 and Apple silicon are), nothing is opened.
/// </summary>
internal static partial class SecretHandle
{
    /// <summary>The open handle of a regular file, or null when it isn't one or can't be opened.</summary>
    internal static SafeFileHandle? Open(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (NativeMethods.GetFileType(handle) == FileTypeDisk)
            {
                return handle;
            }

            handle.Dispose();
            return null;
        }

        if (Unix() is not { } unix)
        {
            return null;
        }

        var fd = NativeMethods.open(path, unix.ReadOnlyNonBlockingNoFollowCloseOnExec);
        if (fd < 0)
        {
            return null;
        }

        var opened = new SafeFileHandle(fd, ownsHandle: true);
        var stat = new byte[512];
        if (NativeMethods.fstat(fd, stat) != 0 || (BitConverter.ToUInt32(stat, unix.ModeOffset) & 0xF000) != 0x8000)
        {
            opened.Dispose();
            return null;
        }

        return opened;
    }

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

        var fd = (int)handle.DangerousGetHandle();
        if (OperatingSystem.IsLinux())
        {
            return new FileInfo($"/proc/self/fd/{fd}").LinkTarget;
        }

        if (OperatingSystem.IsMacOS())
        {
            var buffer = new byte[1024];
            return NativeMethods.fcntl(fd, MacGetPath, buffer) == 0 ? Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0) is var end and >= 0 ? end : buffer.Length) : null;
        }

        return null;
    }

    private const int FileTypeDisk = 1;

    private const int MacGetPath = 50;

    private sealed record UnixLayout(int ReadOnlyNonBlockingNoFollowCloseOnExec, int ModeOffset);

    // O_RDONLY | O_NONBLOCK | O_NOFOLLOW | O_CLOEXEC, and where st_mode sits in struct stat.
    private static UnixLayout? Unix() => (OperatingSystem.IsLinux(), OperatingSystem.IsMacOS(), RuntimeInformation.ProcessArchitecture) switch
    {
        (true, _, Architecture.X64) => new(0x800 | 0x20000 | 0x80000, 24),
        (true, _, Architecture.Arm64) => new(0x800 | 0x8000 | 0x80000, 16),
        // On Intel Macs plain fstat has the old 32-bit-inode layout; they aren't supported, so nothing is opened there.
        (_, true, Architecture.Arm64) => new(0x4 | 0x100 | 0x1000000, 4),
        _ => null,
    };

    private static class NativeMethods
    {
#pragma warning disable SYSLIB1054, CA5392, CA1401, IDE1006
        [DllImport("libc", SetLastError = true, CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static extern int open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

        [DllImport("libc", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static extern int fstat(int fd, byte[] stat);

        [DllImport("libc", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static extern int fcntl(int fd, int command, byte[] buffer);

        [DllImport("kernel32", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetFileType(SafeFileHandle handle);

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, int length, int flags);
#pragma warning restore SYSLIB1054, CA5392, CA1401, IDE1006
    }
}
