namespace OwnWaters.Identity;

/// <summary>
/// Where a process beside the web app (a command line) leaves a new stamp to say access changed, and where the web app
/// reads it. The only stored part of <see cref="AccessGeneration"/>: the number itself stays in memory. HomePort's
/// adapter keeps its settings row <c>accessGeneration</c>; Rigging's watches SQLite's <c>data_version</c> to notice it.
/// </summary>
public interface IAccessGenerationStore
{
    /// <summary>The stamp published last, or null when none ever was.</summary>
    Task<string?> ReadSharedAsync(CancellationToken cancellationToken = default);

    /// <summary>Publishes a new random stamp, in one statement, so two commands finishing together can't clash.</summary>
    Task WriteSharedAsync(CancellationToken cancellationToken = default);
}
