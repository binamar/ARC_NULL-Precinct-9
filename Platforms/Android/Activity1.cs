using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using ArcNull.Core;
using Microsoft.Xna.Framework;

namespace ArcNull;

[Activity(
    Label = "@string/app_name",
    MainLauncher = true,
    Icon = "@drawable/icon",
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation |
                           ConfigChanges.Keyboard |
                           ConfigChanges.KeyboardHidden |
                           ConfigChanges.ScreenSize |
                           ConfigChanges.ScreenLayout |
                           ConfigChanges.UiMode)]
public class Activity1 : AndroidGameActivity
{
    private ArcNullGame? _game;
    private View? _view;
    private static bool _handlersRegistered;

    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);

        string filesDir = FilesDir?.AbsolutePath
                          ?? System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData);
        CrashDiagnostics.Initialize(filesDir);
        RegisterGlobalExceptionHandlers();

        try
        {
            if (CrashDiagnostics.HasPendingCrashReport || CrashDiagnostics.PreviousBootAbortedSilently())
            {
                ShowCrashReportScreen(CrashDiagnostics.ReadPendingReport());
                return;
            }

            LaunchGame();
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordException("Activity1.OnCreate", ex);
            ShowCrashReportScreen(CrashDiagnostics.ReadPendingReport());
        }
    }

    private void LaunchGame()
    {
        CrashDiagnostics.StartNewBootTrace();
        CrashDiagnostics.LogStep("[01] OnCreate LaunchGame start");

        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);

        CrashDiagnostics.LogStep("[02] Creating ArcNullGame instance");
        _game = new ArcNullGame();

        CrashDiagnostics.LogStep("[03] Resolving MonoGame View & SetContentView");
        _view = _game.Services.GetService(typeof(View)) as View;
        if (_view == null)
        {
            throw new InvalidOperationException("MonoGame failed to provide an Android View service (Services.GetService(typeof(View)) returned null).");
        }

        SetContentView(_view);
        ApplyImmersiveFullscreenSafe();

        CrashDiagnostics.LogStep("[04] Calling _game.Run()");
        _game.Run();
    }

    private void RegisterGlobalExceptionHandlers()
    {
        if (_handlersRegistered) return;
        _handlersRegistered = true;

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            CrashDiagnostics.RecordException("AppDomain.UnhandledException", e.ExceptionObject as Exception);
        };

        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
        {
            CrashDiagnostics.RecordException("AndroidEnvironment.UnhandledExceptionRaiser", e.Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            CrashDiagnostics.RecordException("TaskScheduler.UnobservedTaskException", e.Exception);
        };
    }

    private void ShowCrashReportScreen(string reportText)
    {
        var root = new LinearLayout(this)
        {
            Orientation = Android.Widget.Orientation.Vertical
        };
        root.SetBackgroundColor(Android.Graphics.Color.ParseColor("#0B101B"));
        root.SetPadding(36, 36, 36, 36);

        var header = new TextView(this)
        {
            Text = "ARC_NULL // DIAGNOSTIC RECOVERY LOG",
            TextSize = 18f
        };
        header.SetTextColor(Android.Graphics.Color.ParseColor("#00E5FF"));
        root.AddView(header);

        var buttonRow = new LinearLayout(this)
        {
            Orientation = Android.Widget.Orientation.Horizontal
        };
        buttonRow.SetPadding(0, 16, 0, 16);

        var copyBtn = new Button(this) { Text = "COPY LOG" };
        copyBtn.Click += (_, _) =>
        {
            var clipboard = GetSystemService(ClipboardService) as ClipboardManager;
            if (clipboard != null)
            {
                clipboard.PrimaryClip = ClipData.NewPlainText("ARC_NULL Crash Log", reportText);
                Toast.MakeText(this, "Diagnostic log copied to clipboard", ToastLength.Short)?.Show();
            }
        };

        var retryBtn = new Button(this) { Text = "CLEAR LOG & LAUNCH GAME" };
        retryBtn.Click += (_, _) =>
        {
            CrashDiagnostics.ClearCrashReport();
            try
            {
                LaunchGame();
            }
            catch (Exception ex)
            {
                CrashDiagnostics.RecordException("RetryLaunch", ex);
                ShowCrashReportScreen(CrashDiagnostics.ReadPendingReport());
            }
        };

        buttonRow.AddView(copyBtn);
        buttonRow.AddView(retryBtn);
        root.AddView(buttonRow);

        var scroll = new ScrollView(this);
        var logView = new TextView(this)
        {
            Text = reportText,
            TextSize = 12f
        };
        logView.SetTextColor(Android.Graphics.Color.ParseColor("#E6F2FF"));
        logView.SetTextIsSelectable(true);
        scroll.AddView(logView);

        root.AddView(scroll, new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.MatchParent));

        SetContentView(root);
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus && _view != null)
        {
            ApplyImmersiveFullscreenSafe();
        }
    }

    private void ApplyImmersiveFullscreenSafe()
    {
        if (Window == null) return;
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                Window.SetDecorFitsSystemWindows(false);
                var controller = Window.InsetsController;
                if (controller != null)
                {
                    controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                    controller.Hide(WindowInsets.Type.SystemBars());
                }
            }
            else
            {
#pragma warning disable CA1422
                var uiOptions =
                    SystemUiFlags.LayoutStable |
                    SystemUiFlags.LayoutHideNavigation |
                    SystemUiFlags.LayoutFullscreen |
                    SystemUiFlags.HideNavigation |
                    SystemUiFlags.Fullscreen |
                    SystemUiFlags.ImmersiveSticky;
                Window.DecorView.SystemUiVisibility = (StatusBarVisibility)uiOptions;
#pragma warning restore CA1422
            }
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordSubsystemError("ImmersiveUI", ex);
        }
    }
}
