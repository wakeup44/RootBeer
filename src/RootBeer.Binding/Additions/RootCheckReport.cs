namespace Com.Scottyab.Rootbeer;

/// <summary>One named RootBeer check and its outcome.</summary>
/// <param name="Name">The Java method name of the check, e.g. <c>checkForSuBinary</c>.</param>
/// <param name="Detected"><see langword="true"/> if the check found an indication of root.</param>
/// <param name="CountsTowardIsRooted">
/// <see langword="true"/> if <see cref="RootBeer.IsRooted"/> includes this check.
/// Busybox and root-cloaking checks are reported but are not part of <c>isRooted()</c>.
/// </param>
public readonly record struct RootCheckResult(string Name, bool Detected, bool CountsTowardIsRooted);

/// <summary>
/// The result of running every RootBeer check individually, as produced by
/// <see cref="RootBeerExtensions.RunAllChecks(RootBeer)"/>.
/// </summary>
/// <remarks>
/// <see cref="IsRooted"/> combines the checks exactly as RootBeer's own <c>isRooted()</c> does,
/// so you get the overall verdict and the per-check detail from a single pass.
/// </remarks>
public sealed record RootCheckReport
{
    /// <summary>A known root management app (Magisk, SuperSU, KingRoot, …) is installed.</summary>
    /// <remarks>Needs a <c>&lt;queries&gt;</c> manifest entry on Android 11+; see the README.</remarks>
    public required bool RootManagementApps { get; init; }

    /// <summary>An app that usually needs root (Lucky Patcher, ROM Manager, …) is installed.</summary>
    /// <remarks>Needs a <c>&lt;queries&gt;</c> manifest entry on Android 11+; see the README.</remarks>
    public required bool PotentiallyDangerousApps { get; init; }

    /// <summary>
    /// A root-cloaking app is installed, or the native library loads but can't be read
    /// (a RootCloak signature). Not part of <see cref="IsRooted"/>.
    /// </summary>
    public required bool RootCloakingApps { get; init; }

    /// <summary>The OS build is signed with test keys (<c>Build.TAGS</c> contains <c>test-keys</c>).</summary>
    public required bool TestKeys { get; init; }

    /// <summary><c>ro.debuggable=1</c> or <c>ro.secure=0</c>.</summary>
    public required bool DangerousProps { get; init; }

    /// <summary>
    /// A <c>busybox</c> binary was found. Several stock ROMs (OnePlus, some Moto/OPPO) ship it,
    /// so it is not part of <see cref="IsRooted"/>; see <see cref="IsRootedWithBusyBoxCheck"/>.
    /// </summary>
    public required bool BusyBoxBinary { get; init; }

    /// <summary>An <c>su</c> binary exists in one of the well-known paths or on <c>PATH</c>.</summary>
    public required bool SuBinary { get; init; }

    /// <summary><c>which su</c> returned a result.</summary>
    public required bool SuExists { get; init; }

    /// <summary>A system path such as <c>/system</c> is mounted read-write.</summary>
    public required bool RWPaths { get; init; }

    /// <summary>A <c>magisk</c> binary was found.</summary>
    public required bool MagiskBinary { get; init; }

    /// <summary>The native (C) check found an <c>su</c> binary.</summary>
    public required bool RootNative { get; init; }

    /// <summary>
    /// Whether RootBeer's native library (<c>libtoolChecker.so</c>) loaded. Informational:
    /// when <see langword="false"/>, <see cref="RootNative"/> can't detect anything.
    /// </summary>
    public required bool NativeLibraryLoaded { get; init; }

    /// <summary>Same verdict as RootBeer's <c>isRooted()</c>.</summary>
    public bool IsRooted =>
        RootManagementApps || PotentiallyDangerousApps || SuBinary || DangerousProps
        || RWPaths || TestKeys || SuExists || RootNative || MagiskBinary;

    /// <summary>Same verdict as RootBeer's <c>isRootedWithBusyBoxCheck()</c>.</summary>
    public bool IsRootedWithBusyBoxCheck => IsRooted || BusyBoxBinary;

    /// <summary>Every check in RootBeer's order, for display or logging.</summary>
    public IReadOnlyList<RootCheckResult> Checks =>
    [
        new("detectRootManagementApps", RootManagementApps, true),
        new("detectPotentiallyDangerousApps", PotentiallyDangerousApps, true),
        new("detectRootCloakingApps", RootCloakingApps, false),
        new("detectTestKeys", TestKeys, true),
        new("checkForDangerousProps", DangerousProps, true),
        new("checkForBusyBoxBinary", BusyBoxBinary, false),
        new("checkForSuBinary", SuBinary, true),
        new("checkSuExists", SuExists, true),
        new("checkForRWPaths", RWPaths, true),
        new("checkForMagiskBinary", MagiskBinary, true),
        new("checkForRootNative", RootNative, true),
    ];
}
