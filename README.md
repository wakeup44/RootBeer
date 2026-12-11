# RootBeer for C# / .NET

A .NET for Android binding of [RootBeer](https://github.com/scottyab/rootbeer) **0.1.2**, the Android root-detection library by Scott Alexander-Bown and Mat Rollings. Use it from .NET Android or .NET MAUI apps.

```csharp
using Com.Scottyab.Rootbeer;

bool rooted = await RootBeerChecker.IsRootedAsync();
```

What's in here:

| Path | What it is |
|---|---|
| `src/RootBeer.Binding` | The binding library. It downloads `com.scottyab:rootbeer-lib:0.1.2` from Maven Central at build time and generates C# wrappers. Native `libtoolChecker.so` (arm64-v8a, armeabi-v7a, x86, x86_64) is carried through to your APK. |
| `src/RootBeer.Binding/Additions` | Hand-written C# helpers: async calls, a per-check `RootCheckReport`, and `RootBeerChecker` one-liners. |
| `samples/RootBeer.Sample` | A small .NET Android app that runs every check and shows the results. |
| `.github/workflows/build.yml` | CI that builds everything and produces the `.nupkg`. |

RootBeer only works on Android, so this is an Android-only library: target framework `net10.0-android`, minimum API 21.

## Requirements

- .NET 10 SDK
- The Android workload: `dotnet workload install android`
- JDK 17 or later, and the Android SDK. Visual Studio / Rider install these for you. From the command line, run once:
  ```bash
  dotnet build src/RootBeer.Binding -t:InstallAndroidDependencies -f net10.0-android \
    -p:AndroidSdkDirectory="$HOME/android-sdk" -p:AcceptAndroidSDKLicenses=True
  export ANDROID_HOME="$HOME/android-sdk"
  ```
- Internet access to Maven Central on the first build (the AAR is cached afterwards). If you can't reach it, see [Offline builds](#offline-builds).

## Build

```bash
dotnet build RootBeer.Net.sln -c Release

# NuGet package -> artifacts/RootBeer.Binding.0.1.2.nupkg
dotnet pack src/RootBeer.Binding -c Release -o artifacts

# Run the sample on a connected device or emulator
dotnet build samples/RootBeer.Sample -t:Run
```

Or open `RootBeer.Net.sln` in Visual Studio / Rider and run `RootBeer.Sample`.

To use the library in your app, do one of these:
- reference the project: `<ProjectReference Include="path/to/RootBeer.Binding.csproj" />`
- push the `.nupkg` to your feed (or a local folder feed) and use `<PackageReference Include="RootBeer.Binding" Version="0.1.2" />`

Rename `PackageId` and `Authors` in the `.csproj` before publishing it anywhere public.

## Usage

### Quick verdict

```csharp
using Com.Scottyab.Rootbeer;

// Runs on a background thread. RootBeer's checks do disk I/O and spawn processes, so keep them off the UI thread.
bool rooted = await RootBeerChecker.IsRootedAsync();

// Also count a busybox binary as root (off by default: some stock ROMs ship busybox)
bool strict = await RootBeerChecker.IsRootedAsync(includeBusyBoxCheck: true);
```

### Every check, individually

```csharp
RootCheckReport report = await RootBeerChecker.RunAllChecksAsync();

if (report.IsRooted) { /* same verdict as RootBeer's isRooted() */ }

foreach (var check in report.Checks)
    Console.WriteLine($"{check.Name}: {check.Detected}");

// Or read the flags directly: report.SuBinary, report.MagiskBinary, report.RootManagementApps,
// report.RootCloakingApps, report.NativeLibraryLoaded, ...
```

All the checks run in one pass, so this costs the same as `isRooted()` and you also get the detail.

### The raw binding (same API as the Java library)

```csharp
var rootBeer = new RootBeer(context);          // any Android Context
rootBeer.SetLogging(false);

bool rooted   = rootBeer.IsRooted;             // blocking
bool withBb   = rootBeer.IsRootedWithBusyBoxCheck;
bool su       = rootBeer.CheckForSuBinary();
bool magisk   = rootBeer.CheckForMagiskBinary();
bool custom   = rootBeer.CheckForBinary("frida-server");
bool apps     = rootBeer.DetectRootManagementApps(new[] { "com.example.myrootapp" });

bool rooted2  = await rootBeer.IsRootedAsync();     // helper extension
var report    = await rootBeer.RunAllChecksAsync(); // helper extension
```

How Java names map to C#:

| Java | C# |
|---|---|
| `com.scottyab.rootbeer.RootBeer` | `Com.Scottyab.Rootbeer.RootBeer` |
| `isRooted()` | `IsRooted` (property) |
| `isRootedWithBusyBoxCheck()` | `IsRootedWithBusyBoxCheck` (property) |
| `detectRootManagementApps(String[])` | `DetectRootManagementApps(string[])` |
| `checkForBinary(String)` | `CheckForBinary(string)` |
| `setLogging(boolean)` | `SetLogging(bool)` |
| every other `checkX()` / `detectX()` | `CheckX()` / `DetectX()` |

**Logging:** RootBeer logs every check to logcat by default. The `RootBeerChecker` helpers turn this off unless you pass `enableLogging: true`, because the log shows an attacker exactly which checks fired. `new RootBeer(...)` keeps RootBeer's own default (logging on).

### .NET MAUI

In your MAUI app's `.csproj`, reference the binding only for the Android target:

```xml
<ItemGroup Condition="$(TargetFramework.Contains('-android'))">
  <PackageReference Include="RootBeer.Binding" Version="0.1.2" />
  <!-- or: <ProjectReference Include="..\RootBeer.Binding\RootBeer.Binding.csproj" /> -->
</ItemGroup>
```

Then call it from shared code behind `#if ANDROID`:

```csharp
public static class DeviceIntegrity
{
    public static Task<bool> IsRootedAsync() =>
#if ANDROID
        Com.Scottyab.Rootbeer.RootBeerChecker.IsRootedAsync();
#else
        Task.FromResult(false);
#endif
}
```

Add the `<queries>` block below to `Platforms/Android/AndroidManifest.xml`.

## Important: add `<queries>` to your manifest

Three checks (`DetectRootManagementApps`, `DetectPotentiallyDangerousApps`, `DetectRootCloakingApps`) ask Android's `PackageManager` whether specific apps are installed. When an app targets Android 11 (API 30) or later, the system hides other apps unless the manifest declares them. **Without this, those three checks always return `false`.**

Copy the `<queries>` block from [`samples/RootBeer.Sample/AndroidManifest.xml`](samples/RootBeer.Sample/AndroidManifest.xml) into your app's manifest, inside `<manifest>`. It lists the 48 package names RootBeer 0.1.2 looks for. Declaring specific packages doesn't need the `QUERY_ALL_PACKAGES` permission.

The binding doesn't inject this block into your app automatically. Like upstream RootBeer, it leaves that decision to you.

## Limitations (from upstream)

Root detection is a hint, not a guarantee. A rooted user controls the whole device, and RootBeer has well-documented bypasses (Magisk DenyList/Shamiko, Frida hooks and similar tools). Combine it with other signals. For anything security-critical, verify on your server with the [Play Integrity API](https://developer.android.com/google/play/integrity).

## Updating to a newer RootBeer

Change `<RootBeerVersion>` in `src/RootBeer.Binding/RootBeer.Binding.csproj`. It sets both the Maven artifact version and the NuGet package version. If upstream adds checks, also add them to `Additions/RootCheckReport.cs` and `RootBeerExtensions.RunAllChecks`, and regenerate the `<queries>` list if new package names were added.

## Offline builds

If your build machine can't reach Maven Central:

1. Download `rootbeer-lib-0.1.2.aar` from <https://repo1.maven.org/maven2/com/scottyab/rootbeer-lib/0.1.2/>.
2. Put it in `src/RootBeer.Binding/`.
3. In the `.csproj`, replace the `<AndroidMavenLibrary ... />` line with `<AndroidLibrary Include="rootbeer-lib-0.1.2.aar" />`.

## License

RootBeer is Copyright (C) 2015 Scott Alexander-Bown and Mat Rollings and licensed under the Apache License 2.0 (see `LICENSE`). The binding project and C# helpers here are released under the same license. This is an unofficial binding, not affiliated with the RootBeer authors.
