<#
.SYNOPSIS
    Gerador de Backup Consistente (Sem Interrupcao) do Banco de Dados e Volumes do M2K N8N.
.DESCRIPTION
    Executa backup quente (hot backup, sem parar containers):
      1. Dump completo do PostgreSQL 17 (m2k_saas + schema evolution) via pg_dump.
      2. Exportacao de todos os workflows internos do container m2k-n8n em JSON.
      3. Exportacao das credenciais do n8n no formato CRIPTOGRAFADO (nunca em texto puro).
      4. Compactacao tar.gz dos volumes Docker (m2k_n8n_data, m2k_evolution_instances, m2k_evolution_store).
    Todos os artefatos sao gravados em 'backups/YYYY-MM-DD_HHmmss/' (bloqueado no .gitignore).
#>
param(
    [string]$OutputBaseDir = ""
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputBaseDir)) {
    $OutputBaseDir = Join-Path $ProjectRoot "backups"
}

$Timestamp = Get-Date -Format "yyyy-MM-dd_HHmmss"
$BackupDir = Join-Path $OutputBaseDir $Timestamp
New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null

$dockerBinDir = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\resources\bin"
if (Test-Path $dockerBinDir) { $env:PATH = "$dockerBinDir;$env:PATH" }

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "   M2K N8N - BACKUP CONSISTENTE DE BANCO DE DADOS E VOLUMES DOCKER    " -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "Diretorio de destino: $BackupDir" -ForegroundColor Gray

# 1. Verificar se o motor Docker esta ativo (sem interromper nada)
$null = cmd.exe /c "docker info >nul 2>nul"
if ($LASTEXITCODE -ne 0) {
    throw "O motor Docker nao esta em execucao no momento. Inicie o sistema pelo atalho 'M2K NEXUS - INICIAR SISTEMA' antes de exportar os volumes vivos."
}

# 2. Backup consistente do PostgreSQL (pg_dump formato customizado e SQL plano)
$pgRunning = (cmd.exe /c "docker inspect -f `"{{.State.Running}}`" m2k-postgres 2>nul")
if ($pgRunning -eq "true") {
    Write-Host "[1/4] Exportando dump consistente do PostgreSQL (m2k_saas)..." -ForegroundColor Yellow
    $dumpFile = Join-Path $BackupDir "m2k_saas_full.sql"
    cmd.exe /c "docker exec m2k-postgres pg_dump -U m2k_admin -d m2k_saas --clean --if-exists > `"$dumpFile`""
    Write-Host "  -> Dump SQL salvo: $dumpFile" -ForegroundColor Green
} else {
    Write-Host "[1/4] Container m2k-postgres parado; exportando volume bruto m2k_postgres_data..." -ForegroundColor Yellow
}

# 3. Exportar Workflows e Credenciais Criptografadas do container m2k-n8n
$n8nRunning = (cmd.exe /c "docker inspect -f `"{{.State.Running}}`" m2k-n8n 2>nul")
if ($n8nRunning -eq "true") {
    Write-Host "[2/4] Exportando workflows e credenciais criptografadas do m2k-n8n..." -ForegroundColor Yellow
    $n8nWfDir = Join-Path $BackupDir "n8n-workflows"
    New-Item -ItemType Directory -Force -Path $n8nWfDir | Out-Null

    cmd.exe /c "docker exec m2k-n8n n8n export:workflow --all --output=/tmp/m2k_workflows_backup.json 2>nul"
    if ($LASTEXITCODE -eq 0) {
        cmd.exe /c "docker cp m2k-n8n:/tmp/m2k_workflows_backup.json `"$n8nWfDir\workflows_all.json`" 2>nul"
        Write-Host "  -> Workflows exportados do container: $n8nWfDir\workflows_all.json" -ForegroundColor Green
    }

    # IMPORTANTE: Jamais usar --decrypted para preservar a seguranca das credenciais
    cmd.exe /c "docker exec m2k-n8n n8n export:credentials --all --output=/tmp/m2k_credentials_encrypted.json 2>nul"
    if ($LASTEXITCODE -eq 0) {
        cmd.exe /c "docker cp m2k-n8n:/tmp/m2k_credentials_encrypted.json `"$n8nWfDir\credentials_encrypted.json`" 2>nul"
        Write-Host "  -> Credenciais exportadas (CRIPTOGRAFADAS): $n8nWfDir\credentials_encrypted.json" -ForegroundColor Green
    }
}

# 4. Backup dos volumes Docker (sem parar containers)
Write-Host "[3/4] Compactando volumes Docker (m2k_n8n_data, m2k_evolution_instances, m2k_evolution_store)..." -ForegroundColor Yellow
$volumes = @("m2k_n8n_data", "m2k_evolution_instances", "m2k_evolution_store", "m2k_postgres_data")
foreach ($vol in $volumes) {
    $volExists = (cmd.exe /c "docker volume ls -q -f name=^${vol}$ 2>nul")
    if ($volExists -eq $vol) {
        $archiveName = "${vol}.tar.gz"
        cmd.exe /c "docker run --rm -v ${vol}:/volume_data:ro -v `"${BackupDir}:/backup`" alpine tar -czf /backup/${archiveName} -C /volume_data . 2>nul"
        Write-Host "  -> Volume $vol salvo em: $(Join-Path $BackupDir $archiveName)" -ForegroundColor Green
    }
}

# 5. Copiar workflows versionados de docs/n8n para o pacote de backup
Write-Host "[4/4] Incluindo templates de workflows de docs/n8n..." -ForegroundColor Yellow
Copy-Item (Join-Path $ProjectRoot "docs\n8n\*") -Destination $BackupDir -Recurse -Force

# Restringir ACL da pasta de backup ao usuario atual do Windows
& icacls $BackupDir /inheritance:r /grant:r "$($env:USERNAME):(OI)(CI)(F)" "SYSTEM:(OI)(CI)(F)" | Out-Null

Write-Host ""
Write-Host "[OK] Backup completo finalizado com sucesso em: $BackupDir" -ForegroundColor Green
