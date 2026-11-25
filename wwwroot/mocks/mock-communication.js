/**
 * M2K Matrix CRM - Communication & Inbox Mock Service
 * Clean architecture boundary: In-memory multi-channel conversations (WhatsApp, Email, Internal),
 * templates library, and human handoff states.
 */

(function () {
  'use strict';

  let conversations = [
    {
      id: 'conv-1',
      contactName: 'Carlos Mendonça',
      organization: 'TechCorp Brasil',
      channel: 'whatsapp',
      lastMessage: 'Perfeito Alex, vou apresentar a proposta para o conselho hoje.',
      timestamp: '14:32',
      unread: true,
      status: 'human_handled',
      assignedTo: 'Alex Silva',
      messages: [
        { id: 'm1', sender: 'Carlos Mendonça', text: 'Boa tarde, tudo bem? Conseguem enviar a minuta comercial com as especificações?', time: '14:10', isMe: false },
        { id: 'm2', sender: 'Alex Silva', text: 'Olá Carlos! Com certeza, minuta e proposta técnica acabam de ser anexadas.', time: '14:15', isMe: true },
        { id: 'm3', sender: 'Carlos Mendonça', text: 'Perfeito Alex, vou apresentar a proposta para o conselho hoje.', time: '14:32', isMe: false }
      ]
    },
    {
      id: 'conv-2',
      contactName: 'Dra. Mariana Rios',
      organization: 'Hospital São Lucas',
      channel: 'email',
      lastMessage: 'Confirmamos o horário da demonstração do módulo clínico para amanhã.',
      timestamp: '11:45',
      unread: false,
      status: 'human_handled',
      assignedTo: 'Dra. Beatriz',
      messages: [
        { id: 'm4', sender: 'Dra. Beatriz', text: 'Prezada Dra. Mariana, segue confirmação da apresentação para quarta-feira.', time: '10:00', isMe: true },
        { id: 'm5', sender: 'Dra. Mariana Rios', text: 'Confirmamos o horário da demonstração do módulo clínico para amanhã.', time: '11:45', isMe: false }
      ]
    },
    {
      id: 'conv-3',
      contactName: 'Roberto Vasconcelos',
      organization: 'Vanguarda Holding',
      channel: 'whatsapp',
      lastMessage: 'Qual o SLA de atendimento para o plano Enterprise?',
      timestamp: 'Ontem',
      unread: false,
      status: 'bot_active',
      assignedTo: 'Bot M2K',
      messages: [
        { id: 'm6', sender: 'Roberto Vasconcelos', text: 'Qual o SLA de atendimento para o plano Enterprise?', time: '18:20', isMe: false }
      ]
    }
  ];

  let templates = [
    { id: 'tpl-1', title: 'Apresentação Comercial Inicial', channel: 'whatsapp', content: 'Olá {{nome}}! Tudo bem? Me chamo {{usuario}} da M2K. Vi que você demonstrou interesse em modernizar a infraestrutura de CRM da {{empresa}}.' },
    { id: 'tpl-2', title: 'Envio de Proposta e Minuta', channel: 'email', content: 'Prezado(a) {{nome}}, segue anexa a nossa proposta técnico-comercial personalizada para a {{empresa}}. Permanecemos à disposição.' },
    { id: 'tpl-3', title: 'Follow-up Pós Demonstração', channel: 'whatsapp', content: 'Olá {{nome}}, passando para saber se você e o time tiveram a oportunidade de avaliar os pontos abordados na demonstração.' }
  ];

  const MockCommunicationService = {
    async getConversations(filter = {}) {
      await new Promise(r => setTimeout(r, 20));
      return [...conversations];
    },

    async getConversation(id) {
      await new Promise(r => setTimeout(r, 10));
      return conversations.find(c => c.id === id) || null;
    },

    async sendMessage(convId, text) {
      await new Promise(r => setTimeout(r, 20));
      const conv = conversations.find(c => c.id === convId);
      if (conv) {
        const msg = {
          id: 'm-' + Date.now(),
          sender: 'Alex Silva',
          text,
          time: new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' }),
          isMe: true
        };
        conv.messages.push(msg);
        conv.lastMessage = text;
        conv.timestamp = msg.time;
        return msg;
      }
      return null;
    },

    async toggleHandoff(convId) {
      await new Promise(r => setTimeout(r, 20));
      const conv = conversations.find(c => c.id === convId);
      if (conv) {
        conv.status = conv.status === 'bot_active' ? 'human_handled' : 'bot_active';
      }
      return conv;
    },

    async getTemplates() {
      await new Promise(r => setTimeout(r, 10));
      return [...templates];
    }
  };

  if (!window.M2K_Mocks) window.M2K_Mocks = {};
  window.M2K_Mocks.CommunicationService = MockCommunicationService;
})();
