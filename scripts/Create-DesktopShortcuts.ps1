$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$StartScript = Join-Path $PSScriptRoot "Start-M2KNexus.ps1"
$StopScript  = Join-Path $PSScriptRoot "Stop-M2KNexus.ps1"

$desktopPaths = @(
    [Environment]::GetFolderPath("Desktop"),
    (Join-Path $env:USERPROFILE "Desktop")
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path $_) } | Select-Object -Unique

$wsh = New-Object -ComObject WScript.Shell

foreach ($desktop in $desktopPaths) {
    # 1. Atalho Principal Solicitado: M2K NEXUS — MEU CRM
    $crmLnkPath = Join-Path $desktop "M2K NEXUS — MEU CRM.lnk"
    $crmShortcut = $wsh.CreateShortcut($crmLnkPath)
    $crmShortcut.TargetPath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $crmShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$StartScript`""
    $crmShortcut.WorkingDirectory = $ProjectRoot
    $crmShortcut.Description = "M2K NEXUS SaaS/CRM — Inicializa servicos (PostgreSQL, n8n, Evolution API, CRM) e abre o navegador."
    $crmShortcut.IconLocation = "$env:SystemRoot\System32\shell32.dll,24"
    $crmShortcut.WindowStyle = 1
    $crmShortcut.Save()

    # 2. Atalho de Encerramento Seguro: M2K NEXUS — ENCERRAR MEU CRM
    $stopLnkPath = Join-Path $desktop "M2K NEXUS — ENCERRAR MEU CRM.lnk"
    $stopShortcut = $wsh.CreateShortcut($stopLnkPath)
    $stopShortcut.TargetPath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $stopShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$StopScript`""
    $stopShortcut.WorkingDirectory = $ProjectRoot
    $stopShortcut.Description = "Encerra com seguranca apenas os processos e containers do M2K Nexus."
    $stopShortcut.IconLocation = "$env:SystemRoot\System32\shell32.dll,27"
    $stopShortcut.WindowStyle = 1
    $stopShortcut.Save()

    # 3. Criar tambem arquivo .bat auxiliar de 1-clique para compatibilidade direta
    $batPath = Join-Path $desktop "M2K NEXUS — MEU CRM.bat"
    $batContent = "@echo off`r`nchcp 65001 >nul`r`ntitle M2K NEXUS — MEU CRM`r`npowershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$StartScript`"`r`n"
    Set-Content -Path $batPath -Value $batContent -Encoding UTF8

    $stopBatPath = Join-Path $desktop "M2K NEXUS — ENCERRAR MEU CRM.bat"
    $stopBatContent = "@echo off`r`nchcp 65001 >nul`r`ntitle M2K NEXUS — ENCERRAR MEU CRM`r`npowershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$StopScript`"`r`n"
    Set-Content -Path $stopBatPath -Value $stopBatContent -Encoding UTF8

    Write-Host "[OK] Atalhos e acionadores criados com sucesso em: $desktop" -ForegroundColor Green
    Write-Host "  * $crmLnkPath"
    Write-Host "  * $stopLnkPath"
    Write-Host "  * $batPath"
    Write-Host "  * $stopBatPath"
}
