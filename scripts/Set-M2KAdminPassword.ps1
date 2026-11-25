<#
.SYNOPSIS
    Procedimento Seguro, Restrito e Transacional de Recuperação de Senhas Independentes — M2K Nexus.
.DESCRIPTION
    Requisitos estritos de conformidade e auditoria (Versão Final de Produção):
    1. Valida a prontidão do container PostgreSQL m2k-postgres ANTES de solicitar qualquer senha.
    2. Solicita duas senhas independentes com entrada oculta (-AsSecureString):
        - mauricio@m2knexus.com (Owner / CRM)
        - admin@m2knexus.com (PlatformAdmin / VPS)
        - As duas senhas devem ser estritamente diferentes entre si (rejeição de igualdade).
        - Execução 100% interativa no terminal local (sem parâmetros de linha de comando).
    3. Gera Salt criptográfico independente (16 bytes) e Hash PBKDF2-SHA256 independente para cada conta.
    4. Limpa imediatamente os bytes de senha da memória (Array.Clear).
    5. Transação Atômica PostgreSQL com travas pessimistas (LOCK TABLE accounts IN SHARE ROW EXCLUSIVE MODE e FOR UPDATE):
        - Bloqueia concorrentemente inserts/updates/deletes na tabela accounts, permitindo SELECT.
        - Valida que mauricio@m2knexus.com existe e é único (COUNT = 1).
        - Valida que admin@m2knexus.com existe e é único (COUNT = 1).
        - Valida que os dois IDs encontrados são estritamente diferentes (v_crm_id <> v_admin_id).
        - Atualiza única e exclusivamente: PasswordHash, PasswordSalt, PasswordIterations, SecurityStamp e UpdatedAtUtc.
        - Executa GET DIAGNOSTICS ROW_COUNT após CADA UPDATE individual e valida que exatamente 1 linha foi afetada.
        - Se qualquer validação falhar, lança exceção e força ROLLBACK automático.
        - Revoga exclusivamente as sessões ativas das duas contas específicas em user_sessions.
    6. Preservação Total:
        - NÃO altera PlatformRole, Status, DisplayName, Email ou Id.
        - NÃO altera tenants, tenant_memberships ou qualquer tabela de negócio.
        - NÃO altera .env, appsettings ou .NET User Secrets.
        - NÃO altera JWT_SECRET_KEY.
#>
# Procedimento estritamente interativo. Nenhum parâmetro em texto ou não interativo é aceito.

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot

# -----------------------------------------------------------------------------
# ETAPA 1: Verificação Prévia de Prontidão do Banco (ANTES de solicitar senhas)
# -----------------------------------------------------------------------------
$pgRunning = (cmd.exe /c "docker inspect -f `"{{.State.Running}}`" m2k-postgres 2>nul")
if ($pgRunning -ne "true") {
    throw "O container do banco de dados (m2k-postgres) não está em execução. Inicie os serviços locais antes de prosseguir."
}

$pgReady = (cmd.exe /c "docker exec m2k-postgres pg_isready -U m2k_admin -d m2k_saas 2>nul")
if ($LASTEXITCODE -ne 0) {
    throw "O banco de dados PostgreSQL (m2k_saas) não está aceitando conexões no momento. Operação cancelada antes de solicitar senhas."
}

function Test-StrongPassword {
    param([string]$Pwd)
    if ([string]::IsNullOrEmpty($Pwd) -or $Pwd.Length -lt 12) { return $false }
    if ($Pwd -notmatch '[A-Z]') { return $false }
    if ($Pwd -notmatch '[a-z]') { return $false }
    if ($Pwd -notmatch '[0-9]') { return $false }
    if ($Pwd -notmatch '[^a-zA-Z0-9]') { return $false }
    return $true
}

function ConvertFrom-SecureToPlain {
    param([System.Security.SecureString]$SecStr)
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($SecStr)
    try {
        return [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "   M2K NEXUS - RECUPERAÇÃO DE SENHAS INDEPENDENTES (VERSÃO RESTRITA)  " -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "[OK] Banco de dados PostgreSQL (m2k-postgres / m2k_saas) pronto e verificado." -ForegroundColor Green
Write-Host "Requisitos de segurança: mínimo 12 caracteres, maiúscula, minúscula, dígito e símbolo." -ForegroundColor Gray
Write-Host "Nenhum arquivo de configuração, tenant ou tabela de negócio será modificado." -ForegroundColor Gray
Write-Host ""

# -----------------------------------------------------------------------------
# ETAPA 2: Captura Oculta e Independente das Senhas no Terminal Local
# -----------------------------------------------------------------------------
$InitialPasswordCrm = $null
$InitialPasswordAdmin = $null

# 2.1 Senha do Proprietário do CRM: mauricio@m2knexus.com
while ($true) {
    Write-Host "--- [1/2] Conta do Proprietário do CRM: mauricio@m2knexus.com ---" -ForegroundColor Yellow
    $sec1 = Read-Host "Digite a nova senha para mauricio@m2knexus.com" -AsSecureString
    $sec2 = Read-Host "Confirme a nova senha para mauricio@m2knexus.com" -AsSecureString
    $pwd1 = ConvertFrom-SecureToPlain $sec1
    $pwd2 = ConvertFrom-SecureToPlain $sec2

    if ($pwd1 -ne $pwd2) {
        Write-Host "[ERRO] As senhas digitadas não coincidem. Tente novamente.`n" -ForegroundColor Red
        continue
    }
    if (-not (Test-StrongPassword $pwd1)) {
        Write-Host "[ERRO] A senha não atende aos requisitos mínimos de segurança (12+ caracteres, maiúscula, minúscula, número e símbolo).`n" -ForegroundColor Red
        continue
    }
    $InitialPasswordCrm = $pwd1
    break
}

Write-Host ""
# 2.2 Senha de SuperAdmin da Plataforma: admin@m2knexus.com (Obrigatoriamente diferente)
while ($true) {
    Write-Host "--- [2/2] Conta de SuperAdmin da Plataforma: admin@m2knexus.com ---" -ForegroundColor Yellow
    $sec3 = Read-Host "Digite a nova senha para admin@m2knexus.com" -AsSecureString
    $sec4 = Read-Host "Confirme a nova senha para admin@m2knexus.com" -AsSecureString
    $pwd3 = ConvertFrom-SecureToPlain $sec3
    $pwd4 = ConvertFrom-SecureToPlain $sec4

    if ($pwd3 -ne $pwd4) {
        Write-Host "[ERRO] As senhas digitadas não coincidem. Tente novamente.`n" -ForegroundColor Red
        continue
    }
    if (-not (Test-StrongPassword $pwd3)) {
        Write-Host "[ERRO] A senha não atende aos requisitos mínimos de segurança (12+ caracteres, maiúscula, minúscula, número e símbolo).`n" -ForegroundColor Red
        continue
    }
    if ($pwd3 -eq $InitialPasswordCrm) {
        Write-Host "[ERRO] A senha de admin@m2knexus.com DEVE ser diferente da senha de mauricio@m2knexus.com por política de segurança. Tente novamente.`n" -ForegroundColor Red
        continue
    }
    $InitialPasswordAdmin = $pwd3
    break
}

# -----------------------------------------------------------------------------
# ETAPA 3: Derivação Criptográfica Independente (PBKDF2-SHA256, 100k, Salt 16B)
# -----------------------------------------------------------------------------
$iterations = 100000
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()

# A) Salt e Hash para mauricio@m2knexus.com
$saltBytesCrm = New-Object byte[] 16
$rng.GetBytes($saltBytesCrm)
$pwdBytesCrm = [System.Text.Encoding]::UTF8.GetBytes($InitialPasswordCrm)
$pbkdf2Crm = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($pwdBytesCrm, $saltBytesCrm, $iterations, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
$hashBytesCrm = $pbkdf2Crm.GetBytes(32)
$pbkdf2Crm.Dispose()
$hashCrmBase64 = [Convert]::ToBase64String($hashBytesCrm)
$saltCrmBase64 = [Convert]::ToBase64String($saltBytesCrm)

# B) Salt e Hash INDEPENDENTES para admin@m2knexus.com
$saltBytesAdmin = New-Object byte[] 16
$rng.GetBytes($saltBytesAdmin)
$pwdBytesAdmin = [System.Text.Encoding]::UTF8.GetBytes($InitialPasswordAdmin)
$pbkdf2Admin = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($pwdBytesAdmin, $saltBytesAdmin, $iterations, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
$hashBytesAdmin = $pbkdf2Admin.GetBytes(32)
$pbkdf2Admin.Dispose()
$hashAdminBase64 = [Convert]::ToBase64String($hashBytesAdmin)
$saltAdminBase64 = [Convert]::ToBase64String($saltBytesAdmin)

$rng.Dispose()

# Limpeza estrita de memória (Zero Memory)
[Array]::Clear($pwdBytesCrm, 0, $pwdBytesCrm.Length)
[Array]::Clear($pwdBytesAdmin, 0, $pwdBytesAdmin.Length)
$InitialPasswordCrm = $null
$InitialPasswordAdmin = $null
$pwd1 = $null
$pwd2 = $null
$pwd3 = $null
$pwd4 = $null

# -----------------------------------------------------------------------------
# ETAPA 4: Bloco Transacional Atômico no PostgreSQL com Validações Estritas
# -----------------------------------------------------------------------------
$sql = @"
DO `$`$
DECLARE
    v_crm_id uuid;
    v_admin_id uuid;
    v_count_crm integer;
    v_count_admin integer;
    v_rows_affected integer;
BEGIN
    -- 0. Bloqueio pessimista contra concorrência: impede INSERT/UPDATE/DELETE concorrentes na tabela accounts durante a validação e atualização, permitindo leituras simultâneas (SELECT)
    LOCK TABLE accounts IN SHARE ROW EXCLUSIVE MODE;

    -- 1. Validar unicidade estrita de mauricio@m2knexus.com
    SELECT COUNT(*) INTO v_count_crm 
    FROM accounts 
    WHERE LOWER("Email") = 'mauricio@m2knexus.com';

    IF v_count_crm <> 1 THEN
        RAISE EXCEPTION 'Falha de unicidade: A conta mauricio@m2knexus.com possui % registros no banco. Esperado exatamente 1. Rollback executado.', v_count_crm;
    END IF;

    -- 2. Validar unicidade estrita de admin@m2knexus.com
    SELECT COUNT(*) INTO v_count_admin 
    FROM accounts 
    WHERE LOWER("Email") = 'admin@m2knexus.com';

    IF v_count_admin <> 1 THEN
        RAISE EXCEPTION 'Falha de unicidade: A conta admin@m2knexus.com possui % registros no banco. Esperado exatamente 1. Rollback executado.', v_count_admin;
    END IF;

    -- 3. Obter IDs e travar exclusivamente as duas linhas para atualização (FOR UPDATE)
    SELECT "Id" INTO v_crm_id 
    FROM accounts 
    WHERE LOWER("Email") = 'mauricio@m2knexus.com'
    FOR UPDATE;

    SELECT "Id" INTO v_admin_id 
    FROM accounts 
    WHERE LOWER("Email") = 'admin@m2knexus.com'
    FOR UPDATE;

    -- 4. Validar que os dois IDs encontrados são estritamente diferentes
    IF v_crm_id = v_admin_id THEN
        RAISE EXCEPTION 'Falha de integridade referencial: Os IDs encontrados para as duas contas são iguais (%). Rollback executado.', v_crm_id;
    END IF;

    -- 5. Atualizar EXCLUSIVAMENTE os 5 campos de autenticação de mauricio@m2knexus.com
    UPDATE accounts
    SET 
        "PasswordHash" = '$hashCrmBase64',
        "PasswordSalt" = '$saltCrmBase64',
        "PasswordIterations" = $iterations,
        "SecurityStamp" = replace(gen_random_uuid()::text, '-', ''),
        "UpdatedAtUtc" = NOW()
    WHERE "Id" = v_crm_id;

    -- 6. Validar que exatamente 1 linha foi atualizada para mauricio@m2knexus.com
    GET DIAGNOSTICS v_rows_affected = ROW_COUNT;
    IF v_rows_affected <> 1 THEN
        RAISE EXCEPTION 'Falha de integridade: Esperava atualizar exatamente 1 linha para mauricio@m2knexus.com, mas % foram afetadas. Rollback executado.', v_rows_affected;
    END IF;

    -- 7. Atualizar EXCLUSIVAMENTE os 5 campos de autenticação de admin@m2knexus.com
    UPDATE accounts
    SET 
        "PasswordHash" = '$hashAdminBase64',
        "PasswordSalt" = '$saltAdminBase64',
        "PasswordIterations" = $iterations,
        "SecurityStamp" = replace(gen_random_uuid()::text, '-', ''),
        "UpdatedAtUtc" = NOW()
    WHERE "Id" = v_admin_id;

    -- 8. Validar que exatamente 1 linha foi atualizada para admin@m2knexus.com
    GET DIAGNOSTICS v_rows_affected = ROW_COUNT;
    IF v_rows_affected <> 1 THEN
        RAISE EXCEPTION 'Falha de integridade: Esperava atualizar exatamente 1 linha para admin@m2knexus.com, mas % foram afetadas. Rollback executado.', v_rows_affected;
    END IF;

    -- 9. Revogar EXCLUSIVAMENTE as sessões ativas das duas contas administrativas
    UPDATE user_sessions
    SET "RevokedAtUtc" = NOW()
    WHERE "AccountId" IN (v_crm_id, v_admin_id) 
      AND "RevokedAtUtc" IS NULL;

    -- Nenhuma outra conta, tenant, workspace, permissão ou tabela é tocada.
END `$`$;
"@

$sql | docker exec -i m2k-postgres psql -U m2k_admin -d m2k_saas -v ON_ERROR_STOP=1
if ($LASTEXITCODE -ne 0) {
    throw "Falha ao aplicar atualização atômica no PostgreSQL (Código $LASTEXITCODE). Rollback automático efetuado."
}

# -----------------------------------------------------------------------------
# ETAPA 5: Auditoria Local de Sucesso (sem registrar senhas)
# -----------------------------------------------------------------------------
$logDir = Join-Path $ProjectRoot "logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logFile = Join-Path $logDir ("m2k-security-" + (Get-Date -Format "yyyy-MM-dd") + ".log")
$ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
Add-Content -Path $logFile -Value "[$ts] [INFO] Senhas independentes atualizadas com sucesso para mauricio@m2knexus.com e admin@m2knexus.com via transação atômica restrita." -Encoding UTF8

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Green
Write-Host "   SENHAS INDEPENDENTES ATUALIZADAS COM SUCESSO!                      " -ForegroundColor Green
Write-Host "   * mauricio@m2knexus.com: Senha e Salt independentes (Owner)         " -ForegroundColor White
Write-Host "   * admin@m2knexus.com:    Senha e Salt independentes (PlatformAdmin) " -ForegroundColor White
Write-Host "   * Preservação total: Nenhuma configuração ou dado de CRM modificado." -ForegroundColor Gray
Write-Host "======================================================================" -ForegroundColor Green
Write-Host ""
