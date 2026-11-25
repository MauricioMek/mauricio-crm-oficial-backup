/**
 * Mock Forms & Capture Service (Isolated UX Prototype for CP6-F)
 * Generic Lead Capture, Web Forms, Landing Forms, Conversion Rates & Fields
 */
(function () {
  const initialForms = [
    {
      id: 'form-1',
      title: 'Diagnóstico Estratégico Empresarial (Landing V4)',
      slug: 'diagnostico-estrategico',
      status: 'active',
      submissionsCount: 142,
      conversionRate: '18.4%',
      targetPipeline: 'Pipeline Comercial Padrão',
      targetStage: 'Qualificação',
      fields: [
        { id: 'f1', label: 'Nome Completo', type: 'text', required: true },
        { id: 'f2', label: 'E-mail Corporativo', type: 'email', required: true },
        { id: 'f3', label: 'WhatsApp / Telefone', type: 'tel', required: true },
        { id: 'f4', label: 'Nome da Empresa', type: 'text', required: true },
        { id: 'f5', label: 'Faturamento Mensal', type: 'select', options: ['Até 50k', '50k - 200k', '200k - 1M', 'Acima de 1M'], required: true }
      ],
      publicUrl: 'https://m2k.cloud/f/diagnostico-estrategico',
      embedSnippet: '<iframe src="https://m2k.cloud/f/diagnostico-estrategico" width="100%" height="450" frameborder="0"></iframe>',
      createdAt: '2026-02-15'
    },
    {
      id: 'form-2',
      title: 'Solicitação de Proposta B2B / Orçamento',
      slug: 'solicitacao-proposta',
      status: 'active',
      submissionsCount: 68,
      conversionRate: '24.1%',
      targetPipeline: 'Pipeline Comercial Padrão',
      targetStage: 'Proposta Apresentada',
      fields: [
        { id: 'f1', label: 'Nome do Contato', type: 'text', required: true },
        { id: 'f2', label: 'E-mail Comercial', type: 'email', required: true },
        { id: 'f3', label: 'Escopo do Projeto', type: 'textarea', required: true },
        { id: 'f4', label: 'Prazo Desejado', type: 'text', required: false }
      ],
      publicUrl: 'https://m2k.cloud/f/solicitacao-proposta',
      embedSnippet: '<iframe src="https://m2k.cloud/f/solicitacao-proposta" width="100%" height="400" frameborder="0"></iframe>',
      createdAt: '2026-03-01'
    },
    {
      id: 'form-3',
      title: 'Formulário de Contato Direto (Rodapé)',
      slug: 'contato-direto',
      status: 'active',
      submissionsCount: 95,
      conversionRate: '9.8%',
      targetPipeline: 'Pipeline Comercial Padrão',
      targetStage: 'Novo Lead',
      fields: [
        { id: 'f1', label: 'Nome', type: 'text', required: true },
        { id: 'f2', label: 'E-mail', type: 'email', required: true },
        { id: 'f3', label: 'Mensagem', type: 'textarea', required: true }
      ],
      publicUrl: 'https://m2k.cloud/f/contato-direto',
      embedSnippet: '<iframe src="https://m2k.cloud/f/contato-direto" width="100%" height="320" frameborder="0"></iframe>',
      createdAt: '2026-01-20'
    }
  ];

  class MockFormsService {
    constructor() {
      this.forms = JSON.parse(JSON.stringify(initialForms));
    }

    async getForms() {
      return JSON.parse(JSON.stringify(this.forms));
    }

    async getFormById(id) {
      const found = this.forms.find(f => f.id === id);
      return found ? JSON.parse(JSON.stringify(found)) : null;
    }

    async createForm(formData) {
      const newForm = {
        id: `form-${Date.now()}`,
        title: formData.title || 'Novo Formulário de Captura',
        slug: (formData.title || 'novo-formulario').toLowerCase().replace(/[^a-z0-9]/g, '-'),
        status: 'active',
        submissionsCount: 0,
        conversionRate: '0.0%',
        targetPipeline: formData.targetPipeline || 'Pipeline Comercial Padrão',
        targetStage: formData.targetStage || 'Novo Lead',
        fields: formData.fields || [
          { id: 'f1', label: 'Nome Completo', type: 'text', required: true },
          { id: 'f2', label: 'E-mail', type: 'email', required: true },
          { id: 'f3', label: 'WhatsApp', type: 'tel', required: true }
        ],
        publicUrl: `https://m2k.cloud/f/${(formData.title || 'novo-formulario').toLowerCase().replace(/[^a-z0-9]/g, '-')}`,
        embedSnippet: `<iframe src="https://m2k.cloud/f/novo" width="100%" height="400" frameborder="0"></iframe>`,
        createdAt: new Date().toISOString().split('T')[0]
      };
      this.forms.unshift(newForm);
      return JSON.parse(JSON.stringify(newForm));
    }

    async updateForm(id, patch) {
      const idx = this.forms.findIndex(f => f.id === id);
      if (idx !== -1) {
        this.forms[idx] = { ...this.forms[idx], ...patch };
        return JSON.parse(JSON.stringify(this.forms[idx]));
      }
      return null;
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.forms = new MockFormsService();
})();
