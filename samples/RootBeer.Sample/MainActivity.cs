using Android.App;
using Android.Graphics;
using Android.OS;
using Android.Widget;
using Com.Scottyab.Rootbeer;

namespace RootBeerSample;

[Activity(Label = "@string/app_name", MainLauncher = true, Exported = true)]
public class MainActivity : Activity
{
    static readonly Color DetectedColor = Color.Rgb(0xC6, 0x28, 0x28);
    static readonly Color ClearColor = Color.Rgb(0x2E, 0x7D, 0x32);

    Button _checkButton = null!;
    TextView _verdict = null!;
    LinearLayout _results = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var padding = Dp(16);
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        layout.SetPadding(padding, padding, padding, padding);

        _checkButton = new Button(this) { Text = "Run root checks" };
        _checkButton.Click += OnCheckClicked;
        layout.AddView(_checkButton);

        _verdict = new TextView(this) { TextSize = 24 };
        _verdict.SetPadding(0, padding, 0, padding);
        layout.AddView(_verdict);

        _results = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var scroll = new ScrollView(this);
        scroll.AddView(_results);
        layout.AddView(scroll);

        SetContentView(layout);
    }

    async void OnCheckClicked(object? sender, EventArgs e)
    {
        _checkButton.Enabled = false;
        _verdict.Text = "Checking…";
        _verdict.SetTextColor(Color.Gray);
        _results.RemoveAllViews();

        try
        {
            // Runs the checks on a background thread and resumes here on the UI thread.
            // For just the verdict: bool rooted = await RootBeerChecker.IsRootedAsync();
            var report = await RootBeerChecker.RunAllChecksAsync();
            ShowReport(report);
        }
        catch (Exception ex)
        {
            _verdict.Text = $"Check failed: {ex.Message}";
        }
        finally
        {
            _checkButton.Enabled = true;
        }
    }

    void ShowReport(RootCheckReport report)
    {
        _verdict.Text = report.IsRooted ? "Root detected" : "No root detected";
        _verdict.SetTextColor(report.IsRooted ? DetectedColor : ClearColor);

        foreach (var check in report.Checks)
        {
            var mark = check.Detected ? "✗" : "✓";
            var note = check.CountsTowardIsRooted ? "" : "  (not part of isRooted)";
            var row = new TextView(this) { Text = $"{mark}  {check.Name}{note}", TextSize = 16 };
            row.SetTextColor(check.Detected ? DetectedColor : ClearColor);
            row.SetPadding(0, Dp(4), 0, Dp(4));
            _results.AddView(row);
        }

        if (!report.NativeLibraryLoaded)
        {
            _results.AddView(new TextView(this)
            {
                Text = "Native library did not load, so checkForRootNative could not run.",
            });
        }
    }

    int Dp(int value) => (int)(value * (Resources?.DisplayMetrics?.Density ?? 1f) + 0.5f);
}
