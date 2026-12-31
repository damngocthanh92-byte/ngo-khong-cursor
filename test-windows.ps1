$ErrorActionPreference = "Stop"

if (-not $IsWindows -and $env:OS -ne "Windows_NT") {
    throw "This UI smoke test must run on Windows."
}

$exe = if ($args.Count -gt 0) { $args[0] } else {
    Join-Path $PSScriptRoot "publish\SunWukongCursor.exe"
}
if (-not (Test-Path $exe)) { throw "Application executable not found: $exe" }

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class CursorSmokeTestNative {
    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)]
    public struct CursorInfo {
        public int Size;
        public int Flags;
        public IntPtr Cursor;
        public Point Position;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string className, string windowName);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extraInfo);
}
'@

function Get-ActiveCursorHandle {
    $info = [CursorSmokeTestNative+CursorInfo]::new()
    $info.Size = [System.Runtime.InteropServices.Marshal]::SizeOf($info)
    if (-not [CursorSmokeTestNative]::GetCursorInfo([ref]$info)) {
        throw "GetCursorInfo failed."
    }
    return $info.Cursor
}

$process = $null
$cursorApplied = $false
try {
    $originalCursor = Get-ActiveCursorHandle
    $process = Start-Process -FilePath $exe -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    while ([DateTime]::UtcNow -lt $deadline) {
        $process.Refresh()
        if ($process.HasExited) { throw "Application exited during startup (code $($process.ExitCode))." }
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) { break }
        Start-Sleep -Milliseconds 200
    }
    if ($process.MainWindowHandle -eq [IntPtr]::Zero) { throw "Main window did not appear within 20 seconds." }

    $window = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, "ToggleButton")
    $button = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($null -eq $button) { throw "Could not locate the cursor-toggle button through UI Automation." }
    $invoke = $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $invoke.Invoke()
    $cursorApplied = $true

    Start-Sleep -Milliseconds 300
    $cursorInfo = [CursorSmokeTestNative+CursorInfo]::new()
    $cursorInfo.Size = [System.Runtime.InteropServices.Marshal]::SizeOf($cursorInfo)
    if (-not [CursorSmokeTestNative]::GetCursorInfo([ref]$cursorInfo)) { throw "GetCursorInfo failed after enabling." }
    $currentPosition = $cursorInfo.Position
    [void][CursorSmokeTestNative]::SetCursorPos($currentPosition.X + 1, $currentPosition.Y)
    Start-Sleep -Milliseconds 150
    $customCursor = Get-ActiveCursorHandle
    if ($customCursor -eq $originalCursor) { throw "The system cursor did not change after enabling the feature." }

    $rect = [CursorSmokeTestNative+Rect]::new()
    if (-not [CursorSmokeTestNative]::GetWindowRect($process.MainWindowHandle, [ref]$rect)) {
        throw "Could not locate the application window for the click test."
    }
    $clickX = $rect.Left + 190
    $clickY = $rect.Top + 320
    [void][CursorSmokeTestNative]::SetCursorPos($clickX, $clickY)
    Start-Sleep -Milliseconds 100
    [CursorSmokeTestNative]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [CursorSmokeTestNative]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 100
    $strikeOverlay = [CursorSmokeTestNative]::FindWindow($null, "SunWukongStrikeOverlay")
    if ($strikeOverlay -eq [IntPtr]::Zero -or -not [CursorSmokeTestNative]::IsWindowVisible($strikeOverlay)) {
        throw "The click did not show the staff-swing overlay."
    }

    $button = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $cursorApplied = $false
    [void][CursorSmokeTestNative]::SetCursorPos($currentPosition.X + 2, $currentPosition.Y)
    Start-Sleep -Milliseconds 300
    if ((Get-ActiveCursorHandle) -eq $customCursor) { throw "The system cursor was not restored after disabling the feature." }

    $process.CloseMainWindow() | Out-Null
    if (-not $process.WaitForExit(5000)) { throw "Application did not exit after a normal close request." }
    Write-Host "PASS: WPF window opened; cursor changed and restored; a click displayed the staff-swing overlay; app closed cleanly."
}
finally {
    if ($cursorApplied) {
        [void][CursorSmokeTestNative]::SystemParametersInfo(0x0057, 0, [IntPtr]::Zero, 0)
    }
    if ($null -ne $process -and -not $process.HasExited) {
        $process.CloseMainWindow() | Out-Null
        if (-not $process.WaitForExit(5000)) { Stop-Process -Id $process.Id -Force }
    }
}
