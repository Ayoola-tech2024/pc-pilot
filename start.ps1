$host.UI.RawUI.WindowTitle = "PC Pilot Live Voice"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $dir "pc_pilot_host.exe"
$cs = Join-Path $dir "pc_pilot_host.cs"

# Single-instance guard: never spawn two talking PC Pilots at once
$existing = Get-Process -Name "pc_pilot_host" -ErrorAction SilentlyContinue
if ($existing) {
    Write-Host "PC Pilot is already running (PID $($existing[0].Id))." -ForegroundColor Yellow
    Write-Host "Look at the top-center of your screen for the glass Dynamic Island." -ForegroundColor DarkGray
    Pause
    exit 0
}

if (-not (Test-Path $exe)) {
    Write-Host "First run: compiling pc_pilot_host.exe..." -ForegroundColor Cyan
    $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $wpf = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF"
    & $csc /nologo /target:exe /optimize+ /out:"$exe" `
        /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll `
        /r:"$wpf\UIAutomationClient.dll" /r:"$wpf\UIAutomationTypes.dll" /r:"$wpf\WindowsBase.dll" `
        "$cs"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to compile pc_pilot_host.exe" -ForegroundColor Red
        Pause
        exit 1
    }
}

Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host "  PC Pilot v1.5  (Jarvis Mode + Strip Tabs + Real Audit)" -ForegroundColor White
Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host "  Drag the glass island anywhere (double-click to re-center)!" -ForegroundColor Green
Write-Host "  F7 = Live Vision | F8 = Echo Guard | F9 = Mute | 2xEsc = Stop" -ForegroundColor DarkGray
Write-Host "  quit = Exit" -ForegroundColor DarkGray
Write-Host ""

Set-Location $dir
node (Join-Path $dir "pc-pilot.mjs")
Write-Host ""
Write-Host "PC Pilot closed." -ForegroundColor DarkGray
Pause
