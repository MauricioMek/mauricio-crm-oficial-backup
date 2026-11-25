<#
Simula uma mensagem recebida da Evolution API.

Uso (n8n):    .\test-whatsapp-flow.ps1 -TenantId <GUID> -Phone 11988887777 -Via n8n
Uso (direto): .\test-whatsapp-flow.ps1 -TenantId <GUID> -Phone 11988887777 -Via backend [-Secret <segredo>]

-Via n8n      envia o payload no formato Evolution para o webhook do workflow (precisa do TENANT_ID configurado no node
              "Mapear Mensagem"). Use -Test para a URL /webhook-test (workflow aguardando evento) ou omita para /webhook.
-Via backend  envia direto para POST /api/public/webhooks/whatsapp (valida so o M2K).
Envie duas vezes o mesmo -Phone: a segunda mensagem deve entrar no mesmo lead, sem duplicar.
#>
param(
    [Parameter(Mandatory = $true)][string]$TenantId,
    [string]$Phone = '11988887777',
    [string]$Name = 'Cliente Teste WhatsApp',
    [string]$Text = 'Ola, gostaria de agendar uma consulta.',
    [ValidateSet('n8n', 'backend')][string]$Via = 'n8n',
    [string]$N8nBase = 'http://localhost:5678',
    [string]$Backend = 'http://localhost:5298',
    [string]$Secret = '',
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$messageId = 'TEST' + [guid]::NewGuid().ToString('N').Substring(0, 16)
$ts = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()

if ($Via -eq 'n8n') {
    $segment = if ($Test) { 'webhook-test' } else { 'webhook' }
    $uri = "$N8nBase/$segment/evolution-messages"
    $body = @{
        event = 'messages.upsert'
        instance = 'm2k'
        data = @{
            key = @{ remoteJid = "55$Phone@s.whatsapp.net"; fromMe = $false; id = $messageId }
            pushName = $Name
            message = @{ conversation = $Text }
            messageType = 'conversation'
            messageTimestamp = $ts
        }
    } | ConvertTo-Json -Depth 6
    $headers = @{}
} else {
    $uri = "$Backend/api/public/webhooks/whatsapp"
    $body = @{
        tenantId = $TenantId; phone = $Phone; customerName = $Name; messageText = $Text
        messageId = $messageId; timestampUtc = [DateTimeOffset]::UtcNow.ToString('o')
    } | ConvertTo-Json
    $headers = @{}
    if ($Secret) { $headers['X-Webhook-Secret'] = $Secret }
}

Write-Host "POST $uri"
try {
    $resp = Invoke-RestMethod -Uri $uri -Method Post -ContentType 'application/json' -Body $body -Headers $headers
    Write-Host 'OK:' ($resp | ConvertTo-Json -Compress)
} catch {
    Write-Host 'FALHOU:' $_.Exception.Message
    if ($_.ErrorDetails.Message) { Write-Host $_.ErrorDetails.Message }
    exit 1
}
