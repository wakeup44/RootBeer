using Android.Content;

namespace Com.Scottyab.Rootbeer;

/// <summary>
/// C# conveniences on top of the generated <see cref="RootBeer"/> binding.
/// </summary>
/// <remarks>
/// RootBeer's checks read files, run <c>getprop</c>, <c>mount</c> and <c>which</c>, and query the
/// package manager, so they block. Call the <c>Async</c> variants from UI code; they run the checks
/// on the thread pool.
/// </remarks>
public static class RootBeerExtensions
{
    /// <summary>
    /// Runs every RootBeer check once and returns each result plus the overall verdict.
    /// Blocking; prefer <see cref="RunAllChecksAsync(RootBeer, CancellationToken)"/> on the UI thread.
    /// </summary>
    public static RootCheckReport RunAllChecks(this RootBeer rootBeer)
    {
        ArgumentNullException.ThrowIfNull(rootBeer);

        return new RootCheckReport
        {
            RootManagementApps = rootBeer.DetectRootManagementApps(),
            PotentiallyDangerousApps = rootBeer.DetectPotentiallyDangerousApps(),
            RootCloakingApps = rootBeer.DetectRootCloakingApps(),
            TestKeys = rootBeer.DetectTestKeys(),
            DangerousProps = rootBeer.CheckForDangerousProps(),
            BusyBoxBinary = rootBeer.CheckForBusyBoxBinary(),
            SuBinary = rootBeer.CheckForSuBinary(),
            SuExists = rootBeer.CheckSuExists(),
            RWPaths = rootBeer.CheckForRWPaths(),
            MagiskBinary = rootBeer.CheckForMagiskBinary(),
            RootNative = rootBeer.CheckForRootNative(),
            NativeLibraryLoaded = rootBeer.CanLoadNativeLibrary(),
        };
    }

    /// <summary>Runs <see cref="RunAllChecks(RootBeer)"/> on the thread pool.</summary>
    public static Task<RootCheckReport> RunAllChecksAsync(this RootBeer rootBeer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rootBeer);
        return Task.Run(() => rootBeer.RunAllChecks(), cancellationToken);
    }

    /// <summary>
    /// Runs RootBeer's <c>isRooted()</c> (or <c>isRootedWithBusyBoxCheck()</c>) on the thread pool.
    /// </summary>
    /// <param name="rootBeer">The RootBeer instance.</param>
    /// <param name="includeBusyBoxCheck">
    /// Also treat a <c>busybox</c> binary as root. Off by default because several stock ROMs ship it.
    /// </param>
    /// <param name="cancellationToken">Cancels the call if it hasn't started yet. A running check can't be interrupted.</param>
    public static Task<bool> IsRootedAsync(this RootBeer rootBeer, bool includeBusyBoxCheck = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rootBeer);
        return Task.Run(() => includeBusyBoxCheck ? rootBeer.IsRootedWithBusyBoxCheck : rootBeer.IsRooted, cancellationToken);
    }
}

/// <summary>
/// One-line entry points that create a <see cref="RootBeer"/> for you, using the application
/// context. Handy from .NET MAUI or any code that has no <see cref="Context"/> to hand.
/// </summary>
public static class RootBeerChecker
{
    /// <summary>
    /// Creates a <see cref="RootBeer"/> instance.
    /// </summary>
    /// <param name="context">Any context; the application context is used if omitted.</param>
    /// <param name="enableLogging">
    /// RootBeer logs every check to logcat by default. This helper turns that off unless you ask for it,
    /// because the log shows exactly which checks fired. The setting is global to RootBeer's logger.
    /// </param>
    public static RootBeer Create(Context? context = null, bool enableLogging = false)
    {
        var rootBeer = new RootBeer(context ?? global::Android.App.Application.Context);
        rootBeer.SetLogging(enableLogging);
        return rootBeer;
    }

    /// <summary>Runs RootBeer's <c>isRooted()</c> on the thread pool.</summary>
    /// <inheritdoc cref="RootBeerExtensions.IsRootedAsync(RootBeer, bool, CancellationToken)" path="/param[@name='includeBusyBoxCheck']"/>
    public static Task<bool> IsRootedAsync(bool includeBusyBoxCheck = false, CancellationToken cancellationToken = default)
        => Create().IsRootedAsync(includeBusyBoxCheck, cancellationToken);

    /// <summary>Runs every RootBeer check on the thread pool and returns the full report.</summary>
    public static Task<RootCheckReport> RunAllChecksAsync(CancellationToken cancellationToken = default)
        => Create().RunAllChecksAsync(cancellationToken);
}
