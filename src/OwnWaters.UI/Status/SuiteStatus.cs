namespace OwnWaters.UI.Status;

/// <summary>
/// The four status words every OwnWaters app uses for connections, checks and health (docs/glossary.md, "Status
/// words"): <see cref="Off"/> (turned off on purpose), <see cref="NeedsSetup"/> (on, something it needs is missing),
/// <see cref="Ok"/> (working) and <see cref="Problem"/> (broken and needs a person).
/// </summary>
public enum SuiteStatus
{
    /// <summary>Turned off on purpose. Grey.</summary>
    Off,

    /// <summary>On, but something it needs isn't configured yet. Amber.</summary>
    NeedsSetup,

    /// <summary>Working. Green.</summary>
    Ok,

    /// <summary>Broken and needs a person. Red.</summary>
    Problem,
}
