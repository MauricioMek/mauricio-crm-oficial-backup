---
name: m2k-whatsapp-hub-settings
description: Onde e como configurar o atendimento de WhatsApp com IA no M2K. Regras da empresa (horário, prazos, frete, instruções) ficam no módulo Atendimento Virtual da sidebar; o botão flutuante guarda só a governança do canal (conexão, IA liga/desliga, lista de silêncio). Use antes de criar qualquer campo novo de configuração do atendimento.
---

# Configurações do atendimento: módulo + hub

São duas superfícies com papéis diferentes. Não misture.

- **Módulo Atendimento Virtual** (`/app/attendance`, `Views.renderAttendance` em `wwwroot/app.js`, grupo "Inteligência & Negócios" da sidebar, libera com o módulo Comunicação do plano): regras da **empresa**. Horário, dias, prazos de entrega e retirada, frete por CEP/km e instruções para a IA. Tela espaçosa, com faixa de métricas ao vivo.
- **Hub flutuante do WhatsApp** (`initFloatingWaHub`): governança do **canal**. QR Code/conexão da Evolution, botão de ligar/desligar a IA, lista de silêncio e o Teste IA. Não coloque regras da empresa aqui; ele só aponta para o módulo.

## Contrato

- `GET /api/crm/whatsapp/assistant-profile` devolve `{ enabled, instructions, settings }`.
- `PUT` aceita o mesmo formato. `settings` é **opcional**: ausente = o servidor não toca em horário/prazos/frete. Isso protege o botão antigo "Salvar instruções", que só manda `enabled` e `instructions`. Presente = substitui o bloco inteiro (números vazios limpam).
- `settings`: `serviceDays` (int[] 0 domingo a 6 sábado, vazio = todos), `serviceStart`/`serviceEnd` (`HH:mm`, os dois ou nenhum), `pickupEstimateMinutes`/`deliveryEstimateMinutes` (1 a 1440 ou null), `originZipCode` (8 dígitos), `baseFee`, `franchiseKm`, `pricePerKm`.
- Validação fica em `WhatsAppAssistantSettings.Apply` (Application). O front só antecipa os erros óbvios; o servidor é a autoridade e devolve 400 com mensagem em português.
- Quem consome é `POST .../assistant-context` (`WhatsAppAssistantContext.cs`): `withinServiceWindow`, `cannedReply`, `estimates`, `freight`. O n8n não interpreta nada disso.

## Padrão de UI (inspirado no módulo de entrega do Zero Paper)

1. Faixa de resumo no topo com o estado real (aberto agora, frete de 4 km, prazos), recalculada a cada tecla. A prévia do frete espelha `WhatsAppFreight.Amount`: km inteiros cobrados, franquia abatida.
2. Seções numeradas, cada uma com uma dica de uma linha dizendo o que acontece quando o campo fica vazio ("vazio oculta o prazo").
3. Dias da semana como chips com `aria-pressed`; horário com `input type="time"`; CEP com máscara `00000-000`.
4. Salvar faz um GET novo antes do PUT para não sobrescrever o liga/desliga da IA, que é alterado no hub (testado: desligar a IA no hub e salvar o módulo mantém a IA desligada). Estados: `Carregando...`, `Salvando...`, sucesso (toast e texto) e erro (`error-text`).
5. Os cálculos (máscara de CEP, aberto agora, frete de 4 km) vivem em `AttendanceCalc` e espelham `WhatsAppServiceWindow` e `WhatsAppFreight`; mude os dois lados juntos.
6. Esconder elementos dentro do drawer só funciona com `[hidden]` por causa da regra `.wa-hub-drawer [hidden] { display:none !important }` (`.btn` define `display`).

## Ao adicionar um campo

Coluna no `Tenant` e migration; campo no `WhatsAppAssistantSettingsDto` e em `Apply`; leitura em `GetWhatsAppAssistantContextQueryHandler`; campo no módulo Atendimento Virtual com dica (regra da empresa) ou no hub (governança do canal); handoff. Dados sensíveis ou de outro tenant nunca entram no contexto público.
