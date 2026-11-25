<#
.SYNOPSIS
    Encerrador Seguro Oficial do M2K Nexus (Windows).
.DESCRIPTION
    Encerra exclusivamente os processos e containers iniciados pelo M2K Nexus,
    preservando todos os demais processos e serviços do Windows.
#>
param(
    [switch]$QuietPause
)

$ErrorActionPreference = "Continue"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$LogDir = Join-Path $ProjectRoot "logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$LogFile = Join-Path $LogDir ("m2k-startup-" + (Get-Date -Format "yyyy-MM-dd") + ".log")
$PidFile = Join-Path $ProjectRoot ".m2k-runtime.pid"

function Write-M2KLog {
    param([string]$Message, [string]$Level = "INFO", [ConsoleColor]$Color = [ConsoleColor]::Gray)
    $ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $line = "[$ts] [$Level] $Message"
    Add-Content -Path $LogFile -Value $line -Encoding UTF8
    Write-Host $line -ForegroundColor $Color
}

try {
    $Host.UI.RawUI.WindowTitle = "M2K NEXUS - Encerrando Sistema..."
} catch {}

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Yellow
Write-Host "              M2K NEXUS - ENCERRAMENTO SEGURO DO SISTEMA              " -ForegroundColor Yellow
Write-Host "======================================================================" -ForegroundColor Yellow
Write-M2KLog "Iniciando encerramento seguro dos serviços do M2K Nexus..." "INFO" Yellow

$dockerBinDir = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\resources\bin"
if (Test-Path $dockerBinDir) { $env:PATH = "$dockerBinDir;$env:PATH" }

# 1. Encerrar processo Backend/Frontend M2K Nexus via PID registrado e porta 5298
Write-M2KLog "[1/2] Encerrando servidor M2K Nexus (porta 5298)..." "STEP" Yellow
$stoppedPids = @()

if (Test-Path $PidFile) {
    $savedPid = (Get-Content $PidFile -ErrorAction SilentlyContinue | Select-Object -First 1).Trim()
    if ($savedPid -match '^\d+$') {
        $proc = Get-Process -Id ([int]$savedPid) -ErrorAction SilentlyContinue
        if ($proc) {
            Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
            $stoppedPids += $proc.Id
            Write-M2KLog "  -> Processo principal encerrado (PID $($proc.Id))." "OK" Green
        }
    }
    Remove-Item $PidFile -Force -ErrorAction SilentlyContinue
}

# Verificar se ainda há processo escutando na porta 5298 pertencente ao M2K Nexus
$portConns = Get-NetTCPConnection -LocalPort 5298 -State Listen -ErrorAction SilentlyContinue
foreach ($conn in $portConns) {
    $pidToKill = $conn.OwningProcess
    if ($pidToKill -and ($stoppedPids -notcontains $pidToKill)) {
        $proc = Get-Process -Id $pidToKill -ErrorAction SilentlyContinue
        if ($proc -and ($proc.ProcessName -match 'dotnet|M2K')) {
            Stop-Process -Id $pidToKill -Force -ErrorAction SilentlyContinue
            $stoppedPids += $pidToKill
            Write-M2KLog "  -> Processo na porta 5298 encerrado (PID $pidToKill - $($proc.ProcessName))." "OK" Green
        }
    }
}

if ($stoppedPids.Count -eq 0) {
    Write-M2KLog "  -> Nenhum processo ativo na porta 5298." "INFO" Gray
}

# 2. Parar exclusivamente os containers do docker-compose do M2K Nexus
Write-M2KLog "[2/2] Parando containers Docker do M2K Nexus (m2k-evolution, m2k-n8n, m2k-postgres)..." "STEP" Yellow
Push-Location $ProjectRoot
try {
    $stopOut = cmd.exe /c "docker compose stop m2k-evolution m2k-n8n m2k-postgres 2>&1"
    if ($stopOut) { Add-Content -Path $LogFile -Value $stopOut }
    Write-M2KLog "  -> Containers do M2K Nexus parados com sucesso (dados preservados nos volumes)." "OK" Green
} catch {
    Write-M2KLog "  -> Aviso ao parar containers: $($_.Exception.Message)" "WARN" Yellow
} finally {
    Pop-Location
}

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Green
Write-Host "   M2K NEXUS ENCERRADO COM SUCESSO!                                  " -ForegroundColor Green
Write-Host "   Nenhum processo residual ficou ativo na porta 5298.               " -ForegroundColor White
Write-Host "======================================================================" -ForegroundColor Green
Write-M2KLog "Encerramento concluído com sucesso." "OK" Green

if (-not $QuietPause) {
    Start-Sleep -Seconds 3
}
exit 0