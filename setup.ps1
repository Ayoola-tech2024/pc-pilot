$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF"
$exe = Join-Path $dir "pc_pilot_host.exe"
$cs = Join-Path $dir "pc_pilot_host.cs"
$launcher = Join-Path $dir "start.ps1"

Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "  PC Pilot Setup (Windows Live Voice Agent)" -ForegroundColor White
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host ""

# 1. Check Node.js
$node = Get-Command node -ErrorAction SilentlyContinue
if (-not $node) {
    Write-Host "ERROR: Node.js 22+ is required. Install it from https://nodejs.org/" -ForegroundColor Red
    exit 1
}
$nodeVer = (& node -v).Trim()
Write-Host "[ok] Node.js $nodeVer" -ForegroundColor Green

# 2. Check built-in C# compiler
if (-not (Test-Path $csc)) {
    Write-Host "ERROR: .NET Framework 4 C# compiler not found at $csc" -ForegroundColor Red
    exit 1
}
Write-Host "[ok] Built-in csc.exe found" -ForegroundColor Green

# 3. Compile native helper
Write-Host "Compiling pc_pilot_host.exe..." -ForegroundColor Cyan
Get-Process -Name "pc_pilot_host" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
& $csc /nologo /target:exe /optimize+ /out:"$exe" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll `
    /r:"$wpf\UIAutomationClient.dll" /r:"$wpf\UIAutomationTypes.dll" /r:"$wpf\WindowsBase.dll" `
    "$cs"
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $exe)) {
    Write-Host "ERROR: Failed to compile pc_pilot_host.exe" -ForegroundColor Red
    exit 1
}
Write-Host "[ok] Compiled pc_pilot_host.exe ($([Math]::Round((Get-Item $exe).Length / 1024, 1)) KB)" -ForegroundColor Green

# 4. Private API key setup (saved outside the git repo with user-only ACL)
$cfgDir = Join-Path $env:USERPROFILE ".config\pc-pilot"
$envFile = Join-Path $cfgDir "env"
if (-not (Test-Path $envFile)) {
    Write-Host ""
    Write-Host "Get a Gemini API key from: https://aistudio.google.com/apikey" -ForegroundColor Yellow
    $sec = Read-Host -Prompt "Paste your GEMINI_API_KEY (input hidden)" -AsSecureString
    $ptr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    $key = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($ptr).Trim()
    [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    if ([string]::IsNullOrWhiteSpace($key)) {
        Write-Host "ERROR: API key cannot be empty." -ForegroundColor Red
        exit 1
    }
    New-Item -ItemType Directory -Force $cfgDir | Out-Null
    [System.IO.File]::WriteAllText($envFile, "GEMINI_API_KEY=$key`n", (New-Object System.Text.UTF8Encoding($false)))
    $me = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $acl = Get-Acl $envFile
    $acl.SetAccessRuleProtection($true, $false)
    $acl.Access | ForEach-Object { $acl.RemoveAccessRule($_) | Out-Null }
    $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule($me, "FullControl", "Allow")))
    Set-Acl -Path $envFile -AclObject $acl
    Write-Host "[ok] Saved key privately to $envFile (user-only permissions)" -ForegroundColor Green
} else {
    Write-Host "[ok] Existing config found at $envFile" -ForegroundColor Green
}

# 5. Create Desktop shortcut
$desktop = [Environment]::GetFolderPath('Desktop')
$lnkPath = Join-Path $desktop "PC Pilot Live Voice.lnk"
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($lnkPath)
$sc.TargetPath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
$sc.Arguments = "-ExecutionPolicy Bypass -File `"$launcher`""
$sc.WorkingDirectory = $dir
$sc.IconLocation = "$env:SystemRoot\System32\shell32.dll,220"
$sc.Description = "Launch PC Pilot Live Voice (Gemini 4 Live + UIA + Zoom Precision)"
$sc.Save()
Write-Host "[ok] Desktop shortcut created: $lnkPath" -ForegroundColor Green

Write-Host ""
Write-Host "All set! Double-click 'PC Pilot Live Voice' on your Desktop to start." -ForegroundColor Cyan
