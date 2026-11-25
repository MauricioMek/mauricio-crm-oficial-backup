/**
 * Mock Customization Service (Isolated UX Prototype for CP6-F)
 * Custom Fields, Enterprise Tags, Lead Statuses & Pipeline Stages Configuration
 */
(function () {
  const initialCustomFields = [
    { id: 'cf-1', targetEntity: 'Lead', label: 'Segmento de Atuação', key: 'segmento_atuacao', type: 'select', options: ['Logística', 'Varejo', 'Tecnologia', 'Saúde', 'Indústria'], required: true },
    { id: 'cf-2', targetEntity: 'Lead', label: 'Orçamento Anual Aprovado (BRL)', key: 'orcamento_anual', type: 'number', required: false },
    { id: 'cf-3', targetEntity: 'Opportunity', label: 'Decisor Técnico Responsável', key: 'decisor_tecnico', type: 'text', required: true },
    { id: 'cf-4', targetEntity: 'Opportunity', label: 'Data Desejada de Go-Live', key: 'data_go_live', type: 'date', required: false },
    { id: 'cf-5', targetEntity: 'Organization', label: 'CNPJ / Registro Fiscal', key: 'cnpj_registro', type: 'text', required: true }
  ];

  const initialTags = [
    { id: 'tag-1', name: 'High-Ticket', color: '#10b981', usageCount: 42 },
    { id: 'tag-2', name: 'Decisor C-Level', color: '#6366f1', usageCount: 88 },
    { id: 'tag-3', name: 'Risco de Churn', color: '#ef4444', usageCount: 15 },
    { id: 'tag-4', name: 'Indicação Direta', color: '#f59e0b', usageCount: 31 },
    { id: 'tag-5', name: 'Cliente Enterprise', color: '#06b6d4', usageCount: 19 }
  ];

  const initialPipelineStages = [
    { id: 'stage-1', name: 'Novo Lead', order: 1, probability: 10, color: '#94a3b8' },
    { id: 'stage-2', name: 'Qualificação', order: 2, probability: 25, color: '#60a5fa' },
    { id: 'stage-3', name: 'Reunião Agendada', order: 3, probability: 50, color: '#818cf8' },
    { id: 'stage-4', name: 'Proposta Apresentada', order: 4, probability: 75, color: '#f59e0b' },
    { id: 'stage-5', name: 'Em Negociação', order: 5, probability: 90, color: '#10b981' }
  ];

  class MockCustomizationService {
    constructor() {
      this.customFields = JSON.parse(JSON.stringify(initialCustomFields));
      this.tags = JSON.parse(JSON.stringify(initialTags));
      this.stages = JSON.parse(JSON.stringify(initialPipelineStages));
    }

    async getCustomFields() {
      return JSON.parse(JSON.stringify(this.customFields));
    }

    async createCustomField(field) {
      const newField = {
        id: `cf-${Date.now()}`,
        targetEntity: field.targetEntity || 'Lead',
        label: field.label || 'Novo Campo Customizado',
        key: (field.label || 'novo_campo').toLowerCase().replace(/[^a-z0-9]/g, '_'),
        type: field.type || 'text',
        options: field.options || [],
        required: !!field.required
      };
      this.customFields.push(newField);
      return JSON.parse(JSON.stringify(newField));
    }

    async getTags() {
      return JSON.parse(JSON.stringify(this.tags));
    }

    async createTag(tag) {
      const newTag = {
        id: `tag-${Date.now()}`,
        name: tag.name || 'Nova Tag',
        color: tag.color || '#10b981',
        usageCount: 0
      };
      this.tags.push(newTag);
      return JSON.parse(JSON.stringify(newTag));
    }

    async getPipelineStages() {
      return JSON.parse(JSON.stringify(this.stages));
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.customization = new MockCustomizationService();
})();
