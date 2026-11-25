---
name: m2k-central-atendimento-inteligente
description: Especificação e guia de implementação da Central de Atendimento Profissional M2K com IA. Cobre transbordo humano seguro (menu numérico anti-injection), sinalizador sonoro/visual, notificação no WhatsApp do dono, switch granular da IA (bolinha por conversa), mensagem de boas-vindas configurável, separação entre Link de Acompanhamento (/status/) e Link Pessoal (/d/), e conformidade rigorosa com LGPD (TTL 24h).
---

# Central de Atendimento Profissional & Inteligente (M2K SaaS)

## 1. Visão Geral
Transformar o M2K em uma central de atendimento omnichannel de nível corporativo para WhatsApp e Web. A IA resolve atendimentos rotineiros (80% das interações), mas quando a intervenção humana é necessária, ela realiza uma triagem segura e aciona o lojista com sinalizador em tempo real, respeitando rigorosamente a LGPD.

---

## 2. Arquitetura dos Dois Links (Acompanhamento vs. Pessoal)

### 2.1 Link de Acompanhamento do Pedido (`/status/{orderId}`)
- **Natureza:** Efêmero, read-only e específico de um único pedido/agendamento.
- **Ciclo de Vida:** Nasce imediatamente na confirmação do pedido (disponível na tela e enviado no WhatsApp).
- **Segurança & LGPD:** Não requer login nem consentimento de retenção; base legal é a *Execução de Contrato* (Art. 7º, V da LGPD). Não exibe dados de compras passadas.
- **Conteúdo:** Linha do tempo visual (`Recebido` ➔ `Em Preparo / Confirmado` ➔ `Concluído / Entregue`), detalhes do item e agendamento/entrega.
- **Imutabilidade:** O cliente não pode alterar preços, itens ou dados de um pedido em produção.

### 2.2 Link Pessoal do Cliente (`/d/{code}`)
- **Natureza:** Permanente (conta sem senha) para compras recorrentes e histórico.
- **Regra de Ouro:** **SÓ É GERADO NO SERVIDOR SE O CLIENTE DER OPT-IN EXPLÍCITO.**
- **Local do Convite:** Na tela de acompanhamento pós-pedido:
  > *"Deseja salvar seus dados para facilitar seus próximos pedidos? Ao ativar, geramos seu Link Pessoal para repetir pedidos com 1 clique e nossa IA no WhatsApp reconhece você."*
- **Se o cliente aceitar:**
  - Gera `/d/{code}` no banco.
  - Grava consentimento LGPD (`ConsentAt = DateTime.UtcNow`, `Source = "catalog_post_checkout"`).
  - Executa `RememberAddress` (guarda o endereço do cliente para preenchimento automático futuro).
  - Conecta o telefone ao `CustomerContext` seguro da IA.
- **Se o cliente recusar ou fechar:** Nenhum link `/d/` é criado. O cliente permanece como visitante anônimo.

---

## 3. Retenção de Dados Transitórios & LGPD (TTL 24h)
- Clientes visitantes (sem opt-in de conta):
  - Mensagens e dados transitórios de atendimento possuem tempo de vida útil (TTL) de **24 horas** após a conclusão do pedido/atendimento.
  - Um serviço em segundo plano (*Cleanup Job*) expurga esses registros temporários periodicamente, garantindo conformidade total com a LGPD e banco leve.

---

## 4. Segurança da IA & Tool Única (`request_human_intervention`)

### 4.1 Restrições da IA
- A IA **NÃO cancela pedidos**, **NÃO altera valores** e **NÃO acessa dados sensíveis** de clientes sem conta.
- A única ferramenta com efeito colateral ativo permitida para a IA é a de transbordo humano.

### 4.2 Triagem Fechada (Menu Numérico Anti-Injection)
Quando o cliente solicita um humano ou a IA detecta complexidade/ausência de cadastro para agendamento, ela apresenta opções numéricas fechadas:
```text
"Para direcionar ao especialista certo, digite o número da sua necessidade:
1 - Dúvida sobre pedido em andamento
2 - Agendamento, confirmação ou remarcação
3 - Dúvidas sobre procedimentos ou preparo de exames
4 - Pagamento, troco ou comprovante Pix
5 - Solicitação de cancelamento
6 - Outro assunto"
```
- **Por que numérico:** O input é validado estritamente como dígito (1 a 6). **Zero chance de Prompt Injection.**

### 4.3 Mecanismo da Tool
```json
{
  "name": "request_human_intervention",
  "description": "Aciona o atendente humano quando o cliente necessita de atendimento presencial/manual.",
  "parameters": {
    "reasonCode": 1, // 1 a 6
    "clientPhone": "5511999999999"
  }
}
```
- **Fusível:** Máximo de 1 disparo por sessão de atendimento.
- **Silenciamento (`Mute`):** Ao acionar a tool, a conversa entra em `WaitingHuman = true` e a IA se cala para não disputar a conversa com o atendente humano.

---

## 5. Sinalizador em Tempo Real (Painel Web + WhatsApp do Dono)

Ao executar o transbordo, o backend dispara três ações coordenadas:

1. **Alerta Visual no Painel do M2K:**
   - Badge pulsante no cabeçalho: `🔔 1 Cliente aguardando atendimento: [Alexssander • (2) Agendamento]`.
2. **Alerta Sonoro no Navegador:**
   - Efeito de campainha de balcão (*ding-dong* agradável via Web Audio API) para alertar a recepção/balcão.
3. **Notificação no WhatsApp Pessoal do Dono (`OwnerAlertPhone`):**
   - Disparo de mensagem direta:
     ```text
     🔔 M2K Alerta: Atendimento Humano Solicitado!
     👤 Cliente: Alexssander (11 98765-4321)
     🏷️ Motivo: [2] Agendamento ou remarcação
     👉 Conversar no WhatsApp: https://wa.me/5511987654321
     ```

---

## 6. Controle Granular da IA ("A Bolinha por Conversa")
No painel de atendimentos do M2K, cada conversa possui um indicador de 1 clique:
- 🟢 **Verde (IA Ativa):** A IA responde normalmente.
- ⏸️ **Laranja/Cinza (IA Pausada):** O atendente humano clica para assumir a conversa manualmente; a IA não responde nada enquanto estiver pausada.
- Ao concluir a conversa humana, o atendente clica novamente e a IA volta a ficar 🟢 **Ativa**.

---

## 7. Mensagem de Boas-Vindas Configurável
- Campo nas configurações do tenant: `AiWelcomeMessage` (máx. 300 caracteres).
- Permite ao dono definir o tom da abertura, saudação inicial e link do catálogo/serviços.

---

## 8. Separação de Serviços vs. Produtos no Catálogo
- **Serviços (`Type == 1`):** Duração estimada (`EstimatedDurationMinutes`), modalidade (presencial/online/domicílio), requisitos prévios e agendamento de data/turno (sem frete por CEP nem tempo de motoboy).
- **Produtos (`Type == 0`):** Quantidade, observação, retirada no balcão e entrega com frete por CEP.
