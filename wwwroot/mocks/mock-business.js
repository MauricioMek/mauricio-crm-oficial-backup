/**
 * Mock Business Resources Service (Isolated UX Prototype for CP6-F)
 * Products, Services, Price Books, Document Vault & Attachments
 */
(function () {
  const initialProducts = [
    {
      id: 'prod-1',
      name: 'Implementação Plataforma M2K Cloud Enterprise',
      code: 'SRV-M2K-ENT',
      category: 'Serviços Especializados',
      type: 'service',
      price: 24900.00,
      currency: 'BRL',
      billingCycle: 'one-time',
      status: 'active',
      description: 'Setup completo da arquitetura multi-tenant, instâncias n8n dedicadas e integração com WhatsApp oficial.'
    },
    {
      id: 'prod-2',
      name: 'Assinatura Mensal M2K SaaS Scale (Até 25 Usuários)',
      code: 'SUB-M2K-SCALE',
      category: 'Software / Assinatura',
      type: 'subscription',
      price: 2890.00,
      currency: 'BRL',
      billingCycle: 'monthly',
      status: 'active',
      description: 'Licença corporativa com banco PostgreSQL isolado, automações ilimitadas e SLA prioritário.'
    },
    {
      id: 'prod-3',
      name: 'Pacote de Créditos de IA & Transcrição Operacional',
      code: 'ADD-AI-PACK',
      category: 'Add-on / Consumo',
      type: 'product',
      price: 950.00,
      currency: 'BRL',
      billingCycle: 'one-time',
      status: 'active',
      description: '10.000 requisições do copiloto comercial e transcrição automática de áudios de clientes.'
    }
  ];

  const initialFiles = [
    {
      id: 'file-1',
      name: 'Proposta_Comercial_TechCorp_V2.pdf',
      size: '1.4 MB',
      type: 'pdf',
      relatedEntity: 'TechCorp Logística (Empresa)',
      uploadedBy: 'Alexssander (Admin)',
      uploadedAt: '2026-03-20 14:10',
      downloadUrl: '#'
    },
    {
      id: 'file-2',
      name: 'Contrato_Prestacao_Servicos_Minuta_2026.docx',
      size: '480 KB',
      type: 'doc',
      relatedEntity: 'Varejo Alfa S/A (Oportunidade)',
      uploadedBy: 'Alexssander (Admin)',
      uploadedAt: '2026-03-18 10:25',
      downloadUrl: '#'
    },
    {
      id: 'file-3',
      name: 'Apresentacao_Institucional_M2K_Generic.pdf',
      size: '4.8 MB',
      type: 'pdf',
      relatedEntity: 'Geral / Repositório Central',
      uploadedBy: 'Sistema',
      uploadedAt: '2026-03-01 09:00',
      downloadUrl: '#'
    }
  ];

  class MockBusinessService {
    constructor() {
      this.products = JSON.parse(JSON.stringify(initialProducts));
      this.files = JSON.parse(JSON.stringify(initialFiles));
    }

    async getProducts() {
      return JSON.parse(JSON.stringify(this.products));
    }

    async createProduct(prod) {
      const newProd = {
        id: `prod-${Date.now()}`,
        name: prod.name || 'Novo Produto/Serviço',
        code: prod.code || `PRD-${Date.now().toString().slice(-4)}`,
        category: prod.category || 'Serviços',
        type: prod.type || 'service',
        price: parseFloat(prod.price) || 0.0,
        currency: 'BRL',
        billingCycle: prod.billingCycle || 'one-time',
        status: 'active',
        description: prod.description || ''
      };
      this.products.unshift(newProd);
      return JSON.parse(JSON.stringify(newProd));
    }

    async getFiles() {
      return JSON.parse(JSON.stringify(this.files));
    }

    async uploadFile(fileData) {
      const newFile = {
        id: `file-${Date.now()}`,
        name: fileData.name || 'documento_anexo.pdf',
        size: fileData.size || '750 KB',
        type: fileData.type || 'pdf',
        relatedEntity: fileData.relatedEntity || 'Repositório Central',
        uploadedBy: 'Alexssander (Admin)',
        uploadedAt: new Date().toISOString().replace('T', ' ').substring(0, 16),
        downloadUrl: '#'
      };
      this.files.unshift(newFile);
      return JSON.parse(JSON.stringify(newFile));
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.business = new MockBusinessService();
})();
