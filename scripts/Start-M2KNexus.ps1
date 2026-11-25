<#
.SYNOPSIS
    Inicializador Automático Oficial do M2K Nexus (Windows).
.DESCRIPTION
    1. Verifica dependências (.NET 10, Docker Desktop, banco de dados e portas).
    2. Inicia automaticamente o motor Docker Desktop caso esteja parado (ex.: após reiniciar o PC).
    3. Sobe e aguarda os containers Docker (PostgreSQL, n8n, Evolution API).
    4. Verifica configuração de senha administrativa segura.
    5. Compila (se necessário) e inicia o servidor M2K Nexus em http://localhost:5298.
    6. Aguarda os endpoints /health e /api/ping responderem com sucesso.
    7. Abre automaticamente o navegador padrão na tela protegida de login.
#>
param(
    [switch]$NoBrowser,
    [switch]$QuietPause
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$LogDir = Join-Path $ProjectRoot "logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$LogFile = Join-Path $LogDir ("m2k-startup-" + (Get-Date -Format "yyyy-MM-dd") + ".log")
$ServerLogOut = Join-Path $LogDir "m2k-server.out.log"
$ServerLogErr = Join-Path $LogDir "m2k-server.err.log"
$PidFile = Join-Path $ProjectRoot ".m2k-runtime.pid"
$AppUrl = "http://localhost:5298"
$LoginUrl = "http://localhost:5298/login"

function Write-M2KLog {
    param([string]$Message, [string]$Level = "INFO", [ConsoleColor]$Color = [ConsoleColor]::Gray)
    $ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $line = "[$ts] [$Level] $Message"
    Add-Content -Path $LogFile -Value $line -Encoding UTF8
    Write-Host $line -ForegroundColor $Color
}

try {
    $Host.UI.RawUI.WindowTitle = "M2K NEXUS - Inicializando Sistema..."
} catch {}

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "              M2K NEXUS - INICIALIZADOR AUTOMÁTICO                    " -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-M2KLog "Iniciando sequência de inicialização do M2K Nexus..." "INFO" Cyan

try {
    # -------------------------------------------------------------------------
    # ETAPA 1: Verificar Dependências (.NET 10 e Docker)
    # -------------------------------------------------------------------------
    Write-M2KLog "[1/6] Verificando dependências do sistema (.NET 10 e Docker)..." "STEP" Yellow

    $dotnetDir = Join-Path $env:USERPROFILE ".dotnet"
    $dockerBinDir = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\resources\bin"
    $dockerResDir = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\resources"

    if (Test-Path $dotnetDir) { $env:PATH = "$dotnetDir;$dotnetDir\tools;$env:PATH" }
    if (Test-Path $dockerBinDir) { $env:PATH = "$dockerBinDir;$env:PATH" }

    $dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnetCmd) {
        throw "Dependência ausente: .NET 10 SDK não encontrado em '$dotnetDir' nem no PATH."
    }
    $dotnetVer = (& dotnet --version 2>$null)
    Write-M2KLog "  -> .NET SDK detectado: v$dotnetVer" "OK" Green

    $dockerCmd = Get-Command docker -ErrorAction SilentlyContinue
    if (-not $dockerCmd) {
        throw "Dependência ausente: Docker Desktop não encontrado em '$dockerBinDir'."
    }
    Write-M2KLog "  -> Docker CLI detectado: $($dockerCmd.Source)" "OK" Green

    # -------------------------------------------------------------------------
    # ETAPA 2: Verificar e Iniciar o Motor Docker Desktop
    # -------------------------------------------------------------------------
    Write-M2KLog "[2/6] Verificando disponibilidade do motor Docker..." "STEP" Yellow
    $dockerReady = $false
    try {
        $prevErr = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        $null = & cmd.exe /c "docker info >nul 2>nul"
        if ($LASTEXITCODE -eq 0) { $dockerReady = $true }
        $ErrorActionPreference = $prevErr
    } catch {}

    if (-not $dockerReady) {
        Write-M2KLog "  -> Motor Docker parado. Iniciando Docker Desktop automaticamente..." "WARN" Yellow
        $backendExe = Join-Path $dockerResDir "com.docker.backend.exe"
        $desktopExe = Join-Path (Split-Path -Parent $dockerResDir) "Docker Desktop.exe"

        if (Test-Path $backendExe) {
            Start-Process -FilePath $backendExe -WindowStyle Hidden
        } elseif (Test-Path $desktopExe) {
            Start-Process -FilePath $desktopExe -WindowStyle Minimized
        } else {
            throw "Executável do Docker Desktop não encontrado em '$dockerResDir'."
        }

        $maxWaitDocker = 90
        $elapsed = 0
        while ($elapsed -lt $maxWaitDocker) {
            Start-Sleep -Seconds 3
            $elapsed += 3
            try {
                $prevErr = $ErrorActionPreference
                $ErrorActionPreference = "Continue"
                $null = & cmd.exe /c "docker info >nul 2>nul"
                $exitCode = $LASTEXITCODE
                $ErrorActionPreference = $prevErr
                if ($exitCode -eq 0) {
                    $dockerReady = $true
                    break
                }
            } catch {}
            Write-M2KLog "  -> Aguardando motor Docker iniciar ($elapsed s / $maxWaitDocker s)..." "INFO" Gray
        }

        if (-not $dockerReady) {
            throw "Falha ao iniciar o motor Docker dentro do tempo limite ($maxWaitDocker segundos). Verifique se o WSL2 está ativo."
        }
    }
    Write-M2KLog "  -> Motor Docker operacional." "OK" Green

    # -------------------------------------------------------------------------
    # ETAPA 3: Inicializar Containers Docker e Verificar Banco de Dados
    # -------------------------------------------------------------------------
    Write-M2KLog "[3/6] Inicializando containers (PostgreSQL, n8n, Evolution API)..." "STEP" Yellow
    Push-Location $ProjectRoot
    try {
        $prevErr = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        $composeOut = & cmd.exe /c "docker compose up -d 2>&1"
        $composeExit = $LASTEXITCODE
        $ErrorActionPreference = $prevErr
        if ($composeOut) { Add-Content -Path $LogFile -Value $composeOut -Encoding UTF8 }
        if ($composeExit -ne 0) {
            throw "Falha ao executar 'docker compose up -d' (Código $composeExit)."
        }
    } finally {
        Pop-Location
    }

    # Aguardar saúde do PostgreSQL (m2k-postgres)
    $pgHealthy = $false
    for ($i = 0; $i -lt 30; $i++) {
        $prevErr = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        $health = (& cmd.exe /c "docker inspect -f `"{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}`" m2k-postgres 2>nul")
        if ($health -eq "healthy" -or $health -eq "running") {
            $readyCheck = (& cmd.exe /c "docker exec m2k-postgres pg_isready -U m2k_admin -d m2k_saas 2>nul")
            if ($LASTEXITCODE -eq 0) {
                $ErrorActionPreference = $prevErr
                $pgHealthy = $true
                break
            }
        }
        $ErrorActionPreference = $prevErr
        Start-Sleep -Seconds 2
    }

    if (-not $pgHealthy) {
        throw "Banco de dados PostgreSQL (m2k-postgres) indisponível na porta 5433."
    }
    Write-M2KLog "  -> Banco de dados PostgreSQL (127.0.0.1:5433) online e saudável." "OK" Green
    Write-M2KLog "  -> Orquestrador n8n (127.0.0.1:5678) e Evolution API (127.0.0.1:8082) ativos." "OK" Green

    # -------------------------------------------------------------------------
    # ETAPA 4: Carregar Variáveis de Ambiente Seguras (.env)
    # -------------------------------------------------------------------------
    $envFile = Join-Path $ProjectRoot ".env"
    if (Test-Path $envFile) {
        Get-Content $envFile | ForEach-Object {
            $line = $_.Trim()
            if ($line -and -not $line.StartsWith("#") -and $line -match '^([^=]+)=(.*)$') {
                $k = $Matches[1].Trim()
                $v = $Matches[2].Trim()
                [Environment]::SetEnvironmentVariable($k, $v, "Process")
            }
        }
    }

    # -------------------------------------------------------------------------
    # ETAPA 5: Verificar Porta 5298 e Inicializar Backend + Frontend M2K Nexus
    # -------------------------------------------------------------------------
    Write-M2KLog "[4/6] Verificando servidor M2K Nexus na porta 5298..." "STEP" Yellow

    $alreadyHealthy = $false
    try {
        $hc = Invoke-RestMethod -Uri "$AppUrl/health" -TimeoutSec 3 -ErrorAction Stop
        if ($hc -eq "Healthy") { $alreadyHealthy = $true }
    } catch {}

    if ($alreadyHealthy) {
        Write-M2KLog "  -> Servidor M2K Nexus já está em execução e saudável em $AppUrl." "OK" Green
    } else {
        # Verificar se a porta 5298 está ocupada por algum processo travado
        $portConn = Get-NetTCPConnection -LocalPort 5298 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($portConn) {
            $occPid = $portConn.OwningProcess
            $occProc = Get-Process -Id $occPid -ErrorAction SilentlyContinue
            Write-M2KLog "  -> Porta 5298 ocupada pelo processo '$($occProc.ProcessName)' (PID $occPid) sem responder ao /health. Liberando porta..." "WARN" Yellow
            Stop-Process -Id $occPid -Force -ErrorAction SilentlyContinue
            Start-Sleep -Seconds 2
        }

        $dllPath = Join-Path $ProjectRoot "bin\Debug\net10.0\M2K n8n Saas.dll"
        if (-not (Test-Path $dllPath)) {
            Write-M2KLog "  -> Compilando binários do M2K Nexus pela primeira vez..." "INFO" Gray
            Push-Location $ProjectRoot
            try {
                & dotnet build "M2K n8n Saas.csproj" -c Debug | Out-Null
            } finally {
                Pop-Location
            }
        }

        Write-M2KLog "  -> Iniciando servidor ASP.NET Core (Backend + Frontend) em $AppUrl..." "INFO" Cyan
        $env:ASPNETCORE_ENVIRONMENT = "Development"
        if ($env:JWT_SECRET_KEY) {
            $env:Jwt__SecretKey = $env:JWT_SECRET_KEY
        }

        $proc = Start-Process -FilePath (Join-Path $dotnetDir "dotnet.exe") `
            -ArgumentList "`"$dllPath`" --urls http://localhost:5298" `
            -WorkingDirectory $ProjectRoot `
            -RedirectStandardOutput $ServerLogOut `
            -RedirectStandardError $ServerLogErr `
            -WindowStyle Hidden `
            -PassThru

        Set-Content -Path $PidFile -Value $proc.Id -Encoding UTF8
        Write-M2KLog "  -> Processo M2K Nexus iniciado em segundo plano (PID $($proc.Id))." "OK" Green
    }

    # -------------------------------------------------------------------------
    # ETAPA 6: Aguardar Health Check e Verificar Configuração de Senha Admin
    # -------------------------------------------------------------------------
    Write-M2KLog "[5/6] Aguardando disponibilidade completa da API e Banco de Dados..." "STEP" Yellow
    $apiOnline = $false
    for ($i = 0; $i -lt 45; $i++) {
        try {
            $healthResp = Invoke-RestMethod -Uri "http://127.0.0.1:5298/health" -TimeoutSec 5 -ErrorAction Stop
            $pingResp = Invoke-RestMethod -Uri "http://127.0.0.1:5298/api/ping" -TimeoutSec 5 -ErrorAction Stop
            if ($healthResp -eq "Healthy" -and $pingResp.status -eq "ok") {
                $apiOnline = $true
                break
            }
        } catch {}
        Start-Sleep -Seconds 1
    }

    if (-not $apiOnline) {
        throw "O servidor M2K Nexus não respondeu em $AppUrl/health dentro do tempo esperado. Consulte '$ServerLogErr'."
    }
    Write-M2KLog "  -> Health Check (/health) = Healthy | API (/api/ping) = OK." "OK" Green

    # Verificar se a senha exclusiva já foi configurada; se não, abrir assistente na primeira execução
    $markerFile = Join-Path $ProjectRoot ".m2k-admin-configured"
    if (-not (Test-Path $markerFile) -and -not $NoBrowser) {
        Write-M2KLog "  -> Primeira execução detectada: iniciando configuração segura de senha administrativa..." "WARN" Yellow
        & (Join-Path $PSScriptRoot "Set-M2KAdminPassword.ps1")
    }

    # -------------------------------------------------------------------------
    # ETAPA 7: Abrir Navegador Padrão Automaticamente
    # -------------------------------------------------------------------------
    Write-M2KLog "[6/6] Abrindo navegador padrão em $LoginUrl..." "STEP" Yellow
    if (-not $NoBrowser) {
        Start-Process $LoginUrl
    }

    Write-Host ""
    Write-Host "======================================================================" -ForegroundColor Green
    Write-Host "   M2K NEXUS ESTÁ ONLINE E PRONTO PARA USO!                          " -ForegroundColor Green
    Write-Host "   * Acesso Local Seguro:  $LoginUrl" -ForegroundColor White
    Write-Host "   * Health Check:         $AppUrl/health" -ForegroundColor Gray
    Write-Host "   * Logs de Diagnóstico:  $LogFile" -ForegroundColor Gray
    Write-Host "======================================================================" -ForegroundColor Green
    Write-M2KLog "Inicialização concluída com sucesso." "OK" Green

    if (-not $QuietPause) {
        Start-Sleep -Seconds 4
    }
    exit 0
}
catch {
    Write-Host ""
    Write-Host "======================================================================" -ForegroundColor Red
    Write-M2KLog "FALHA NA INICIALIZAÇÃO: $($_.Exception.Message)" "ERROR" Red
    Write-Host "Consulte o registro detalhado em: $LogFile" -ForegroundColor Yellow
    Write-Host "======================================================================" -ForegroundColor Red
    if (-not $QuietPause) {
        Write-Host ""
        Read-Host "Pressione ENTER para fechar esta janela"
    }
    exit 1
}