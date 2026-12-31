using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace SunWukongCursor;

public partial class MainWindow : Window
{
    private const uint SPI_SETCURSORS = 0x0057;
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly DispatcherTimer _idleTimer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private Point _lastPoint;
    private DateTime _lastMove = DateTime.UtcNow;
    private DateTime _lastClick = DateTime.MinValue;
    private CharacterState _lastState = CharacterState.Idle;
    private bool _enabled;
    private bool _changingStartup;
    private WukongOverlay? _overlay;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int cx, int cy, uint flags);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll")]
    private static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    private static readonly uint[] CursorIds = [32512, 32513, 32514, 32515, 32516,
        32640, 32641, 32642, 32643, 32644, 32645, 32646, 32647, 32648, 32649, 32650, 32651, 32671, 32672];
    private const uint IMAGE_CURSOR = 2, LR_LOADFROMFILE = 0x0010;
    private string? _cursorPath;
    private string? _currentCursorPath;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    public MainWindow()
    {
        InitializeComponent();
        _pollTimer.Tick += PollCursor;
        _idleTimer.Tick += (_, _) => SetState(CharacterState.Point);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _changingStartup = true;
        StartupCheck.IsChecked = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")
            ?.GetValue("SunWukongCursor") is string;
        _changingStartup = false;
    }

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_enabled) DisableWukong(); else EnableWukong();
    }

    private void EnableWukong()
    {
        try
        {
            _cursorPath = EnsureCursorFiles();
            _currentCursorPath = _cursorPath;
            ApplyCursors(_cursorPath);
            _enabled = true;
            _lastPoint = GetCurrentPoint();
            _lastMove = DateTime.UtcNow;
            _pollTimer.Start();
            _idleTimer.Start();
            ToggleButton.Content = "↩   Hoàn nguyên con trỏ";
            ToggleButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(231, 236, 244));
            ToggleButton.BorderBrush = ToggleButton.Background;
            StatusLabel.Text = "ĐANG ĐỒNG HÀNH";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể bật con trỏ Ngộ Không.\n\n{ex.Message}", "Có lỗi xảy ra",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DisableWukong()
    {
        _pollTimer.Stop();
        _idleTimer.Stop();
        _overlay?.Close();
        _overlay = null;
        RestoreCursors();
        _enabled = false;
        ToggleButton.Content = "✦   Triệu hồi Tôn Ngộ Không";
        ToggleButton.Background = (System.Windows.Media.Brush)FindResource("Gold");
        ToggleButton.BorderBrush = ToggleButton.Background;
        StatusLabel.Text = "ĐANG TẮT";
        SetState(CharacterState.Idle);
    }

    private void PollCursor(object? sender, EventArgs e)
    {
        if (!_enabled) return;
        var current = GetCurrentPoint();
        var now = DateTime.UtcNow;
        var distance = Math.Sqrt(Math.Pow(current.X - _lastPoint.X, 2) + Math.Pow(current.Y - _lastPoint.Y, 2));
        if (distance > 2)
        {
            var speed = distance / Math.Max((now - _lastMove).TotalSeconds, 0.016);
            _lastPoint = current;
            _lastMove = now;
            _idleTimer.Stop();
            if (speed > 850) SetState(CharacterState.Fly);
            else { SetState(CharacterState.Point); _idleTimer.Start(); }
        }
        else if ((GetAsyncKeyState(0x01) & 0x8000) != 0 && (now - _lastClick).TotalMilliseconds > 350)
        {
            _lastClick = now;
            _overlay ??= new WukongOverlay();
            _overlay?.Strike();
            SetState(CharacterState.Strike);
        }
        else if ((now - _lastMove).TotalMilliseconds > 280 && _lastState == CharacterState.Fly)
        {
            SetState(CharacterState.Point);
            _idleTimer.Start();
        }
    }

    private Point GetCurrentPoint()
    {
        GetCursorPos(out var p);
        return new Point(p.X, p.Y);
    }

    private void SetState(CharacterState state)
    {
        _lastState = state;
        PreviewCharacter.State = state;
        if (_overlay != null) _overlay.Character.State = state;
        var desiredCursor = state == CharacterState.Fly && _cursorPath != null
            ? Path.Combine(Path.GetDirectoryName(_cursorPath)!, "wukong-fly.cur")
            : _cursorPath;
        if (_enabled && desiredCursor != null && desiredCursor != _currentCursorPath)
        {
            ApplyCursors(desiredCursor);
            _currentCursorPath = desiredCursor;
        }
        PreviewCaption.Text = state switch
        {
            CharacterState.Fly => "Mây vàng xuất phát!",
            CharacterState.Point => "Gậy Như Ý chỉ lối",
            CharacterState.Strike => "Gậy Như Ý!",
            _ => "Sẵn sàng xuất phát"
        };
    }

    private static string EnsureCursorFiles()
    {
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunWukongCursor");
        Directory.CreateDirectory(appData);
        var path = Path.Combine(appData, "wukong-point.cur");
        var flyPath = Path.Combine(appData, "wukong-fly.cur");
        File.WriteAllBytes(path, CreateAniFrame(CharacterState.Point));
        File.WriteAllBytes(flyPath, CreateAniFrame(CharacterState.Fly));
        return path;
    }

    private static byte[] CreateAniFrame(CharacterState state)
    {
        const int size = 64;
        var drawing = new WukongDrawing { Width = size, Height = size, State = state };
        drawing.Measure(new Size(size, size));
        drawing.Arrange(new Rect(0, 0, size, size));
        var visual = new System.Windows.Media.DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new Rect(0, 0, size, size));
            dc.PushTransform(new System.Windows.Media.ScaleTransform(size / 250d, size / 250d));
            if (state == CharacterState.Fly)
            {
                var gold = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(242,184,75));
                dc.DrawEllipse(gold, null, new Point(116,124),24,34);
                dc.DrawLine(new System.Windows.Media.Pen(gold,7),new Point(105,114),new Point(78,138));
                dc.DrawLine(new System.Windows.Media.Pen(gold,7),new Point(132,115),new Point(152,139));
                dc.DrawEllipse(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(249,201,107)),null,new Point(120,169),68,21);
                dc.DrawEllipse(gold,null,new Point(116,79),30,31);
                dc.DrawEllipse(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(230,161,105)),null,new Point(116,90),21,24);
                dc.DrawEllipse(new System.Windows.Media.BrushConverter().ConvertFromString("#292227") as System.Windows.Media.Brush,null,new Point(108,89),3,4);
                dc.DrawEllipse(new System.Windows.Media.BrushConverter().ConvertFromString("#292227") as System.Windows.Media.Brush,null,new Point(124,89),3,4);
                dc.DrawLine(new System.Windows.Media.Pen(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255,213,112)),8),new Point(137,105),new Point(181,73));
                dc.DrawEllipse(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(189,64,51)),null,new Point(181,73),8,7);
            }
            else
            {
                var gold = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(242,184,75));
                dc.DrawEllipse(gold,null,new Point(122,170),27,39);
                dc.DrawEllipse(gold,null,new Point(122,116),30,31);
                dc.DrawEllipse(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(230,161,105)),null,new Point(122,127),21,24);
                var dark = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(41,34,39));
                dc.DrawEllipse(dark,null,new Point(114,126),3,4); dc.DrawEllipse(dark,null,new Point(130,126),3,4);
                dc.DrawLine(new System.Windows.Media.Pen(gold,7),new Point(102,168),new Point(89,155));
                dc.DrawLine(new System.Windows.Media.Pen(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255,213,112)),5),new Point(89,155),new Point(56,141));
                dc.DrawLine(new System.Windows.Media.Pen(dark,8),new Point(109,199),new Point(105,215));
                dc.DrawLine(new System.Windows.Media.Pen(dark,8),new Point(136,199),new Point(140,215));
            }
            dc.Pop();
        }
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(size,size,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[size * size * 4];
        bitmap.CopyPixels(pixels,size*4,0);
        var xor = new byte[size * size * 4];
        for (var i=0;i<pixels.Length;i+=4)
        {
            var a=pixels[i+3];
            if(a==0) { pixels[i]=pixels[i+1]=pixels[i+2]=255; }
            else { pixels[i]=(byte)Math.Min(255,pixels[i]*255/a); pixels[i+1]=(byte)Math.Min(255,pixels[i+1]*255/a); pixels[i+2]=(byte)Math.Min(255,pixels[i+2]*255/a); }
        }
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);
        writer.Write((ushort)0); writer.Write((ushort)2); writer.Write((ushort)1);
        writer.Write((byte)size); writer.Write((byte)size); writer.Write((byte)0); writer.Write((byte)0);
        writer.Write((ushort)(state == CharacterState.Point ? 14 : 32));
        writer.Write((ushort)(state == CharacterState.Point ? 36 : 42));
        writer.Write(40 + pixels.Length + xor.Length);
        writer.Write(22);
        writer.Write(40); writer.Write(size); writer.Write(size*2); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length + size*8); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        for (var y=size-1;y>=0;y--) writer.Write(pixels,y*size*4,size*4);
        for (var y=size-1;y>=0;y--) for(var x=0;x<size;x++) { var p=(y*size+x)*4; var opaque=pixels[p+3]>128; var bit=(byte)(0x80>>(x%8)); if(!opaque) xor[y*8+x/8]|=bit; }
        writer.Write(xor);
        var body=output.ToArray();
        var file=new byte[6+body.Length];
        BitConverter.GetBytes((ushort)0).CopyTo(file,0); BitConverter.GetBytes((ushort)2).CopyTo(file,2); BitConverter.GetBytes((ushort)1).CopyTo(file,4); body.CopyTo(file,6);
        return file;
    }

    private static void ApplyCursors(string path)
    {
        foreach (var id in CursorIds)
        {
            var cursor = LoadImage(IntPtr.Zero, path, IMAGE_CURSOR, 0, 0, LR_LOADFROMFILE);
            if (cursor == IntPtr.Zero || !SetSystemCursor(cursor, id))
            {
                if (cursor != IntPtr.Zero) DestroyCursor(cursor);
                RestoreCursors();
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows không thể nạp bộ con trỏ hoạt ảnh.");
            }
        }
    }

    private static void RestoreCursors()
    {
        if (!SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows không thể khôi phục con trỏ mặc định.");
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_changingStartup || StartupCheck.IsChecked is null) return;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (StartupCheck.IsChecked == true)
            key.SetValue("SunWukongCursor", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("SunWukongCursor", false);
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_enabled) DisableWukong();
    }
}

internal sealed class WukongOverlay : Window
{
    private readonly DispatcherTimer _visibilityTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    public WukongDrawing Character { get; } = new();
    private DateTime _strikeEnd;
    private bool _shown;
    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative { public int X, Y; }
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointNative point);

    public WukongOverlay()
    {
        Title = "SunWukongStrikeOverlay";
        Width = 112; Height = 112;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        IsHitTestVisible = false;
        Content = Character;
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = Native.GetWindowLongPtr(handle, -20).ToInt64() | 0x80 | 0x80000 | 0x20 | 0x08000000;
            Native.SetWindowLongPtr(handle, -20, new IntPtr(style));
        };
        _visibilityTimer.Tick += (_, _) =>
        {
            if (DateTime.UtcNow < _strikeEnd)
            {
                if (!_shown) { Show(); _shown = true; }
                return;
            }
            if (_shown) { Hide(); _shown = false; }
        };
        _visibilityTimer.Start();
    }

    public void Strike()
    {
        _strikeEnd = DateTime.UtcNow.AddMilliseconds(380);
        Character.State = CharacterState.Strike;
        if (GetCursorPos(out var point))
        {
            Left = point.X - Width / 2;
            Top = point.Y - Height / 2;
        }
        if (!_shown) { Show(); _shown = true; }
    }

    protected override void OnClosed(EventArgs e)
    {
        _visibilityTimer.Stop();
        base.OnClosed(e);
    }

}

internal static class Native
{
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] internal static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
}
