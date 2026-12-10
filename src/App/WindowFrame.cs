using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
namespace RelatePreview;

public partial class MainWindow
{
    HwndSource? chromeSource; IntPtr chromeHandle; int immersiveDarkResult;int cornerPreferenceResult;bool maximizePointerPressed;
    const int WmNcHitTest = 0x84, HtMaxButton = 9;
    [StructLayout(LayoutKind.Sequential)] struct NativePoint{public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)] struct MouseTrack { public int Size; public uint Flags; public IntPtr Window; public uint HoverTime; }
    [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]static extern IntPtr SetCapture(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool ReleaseCapture();
    [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr hwnd,ref NativePoint point);
    [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr hwnd,ref NativePoint point);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetSystemMenu(IntPtr hwnd, bool revert);
    [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref MouseTrack tracking);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect rect, int size);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int DwmGetIntegerAttribute(IntPtr hwnd,int attribute,out int value,int size);
    void InitializeWindowChrome()
    {
        SourceInitialized += (_, _) => { chromeHandle = new WindowInteropHelper(this).Handle; chromeSource = HwndSource.FromHwnd(chromeHandle); chromeSource.AddHook(ChromeWindowProc); int dark = 1; immersiveDarkResult = DwmSetWindowAttribute(chromeHandle, 20, ref dark, 4);int corners=2;cornerPreferenceResult=DwmSetWindowAttribute(chromeHandle,33,ref corners,4); };
        StateChanged += (_, _) => { bool maximized = WindowState == WindowState.Maximized; MaximizeGlyph.Text = maximized ? "\uE923" : "\uE922"; CaptionMaximize.ToolTip = maximized ? "Restore" : "Maximize"; AutomationProperties.SetName(CaptionMaximize, maximized ? "Restore window" : "Maximize window"); CaptionMaximize.Tag = null; if (!maximized) WindowRoot.Margin = new Thickness(0); if (maximized) Dispatcher.InvokeAsync(FitMaximizedToWorkArea, System.Windows.Threading.DispatcherPriority.Loaded); };
        Closed += (_, _) => { if (chromeSource is { IsDisposed: false }) chromeSource.RemoveHook(ChromeWindowProc); };
    }
    void FitMaximizedToWorkArea() { if (WindowState != WindowState.Maximized || chromeHandle == IntPtr.Zero) return; var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() }; if (GetMonitorInfo(MonitorFromWindow(chromeHandle, 2), ref monitor) && GetWindowRect(chromeHandle, out var outer)) { var dpi = VisualTreeHelper.GetDpi(this); WindowRoot.Margin = new Thickness(Math.Max(0, monitor.Work.Left - outer.Left) / dpi.DpiScaleX, Math.Max(0, monitor.Work.Top - outer.Top) / dpi.DpiScaleY, Math.Max(0, outer.Right - monitor.Work.Right) / dpi.DpiScaleX, Math.Max(0, outer.Bottom - monitor.Work.Bottom) / dpi.DpiScaleY); } }
    IntPtr ChromeWindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0x2E0 || message == 0x7E) Dispatcher.InvokeAsync(FitMaximizedToWorkArea, System.Windows.Threading.DispatcherPriority.Loaded);
        if (message == WmNcHitTest && CaptionMaximize.IsVisible && CaptionMaximize.IsEnabled) { long bits = lParam.ToInt64(); var screen = new Point(unchecked((short)(bits & 0xffff)), unchecked((short)((bits >> 16) & 0xffff))); var local = CaptionMaximize.PointFromScreen(screen); var windowPoint = PointFromScreen(screen); if (new Rect(CaptionMaximize.RenderSize).Contains(local) && (WindowState == WindowState.Maximized || windowPoint.Y >= 6)) { handled = true; return new IntPtr(HtMaxButton); } }
        if(message==0xA0&&wParam.ToInt64()==HtMaxButton){CaptionMaximize.Tag=maximizePointerPressed?"NativePressed":"NativeHover";var tracking=new MouseTrack{Size=Marshal.SizeOf<MouseTrack>(),Flags=0x12,Window=hwnd};TrackMouseEvent(ref tracking);handled=true;return IntPtr.Zero;}
        if((message==0xA1||message==0xA3)&&wParam.ToInt64()==HtMaxButton){maximizePointerPressed=true;CaptionMaximize.Tag="NativePressed";SetCapture(hwnd);handled=true;return IntPtr.Zero;}
        if((message==0xA2||message==0x202)&&maximizePointerPressed){long bits=lParam.ToInt64();var point=new NativePoint{X=unchecked((short)(bits&0xffff)),Y=unchecked((short)((bits>>16)&0xffff))};bool mapped=message!=0x202||ClientToScreen(hwnd,ref point);var local=mapped?CaptionMaximize.PointFromScreen(new Point(point.X,point.Y)):new Point(-1,-1);bool invoke=mapped&&new Rect(CaptionMaximize.RenderSize).Contains(local);maximizePointerPressed=false;CaptionMaximize.Tag=null;ReleaseCapture();if(invoke)MaximizeWindowClick(this,new RoutedEventArgs());handled=true;return IntPtr.Zero;}
        if(message==0x215){maximizePointerPressed=false;CaptionMaximize.Tag=null;}
        if(message==0x2A2&&!maximizePointerPressed)CaptionMaximize.Tag=null;
        return IntPtr.Zero;
    }
    void MinimizeWindowClick(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    void MaximizeWindowClick(object sender, RoutedEventArgs e) { if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this); else SystemCommands.MaximizeWindow(this); }
    void CloseWindowClick(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);
    static IntPtr ScreenPosition(Point point) => new(unchecked((long)((uint)(ushort)(short)Math.Round(point.X) | ((uint)(ushort)(short)Math.Round(point.Y) << 16))));
    Point CenterOnScreen(FrameworkElement element) => element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2));
    long NativeHit(Point screen) => SendMessageW(chromeHandle, WmNcHitTest, IntPtr.Zero, ScreenPosition(screen)).ToInt64();
    NativeRect FrameBounds() { if (DwmGetWindowAttribute(chromeHandle, 9, out var rect, Marshal.SizeOf<NativeRect>()) == 0) return rect; if (!GetWindowRect(chromeHandle, out rect)) throw new InvalidOperationException("Window bounds unavailable."); return rect; }
    async System.Threading.Tasks.Task SettleChrome() { await System.Threading.Tasks.Task.Delay(120); await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); UpdateLayout(); }
    public async System.Threading.Tasks.Task QualifyChrome(string output)
    {
        var checks = new Dictionary<string, bool>(); var observations = new Dictionary<string, object?>(); string? failure = null;
        try
        {
            await SettleChrome(); var chrome = WindowChrome.GetWindowChrome(this); checks["WindowChromeConfigured"] = chrome is not null && chrome.CaptionHeight == 100 && chrome.ResizeBorderThickness.Left == 6 && chrome.GlassFrameThickness == new Thickness(0);
            observations["dpi"] = new { VisualTreeHelper.GetDpi(this).DpiScaleX, VisualTreeHelper.GetDpi(this).DpiScaleY }; observations["immersiveDarkModeHResult"] = immersiveDarkResult;int cornerReadResult=DwmGetIntegerAttribute(chromeHandle,33,out int cornerValue,4);observations["cornerPreference"]=new{setHResult=cornerPreferenceResult,readHResult=cornerReadResult,value=cornerValue};checks["NativeRoundPreferenceAccepted"]=cornerPreferenceResult==0&&cornerReadResult==0&&cornerValue==2;
            var blank = PointToScreen(new Point(Width * .52, 42)); checks["HeaderNativeCaptionHit"] = NativeHit(blank) == 2; checks["MaximizeNativeSnapHit"] = NativeHit(CenterOnScreen(CaptionMaximize)) == HtMaxButton;
            checks["MinimizeClientHit"] = NativeHit(CenterOnScreen(CaptionMinimize)) == 1; checks["CloseClientHit"] = NativeHit(CenterOnScreen(CaptionClose)) == 1;
            checks["LeftResizeHit"] = NativeHit(PointToScreen(new Point(2, ActualHeight / 2))) == 10; checks["RightResizeHit"] = NativeHit(PointToScreen(new Point(ActualWidth - 2, ActualHeight / 2))) == 11; checks["TopResizeHit"] = NativeHit(PointToScreen(new Point(ActualWidth * .4, 2))) == 12;
            checks["SystemMenuPresent"] = GetSystemMenu(chromeHandle, false) != IntPtr.Zero; checks["LogoNavigationAligned"] = NavigationGeometryValid();
            var indicators = HeaderIndicators.TransformToAncestor(WindowRoot).TransformBounds(new Rect(HeaderIndicators.RenderSize)); var controls = CaptionControls.TransformToAncestor(WindowRoot).TransformBounds(new Rect(CaptionControls.RenderSize)); checks["IndicatorsDoNotOverlapControls"] = !indicators.IntersectsWith(controls);
            checks["CaptionNamesAndKeyboardFocus"] = AutomationProperties.GetName(CaptionClose) == "Close window" && AutomationProperties.GetName(CaptionMinimize) == "Minimize window" && CaptionMaximize.Focus() && CaptionMaximize.IsKeyboardFocused;
            var initialFrame = FrameBounds(); await CapturePolish(output + "-normal.png"); CaptionMaximize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await SettleChrome(); checks["MaximizeCommand"] = WindowState == WindowState.Maximized && IsZoomed(chromeHandle); checks["RestoreGlyphAndName"] = MaximizeGlyph.Text == "\uE923" && AutomationProperties.GetName(CaptionMaximize) == "Restore window";
            var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() }; if (!GetMonitorInfo(MonitorFromWindow(chromeHandle, 2), ref monitor)) throw new InvalidOperationException("Monitor work area unavailable."); var frame = FrameBounds(); observations["maximizedBounds"] = new { frame.Left, frame.Top, frame.Right, frame.Bottom }; observations["workArea"] = new { monitor.Work.Left, monitor.Work.Top, monitor.Work.Right, monitor.Work.Bottom }; var contentTop = WindowRoot.PointToScreen(new Point()); var contentBottom = WindowRoot.PointToScreen(new Point(WindowRoot.ActualWidth, WindowRoot.ActualHeight)); observations["maximizedContentBounds"] = new { left = contentTop.X, top = contentTop.Y, right = contentBottom.X, bottom = contentBottom.Y }; observations["maximizedClientInsets"] = WindowRoot.Margin; checks["MaximizedContentRespectsWorkArea"] = contentTop.X >= monitor.Work.Left - 2 && contentTop.Y >= monitor.Work.Top - 2 && contentBottom.X <= monitor.Work.Right + 2 && contentBottom.Y <= monitor.Work.Bottom + 2;
            await CapturePolish(output + "-maximized.png"); CaptionMaximize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await SettleChrome(); checks["RestoreCommand"] = WindowState == WindowState.Normal && !IsZoomed(chromeHandle); var restoredFrame = FrameBounds(); checks["RestorePreservesBounds"] = Math.Abs(restoredFrame.Left - initialFrame.Left) <= 2 && Math.Abs(restoredFrame.Top - initialFrame.Top) <= 2 && Math.Abs(restoredFrame.Right - initialFrame.Right) <= 2 && Math.Abs(restoredFrame.Bottom - initialFrame.Bottom) <= 2; checks["MaximizeGlyphAndName"] = MaximizeGlyph.Text == "\uE922" && AutomationProperties.GetName(CaptionMaximize) == "Maximize window";
            CaptionMinimize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await SettleChrome(); checks["MinimizeCommand"] = WindowState == WindowState.Minimized && IsIconic(chromeHandle); SystemCommands.RestoreWindow(this); await SettleChrome(); checks["RestoreFromMinimized"] = WindowState == WindowState.Normal && !IsIconic(chromeHandle);
            blank = PointToScreen(new Point(ActualWidth * .52, 42)); SendMessageW(chromeHandle, 0xA3, new IntPtr(2), ScreenPosition(blank)); await SettleChrome(); checks["NativeCaptionDoubleClick"] = WindowState == WindowState.Maximized; SystemCommands.RestoreWindow(this); await SettleChrome();
            Width = 1024; Height = 700; await SettleChrome(); indicators = HeaderIndicators.TransformToAncestor(WindowRoot).TransformBounds(new Rect(HeaderIndicators.RenderSize)); controls = CaptionControls.TransformToAncestor(WindowRoot).TransformBounds(new Rect(CaptionControls.RenderSize)); checks["MinimumSizeHeaderNoOverlap"] = !indicators.IntersectsWith(controls) && ActualWidth >= MinWidth && ActualHeight >= MinHeight; await CapturePolish(output + "-minimum.png"); Width = 1520; Height = 960; await SettleChrome();
            Point PressMaximize(){var point=CenterOnScreen(CaptionMaximize);SendMessageW(chromeHandle,0xA0,new IntPtr(HtMaxButton),ScreenPosition(point));SendMessageW(chromeHandle,0xA1,new IntPtr(HtMaxButton),ScreenPosition(point));return point;}
            void ReleaseMaximize(Point screen,bool client){var point=new NativePoint{X=(int)Math.Round(screen.X),Y=(int)Math.Round(screen.Y)};if(client&&!ScreenToClient(chromeHandle,ref point))throw new InvalidOperationException("Pointer coordinate mapping failed.");SendMessageW(chromeHandle,client?0x202:0xA2,client?IntPtr.Zero:new IntPtr(HtMaxButton),ScreenPosition(new Point(point.X,point.Y)));}
            var clickPoint=PressMaximize();checks["NativePointerPressCaptured"]=maximizePointerPressed;ReleaseMaximize(clickPoint,true);await SettleChrome();checks["NativePointerMaximizesOnce"]=WindowState==WindowState.Maximized&&IsZoomed(chromeHandle)&&!maximizePointerPressed;
            clickPoint=PressMaximize();ReleaseMaximize(clickPoint,true);await SettleChrome();checks["NativePointerRestoresOnce"]=WindowState==WindowState.Normal&&!IsZoomed(chromeHandle)&&!maximizePointerPressed;
            var beforeCancelled=WindowState;PressMaximize();ReleaseMaximize(PointToScreen(new Point(ActualWidth/2,ActualHeight/2)),true);await SettleChrome();checks["NativePointerReleaseOutsideCancels"]=WindowState==beforeCancelled&&!maximizePointerPressed;
            checks["RepeatedNativePointerCycles"]=true;for(int cycle=0;cycle<3;cycle++){clickPoint=PressMaximize();ReleaseMaximize(clickPoint,cycle%2==0);await SettleChrome();if(WindowState!=WindowState.Maximized)checks["RepeatedNativePointerCycles"]=false;clickPoint=PressMaximize();ReleaseMaximize(clickPoint,cycle%2!=0);await SettleChrome();if(WindowState!=WindowState.Normal)checks["RepeatedNativePointerCycles"]=false;}
            await CapturePolish(output+"-pointer-restored.png");
            bool closingSeen = false; System.ComponentModel.CancelEventHandler observer = (_, e) => { closingSeen = true; e.Cancel = true; }; Closing += observer; CaptionClose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await SettleChrome(); Closing -= observer; checks["CloseUsesCancellableClosingEvent"] = closingSeen && IsVisible;
        }
        catch (Exception ex) { failure = ex.ToString(); }
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!); System.IO.File.WriteAllText(output, JsonSerializer.Serialize(new { protocol = "wps.relate.chrome.qualification/0.1", status = failure is null && checks.Values.All(x => x) ? "PASS_LOCAL_CHROME" : "FAIL", checks, observations, failure, notRun = new[] { "Physical drag, border resizing, Alt+Space/Alt+F4 and right-click menu interaction", "Actual Windows 11 Snap flyout and zone placement; minimum width 1024 DIP limits narrow zones", "Physical DPI/multiple monitors/accessibility reader matrix", "Closing during real active model inference; existing Closing handler unchanged" }, scope = "Programmatic Win32/WPF checks on current monitor; no bridge/model operation; no gate promotion" }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
