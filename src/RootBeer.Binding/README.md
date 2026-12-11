# RootBeer.Binding

An unofficial .NET for Android binding of [RootBeer](https://github.com/scottyab/rootbeer) 0.1.2, the Android root-detection library by Scott Alexander-Bown and Mat Rollings. It works in .NET Android and .NET MAUI (Android target) apps.

```csharp
using Com.Scottyab.Rootbeer;

// Quick verdict, run off the UI thread
bool rooted = await RootBeerChecker.IsRootedAsync();

// Every check, individually
RootCheckReport report = await RootBeerChecker.RunAllChecksAsync();
foreach (var check in report.Checks)
    Console.WriteLine($"{check.Name}: {check.Detected}");

// The raw binding: same API as the Java library
var rootBeer = new RootBeer(context);
bool su = rootBeer.CheckForSuBinary();
```

**Android 11+:** add a `<queries>` block that lists RootBeer's package names to your app's `AndroidManifest.xml`. Without it, the `Detect...Apps` checks always return `false`. You can copy the list from the sample app in the source repository.

Root detection only gives an indication; it can be bypassed. For anything security-critical, also use the Play Integrity API.

Apache License 2.0.
