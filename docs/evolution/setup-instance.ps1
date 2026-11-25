# Cria a instancia WhatsApp na Evolution API local e imprime o QR Code (base64).
# Uso:
#   .\docs\evolution\setup-instance.ps1
#   .\docs\evolution\setup-instance.ps1 -InstanceName m2k-nexus
param(
    [string]$BaseUrl = "http://localhost:8082",
    [string]$ApiKey = $env:EVOLUTION_API_KEY,
    [string]$InstanceName = "m2k-clinica",
    [string]$WebhookUrl = "http://m2k-n8n:5678/webhook/evolution-messages"
)

$ErrorActionPreference = "Stop"
$headers = @{ apikey = $ApiKey; "Content-Type" = "application/json" }

Write-Host "Evolution API: $BaseUrl"
try {
    Invoke-RestMethod -Uri $BaseUrl -Headers @{ apikey = $ApiKey } | Out-Null
} catch {
    throw "Evolution API indisponivel em $BaseUrl. Suba com: docker compose up -d m2k-evolution"
}

$body = @{
    instanceName = $InstanceName
    integration  = "WHATSAPP-BAILEYS"
    qrcode       = $true
    webhook      = @{
        enabled  = $true
        url      = $WebhookUrl
        byEvents = $true
        events   = @("MESSAGES_UPSERT")
    }
} | ConvertTo-Json -Depth 6

Write-Host "Criando instancia '$InstanceName'..."
try {
    $created = Invoke-RestMethod -Method Post -Uri "$BaseUrl/instance/create" -Headers $headers -Body $body
} catch {
    $status = $_.Exception.Response.StatusCode.value__
    if ($status -eq 403 -or $status -eq 409) {
        Write-Host "Instancia ja existe. Solicitando novo QR..."
        $created = Invoke-RestMethod -Method Get -Uri "$BaseUrl/instance/connect/$InstanceName" -Headers $headers
    } else {
        throw
    }
}

$qr = $created.qrcode.base64
if (-not $qr) { $qr = $created.base64 }
if (-not $qr) {
    $connect = Invoke-RestMethod -Method Get -Uri "$BaseUrl/instance/connect/$InstanceName" -Headers $headers
    $qr = $connect.base64
    if (-not $qr) { $qr = $connect.qrcode.base64 }
}

if ($qr) {
    $out = Join-Path $PSScriptRoot "$InstanceName-qrcode.txt"
    Set-Content -Path $out -Value $qr -Encoding utf8
    Write-Host "QR (base64) salvo em $out"
    Write-Host "No celular: WhatsApp > Aparelhos conectados > Conectar um aparelho."
    if ($qr.StartsWith("data:image")) {
        $html = Join-Path $PSScriptRoot "$InstanceName-qrcode.html"
        @"
<!DOCTYPE html><meta charset="utf-8"><title>QR $InstanceName</title>
<body style="font-family:sans-serif;text-align:center;background:#111;color:#eee">
<h1>$InstanceName</h1>
<img alt="QR Code" src="$qr" style="width:320px;height:320px;background:#fff;padding:12px"/>
</body>
"@ | Set-Content -Path $html -Encoding utf8
        Write-Host "Abra no navegador: $html"
        Start-Process $html
    }
} else {
    Write-Host "Resposta sem QR. Estado atual:"
    $created | ConvertTo-Json -Depth 6
}

Write-Host "Webhook de mensagens: $WebhookUrl"
Write-Host "Importe docs/n8n/workflow-whatsapp-lead.json e troque o tenantId pelo GUID do tenant."
