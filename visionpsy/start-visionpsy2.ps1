<#
.SYNOPSIS
Starts a local OpenAI-compatible QVAC VisionPsy2-850M llama-server on Windows
(non-thinking mode, greedy-compatible, Track 02 Computer Use ready).

.EXAMPLE
.\visionpsy\start-visionpsy2.ps1
.\visionpsy\start-visionpsy2.ps1 -Quant q8_0 -Port 8080 -GpuLayers 0
#>
param(
  [string]$Quant = "q4_k_m-imat",
  [int]$Port = 8080,
  [int]$GpuLayers = 0,
  [string]$ModelsDir = "$PSScriptRoot\models\850M"
)

$ErrorActionPreference = "Stop"

$lmFile = "VisionPsy2-850M-$Quant.gguf"
$mmprojFile = "mmproj-VisionPsy2-850M-q8.gguf"
$lmPath = Join-Path $ModelsDir $lmFile
$mmprojPath = Join-Path $ModelsDir $mmprojFile

New-Item -ItemType Directory -Force -Path $ModelsDir | Out-Null

$llamaBin = Join-Path $PSScriptRoot "llama-bin\llama-server.exe"
$llamaCmd = if (Test-Path $llamaBin) { $llamaBin } else { (Get-Command llama-server -ErrorAction SilentlyContinue)?.Source }
if (-not $llamaCmd) {
  Write-Host "llama-server not found. Download Windows binary from https://github.com/ggml-org/llama.cpp/releases into $PSScriptRoot\llama-bin\" -ForegroundColor Yellow
  exit 1
}

if (-not (Test-Path $lmPath) -or -not (Test-Path $mmprojPath)) {
  Write-Host "Downloading official QVAC VisionPsy2-850M GGUF weights from Hugging Face..." -ForegroundColor Cyan
  $hfCmd = Get-Command hf -ErrorAction SilentlyContinue
  if (-not $hfCmd) { $hfCmd = Get-Command huggingface-cli -ErrorAction SilentlyContinue }
  if (-not $hfCmd) {
    Write-Host "Install Hugging Face CLI first: pip install -U huggingface_hub" -ForegroundColor Yellow
    Write-Host "Or download manually from https://huggingface.co/qvac/VisionPsy2-850M-GGUF into $ModelsDir" -ForegroundColor Yellow
    exit 1
  }
  & $hfCmd.Source download qvac/VisionPsy2-850M-GGUF $lmFile $mmprojFile --local-dir $ModelsDir
}

Write-Host "Starting QVAC VisionPsy2-850M on http://127.0.0.1:$Port/v1 (enable_thinking=false)..." -ForegroundColor Green
$env:LLAMA_ARG_CHAT_TEMPLATE_KWARGS = '{"enable_thinking":false}'
& $llamaCmd `
  -m $lmPath `
  --mmproj $mmprojPath `
  --alias VisionPsy2-850M `
  -c 4096 `
  -ngl $GpuLayers `
  --image-min-tokens 64 `
  --image-max-tokens 1024 `
  --jinja `
  --host 127.0.0.1 `
  --port $Port
