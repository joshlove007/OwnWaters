using System.Text;
using Microsoft.Win32.SafeHandles;

namespace OwnWaters.Identity;

/// <summary>
/// How a <c>file:</c> secret's path is checked and read (<see cref="IdentitySecrets.ResolveAsync"/>). A path is refused by
/// its text alone (not absolute, <c>..</c>, a network or device path, a control character, a <c>name:stream</c>)
/// before anything looks at the disk. Inside a root it's walked one step at a time, and a link is followed only while
/// it stays inside that root: a step that leaves it is refused without touching what it points at.
/// </summary>
internal static class SecretPaths
{
    /// <summary>The largest secret file read.</summary>
    internal const int MaxBytes = 64 * 1024;

    private const int MaxLinks = 40;

    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

    internal static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>
    /// The path as the system would open it, or null when it isn't a plain absolute path. Decided on the text: on Windows
    /// even GetFullPath can look at the disk, so network (\\server\share, //server/share) and device paths (\\?\, \\.\)
    /// never get that far.
    /// </summary>
    internal static string? FullPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Any(char.IsControl) || (path.Length > 1 && IsSeparator(path[0]) && IsSeparator(path[1]))
            || path.Split('/', '\\').Contains(".."))
        {
            return null;
        }

        if (OperatingSystem.IsWindows())
        {
            // C:\folder\name, or /folder/name on the current drive. Not C:name, \??\ or a name:stream.
            var hasDrive = path.Length > 2 && char.IsAsciiLetter(path[0]) && path[1] == ':' && IsSeparator(path[2]);
            if ((!hasDrive && !IsSeparator(path[0])) || path.AsSpan(hasDrive ? 2 : 0).IndexOfAny(':', '?', '*') >= 0)
            {
                return null;
            }
        }
        else if (path[0] != '/')
        {
            return null;
        }

        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// The real file behind <paramref name="full"/> (a <see cref="FullPath"/>), or null when it's refused or not there:
    /// it must be strictly inside one of <paramref name="roots"/> and never in <paramref name="refused"/>, on the way
    /// and at the end.
    /// </summary>
    internal static string? Find(string full, IReadOnlyList<string> roots, IReadOnlyList<string> refused)
    {
        if (refused.Any(folder => IsInside(full, folder)))
        {
            return null;
        }

        var root = roots.FirstOrDefault(root => IsInside(full, root) && full.Length != root.Length);
        if (root is null)
        {
            return null;
        }

        try
        {
            var realRefused = refused.Concat(refused.Select(RealFolder)).ToList();
            return Follow(root, Path.GetRelativePath(root, full), realRefused);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Not there (yet), or a folder the app may not look into.
            return null;
        }
    }

    /// <summary>
    /// The text of <paramref name="path"/>, or null when it isn't a regular file with 1 to <see cref="MaxBytes"/> bytes
    /// whose text isn't blank. Trailing whitespace is trimmed.
    /// </summary>
    internal static async Task<string?> ReadAsync(string path, IReadOnlyList<string> roots, IReadOnlyList<string> refused, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ReadTimeout);
        try
        {
            // A pipe swapped in between the walk and the open could make the open wait: it runs on a pool thread with a
            // timeout, so the read gives up after the timeout (the thread stays until the open returns).
            var opening = Task.Run(() => SecretHandle.Open(path), timeout.Token);
            SafeFileHandle? openedHandle;
            try
            {
                openedHandle = await opening.WaitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                // Abandoned: close the handle if the open ever returns.
                _ = opening.ContinueWith(task => task.Result?.Dispose(), CancellationToken.None, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
                throw;
            }

            using var handle = openedHandle;
            if (handle is null)
            {
                return null;
            }

            // Where the open handle really leads must pass the same rules: the path could have changed since it was walked.
            if (SecretHandle.RealPathOf(handle) is not { } real || FullPath(real) is not { } opened
                || !roots.Any(root => StrictlyInside(opened, root) || StrictlyInside(opened, RealFolder(root)))
                || refused.Any(folder => IsInside(opened, folder) || IsInside(opened, RealFolder(folder))))
            {
                return null;
            }

            // The length can't be trusted either (the file may grow): require 1 to MaxBytes, then read one more than allowed.
            if (RandomAccess.GetLength(handle) is < 1 or > MaxBytes)
            {
                return null;
            }

            var buffer = new byte[MaxBytes + 1];
            var read = 0;
            while (read < buffer.Length)
            {
                var got = await RandomAccess.ReadAsync(handle, buffer.AsMemory(read), read, timeout.Token);
                if (got == 0)
                {
                    break;
                }

                read += got;
            }

            if (read > MaxBytes)
            {
                return null;
            }

            var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(buffer, 0, read).TrimEnd();
            return text.Trim().Length == 0 ? null : text;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // Whatever the open or the checks throw, the file is unreadable: nothing reaches sign-in.
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    /// <summary>A path safe to put in a log line: control characters escaped, at most 200 characters.</summary>
    internal static string ForLog(string? path)
    {
        if (path is null)
        {
            return string.Empty;
        }

        var safe = new StringBuilder();
        foreach (var c in path.Length > 200 ? path[..200] : path)
        {
            safe.Append(char.IsControl(c) || c is '\u2028' or '\u2029' ? $"\\u{(int)c:x4}" : c);
        }

        return path.Length > 200 ? safe.Append("...").ToString() : safe.ToString();
    }

    // Walks from the root to the file. A step is only looked at once it's known to be inside, so a link that leads out
    // is refused without touching what it points at.
    private static string? Follow(string rootPath, string relative, List<string> refused)
    {
        var root = RealFolder(rootPath);
        var current = root;
        var steps = new Stack<string>(Steps(relative));
        var links = 0;
        while (steps.TryPop(out var step))
        {
            if (step == "..")
            {
                current = Path.GetDirectoryName(current) ?? current;
                if (!IsInside(current, root))
                {
                    return null;
                }

                continue;
            }

            // GetFullPath: on Windows a name has other spellings (a short name, a dot at the end).
            var next = Path.GetFullPath(Path.Combine(current, step));
            if (!IsInside(next, root) || refused.Any(folder => IsInside(next, folder)))
            {
                return null;
            }

            if (!File.GetAttributes(next).HasFlag(FileAttributes.ReparsePoint))
            {
                current = next;
                continue;
            }

            if (new FileInfo(next).LinkTarget is not { Length: > 0 } target || ++links > MaxLinks)
            {
                return null;
            }

            if (Path.IsPathRooted(target))
            {
                // The root may be named by its own path or by the real one behind it (/run and /var/run).
                if (FullPath(target) is not { } full ||
                    (IsInside(full, root) ? root : IsInside(full, rootPath) ? rootPath : null) is not { } from)
                {
                    return null;
                }

                current = root;
                target = Path.GetRelativePath(from, full);
            }

            foreach (var part in Steps(target))
            {
                steps.Push(part);
            }
        }

        return current.Length == root.Length || File.GetAttributes(current).HasFlag(FileAttributes.Directory) ? null : current;
    }

    // Last first, as a stack takes them.
    private static IEnumerable<string> Steps(string path) =>
        path.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries).Where(step => step != ".").Reverse();

    /// <summary>The folder with every link in its path followed. Only for folders the operator or the app chose.</summary>
    internal static string RealFolder(string folder)
    {
        for (var links = 0; links <= MaxLinks; links++)
        {
            var link = Parents(folder).FirstOrDefault(parent => new DirectoryInfo(parent).LinkTarget is not null);
            if (link is null)
            {
                return folder;
            }

            var target = Path.GetFullPath(new DirectoryInfo(link).LinkTarget!, Path.GetDirectoryName(link)!);
            var rest = Path.GetRelativePath(link, folder);
            folder = Path.TrimEndingDirectorySeparator(rest == "." ? target : Path.Combine(target, rest));
        }

        throw new IOException("Too many links.");
    }

    // The folder and what it's in, outermost first, without the root.
    private static Stack<string> Parents(string folder)
    {
        var parents = new Stack<string>();
        for (var path = folder; Path.GetDirectoryName(path) is { } parent; path = parent)
        {
            parents.Push(path);
        }

        return parents;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="folder"/> or in it, both full paths.</summary>
    internal static bool IsInside(string path, string folder) =>
        path.StartsWith(folder, PathComparison) &&
        (path.Length == folder.Length || Path.EndsInDirectorySeparator(folder) || path[folder.Length] == Path.DirectorySeparatorChar);

    private static bool StrictlyInside(string path, string folder) => IsInside(path, folder) && path.Length != folder.Length;

    private static bool IsSeparator(char c) => c is '/' or '\\';
}
