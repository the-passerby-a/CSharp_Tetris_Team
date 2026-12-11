$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32 {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int hh, bool repaint);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
"@

$root = 'D:\CSharp_Tetris_Team'
$exe = Join-Path $root 'publish\Tetris.Wpf.exe'
$out = Join-Path $root '报告写作文档\图片素材'
New-Item -ItemType Directory -Force -Path $out | Out-Null

function Start-Game {
  $p = Start-Process -FilePath $exe -PassThru
  for ($i = 0; $i -lt 100; $i++) {
    Start-Sleep -Milliseconds 150
    $p.Refresh()
    if ($p.MainWindowHandle -ne [IntPtr]::Zero) { break }
  }
  Start-Sleep -Milliseconds 900
  $h = $p.MainWindowHandle
  [Win32]::ShowWindow($h, 9) | Out-Null
  [Win32]::MoveWindow($h, 60, 40, 940, 760, $true) | Out-Null
  Start-Sleep -Milliseconds 400
  [Win32]::SetForegroundWindow($h) | Out-Null
  Start-Sleep -Milliseconds 400
  return $p
}

function Save-Shot($proc, $name) {
  $h = $proc.MainWindowHandle
  $r = New-Object Win32+RECT
  [Win32]::GetWindowRect($h, [ref]$r) | Out-Null
  $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
  $bmp = New-Object System.Drawing.Bitmap $w, $hh
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($r.Left, $r.Top, 0, 0, (New-Object System.Drawing.Size $w, $hh))
  $g.Dispose()
  $path = Join-Path $out $name
  $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
  Write-Output "saved $name ($w x $hh)"
}

function Send-Keys($proc, $keys, $delay) {
  [Win32]::SetForegroundWindow($proc.MainWindowHandle) | Out-Null
  Start-Sleep -Milliseconds 120
  [System.Windows.Forms.SendKeys]::SendWait($keys)
  if ($delay) { Start-Sleep -Milliseconds $delay }
}

function Invoke-ByName($proc, $name) {
  Add-Type -AssemblyName UIAutomationClient
  Add-Type -AssemblyName UIAutomationTypes
  $rootEl = [System.Windows.Automation.AutomationElement]::FromHandle($proc.MainWindowHandle)
  $cond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)
  $el = $rootEl.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
  if ($null -eq $el) { throw "button not found: $name" }
  $pat = $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
  $pat.Invoke()
}

# clean save state
$save = Join-Path $root 'publish\Save\Default'
if (Test-Path $save) { Remove-Item $save -Recurse -Force }

# --- 1. start screen ---
$p = Start-Game
Save-Shot $p '01-start.png'

# --- 2. mid game ---
Send-Keys $p '{ENTER}' 400
$moves = @('{LEFT}','{LEFT}',' ','{RIGHT}','{RIGHT}','{RIGHT}',' ','{LEFT}','{RIGHT}','{UP}',' ','{RIGHT}','{RIGHT}',' ','{LEFT}','{LEFT}','{LEFT}','{UP}',' ','{LEFT}','{RIGHT}','{RIGHT}','{UP}',' ','{LEFT}','{LEFT}','{UP}',' ','{RIGHT}','{RIGHT}','{UP}',' ','{LEFT}','{RIGHT}','{UP}',' ')
foreach ($m in $moves) { Send-Keys $p $m 90 }
Start-Sleep -Milliseconds 600
Save-Shot $p '02-gameplay.png'

# --- 3. paused ---
Send-Keys $p 'p' 500
Save-Shot $p '03-paused.png'
Send-Keys $p 'p' 300

# --- 4. game over ---
for ($i = 0; $i -lt 45; $i++) { Send-Keys $p ' ' 45 }
Start-Sleep -Milliseconds 900
Save-Shot $p '04-gameover.png'

# --- 5. second and third rounds, then leaderboard ---
for ($round = 0; $round -lt 2; $round++) {
  Send-Keys $p 'r' 300
  for ($i = 0; $i -lt 18; $i++) { Send-Keys $p '{LEFT}' 30; Send-Keys $p ' ' 40 }
  for ($i = 0; $i -lt 22; $i++) { Send-Keys $p ' ' 45 }
  Start-Sleep -Milliseconds 700
}
Start-Sleep -Milliseconds 800
$lbName = [string]([char]0x5386 + [char]0x53F2 + [char]0x6392 + [char]0x884C + [char]0x699C)
Invoke-ByName $p $lbName
Start-Sleep -Milliseconds 1400
Save-Shot $p '05-leaderboard.png'
$backName = [string]([char]0x8FD4 + [char]0x56DE + [char]0x6E38 + [char]0x620F)
try { Invoke-ByName $p $backName } catch { Send-Keys $p '{ESC}' 200 }
Start-Sleep -Milliseconds 500
$p.CloseMainWindow() | Out-Null
Start-Sleep -Milliseconds 800
if (-not $p.HasExited) { $p.Kill() }

# --- 6. corrupt save on startup ---
Set-Content -Path (Join-Path $save 'highscore.xml') -Value 'this is not xml' -Encoding ASCII
$p2 = Start-Game
Start-Sleep -Milliseconds 1200
Save-Shot $p2 '06-corrupt-save.png'
$p2.CloseMainWindow() | Out-Null
Start-Sleep -Milliseconds 800
if (-not $p2.HasExited) { $p2.Kill() }

Write-Output 'DONE'
