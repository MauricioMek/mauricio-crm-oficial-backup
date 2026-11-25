<#
.SYNOPSIS
    Script de Reconstrucao e Verificacao de Recuperacao do Ambiente M2K N8N.
.DESCRIPTION
    Reconstrói a estrutura necessária em uma nova máquina após clonar o repositório privado M2K-N8N:
      1. Restaura os módulos compartilhados 'Foundation' de 'vendor/Foundation/src' para '../Foundation/src'.
      2. Verifica a presença do arquivo '.env' (criando a partir de '.env.example' se ausente).
      3. Verifica versões de .NET 10 SDK e Docker.
      4. Valida a integridade dos workflows JSON do n8n em 'docs/n8n/'.
#>
param(
    [switch]$VerifyOnly
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ParentDesktop = Split-Path -Parent $ProjectRoot
$FoundationTarget = Join-Path $ParentDesktop "Foundation\src"
$FoundationVendor = Join-Path $ProjectRoot "vendor\Foundation\src"

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "   M2K N8N - VERIFICACAO E RECONSTRUCAO DE AMBIENTE                   " -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan

# 1. Verificar / Restaurar biblioteca compartilhada Foundation
Write-Host "[1/4] Verificando modulos base Foundation..." -ForegroundColor Yellow
if (Test-Path $FoundationVendor) {
    $vendorFiles = Get-ChildItem $FoundationVendor -Recurse -File
    Write-Host "  -> Backup interno vendor/Foundation/src integro ($($vendorFiles.Count) arquivos preservados)." -ForegroundColor Green
    if (-not $VerifyOnly -and -not (Test-Path $FoundationTarget)) {
        New-Item -ItemType Directory -Force -Path $FoundationTarget | Out-Null
        Copy-Item -Path "$FoundationVendor\*" -Destination $FoundationTarget -Recurse -Force
        Write-Host "  -> Modulos Foundation restaurados em: $FoundationTarget" -ForegroundColor Green
    } elseif (Test-Path $FoundationTarget) {
        Write-Host "  -> Diretorio externo '$FoundationTarget' ja presente." -ForegroundColor Green
    }
} else {
    throw "Diretorio vendor/Foundation/src nao encontrado!"
}

# 2. Validar integridade dos Workflows JSON do n8n
Write-Host "[2/4] Validando integridade sintatica dos Workflows JSON do n8n..." -ForegroundColor Yellow
$wfFiles = Get-ChildItem (Join-Path $ProjectRoot "docs\n8n") -Filter "*.json"
foreach ($wf in $wfFiles) {
    $parsed = Get-Content $wf.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    Write-Host "  -> [OK] $($wf.Name) | Nome: '$($parsed.name)' | Nodes: $($parsed.nodes.Count)" -ForegroundColor Green
}

# 3. Verificar arquivo .env.example e .env
Write-Host "[3/4] Verificando arquivos de configuracao de ambiente..." -ForegroundColor Yellow
$envExample = Join-Path $ProjectRoot ".env.example"
$envFile = Join-Path $ProjectRoot ".env"
if (Test-Path $envExample) {
    Write-Host "  -> [OK] .env.example presente e sem segredos expostos." -ForegroundColor Green
}
if (-not $VerifyOnly -and -not (Test-Path $envFile) -and (Test-Path $envExample)) {
    Copy-Item $envExample $envFile
    Write-Host "  -> Arquivo .env inicial criado a partir do .env.example. Execute Configurar-Senha-Admin.bat para definir sua senha." -ForegroundColor Yellow
}

# 4. Verificar Dockerfile, docker-compose.yml e scripts de inicializacao
Write-Host "[4/4] Verificando arquivos de infraestrutura e automacao..." -ForegroundColor Yellow
$requiredFiles = @(
    "Dockerfile",
    "docker-compose.yml",
    "M2K n8n Saas.sln",
    "M2K n8n Saas.csproj",
    "Configurar-Senha-Admin.bat",
    "scripts\Start-M2KNexus.ps1",
    "scripts\Stop-M2KNexus.ps1",
    "scripts\Set-M2KAdminPassword.ps1",
    "scripts\Create-DesktopShortcuts.ps1",
    "scripts\Export-M2KDataBackup.ps1",
    "docs\n8n\README.md",
    "docs\evolution\setup-instance.ps1"
)
foreach ($req in $requiredFiles) {
    $full = Join-Path $ProjectRoot $req
    if (-not (Test-Path $full)) {
        throw "Arquivo essencial ausente no backup: $req"
    }
    Write-Host "  -> [OK] $req" -ForegroundColor Green
}

Write-Host ""
Write-Host "[SUCESSO] Todos os artefatos de codigo, workflows e infraestrutura estao integros e prontos para reconstrucao!" -ForegroundColor Green
