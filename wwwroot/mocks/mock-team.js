/**
 * Mock Team & Permissions Service (Isolated UX Prototype for CP6-F)
 * Collaborators, Roles Matrix (Admin, Manager, SDR, Closer), Invitations & Tenant Memberships
 */
(function () {
  const initialMembers = [
    {
      id: 'usr-1',
      name: 'Alexssander (Você)',
      email: 'admin@m2k.cloud',
      role: 'Owner / Admin',
      status: 'active',
      department: 'Diretoria & Tecnologia',
      lastLogin: 'Agora mesmo',
      avatar: 'AL'
    },
    {
      id: 'usr-2',
      name: 'Mariana Costa',
      email: 'mariana.costa@m2k.cloud',
      role: 'Gerente Comercial',
      status: 'active',
      department: 'Vendas Corporativas',
      lastLogin: 'Há 25 minutos',
      avatar: 'MC'
    },
    {
      id: 'usr-3',
      name: 'Lucas Ferreira',
      email: 'lucas.sdr@m2k.cloud',
      role: 'SDR / Pré-vendas',
      status: 'active',
      department: 'Captação & Inbound',
      lastLogin: 'Há 2 horas',
      avatar: 'LF'
    },
    {
      id: 'usr-4',
      name: 'Beatriz Lima',
      email: 'beatriz.closer@m2k.cloud',
      role: 'Closer / Executiva de Contas',
      status: 'active',
      department: 'Vendas Corporativas',
      lastLogin: 'Ontem às 18:40',
      avatar: 'BL'
    }
  ];

  const initialRoles = [
    { id: 'role-1', name: 'Owner / Admin', description: 'Acesso irrestrito a configurações do tenant, integrações, auditoria e billing.', permissionsCount: 48 },
    { id: 'role-2', name: 'Gerente Comercial', description: 'Visualização de todos os pipelines, relatórios de conversão, reatribuição de leads.', permissionsCount: 36 },
    { id: 'role-3', name: 'Closer / Executivo de Contas', description: 'Gestão de oportunidades próprias, reuniões, propostas e fechamentos.', permissionsCount: 22 },
    { id: 'role-4', name: 'SDR / Pré-vendas', description: 'Captação de leads, atendimento inicial via WhatsApp e qualificação.', permissionsCount: 16 }
  ];

  const initialInvites = [
    { id: 'inv-1', email: 'novo.consultor@m2k.cloud', role: 'Closer / Executivo de Contas', sentAt: '2026-03-20', status: 'pending' }
  ];

  class MockTeamService {
    constructor() {
      this.members = JSON.parse(JSON.stringify(initialMembers));
      this.roles = JSON.parse(JSON.stringify(initialRoles));
      this.invites = JSON.parse(JSON.stringify(initialInvites));
    }

    async getMembers() {
      return JSON.parse(JSON.stringify(this.members));
    }

    async getRoles() {
      return JSON.parse(JSON.stringify(this.roles));
    }

    async getInvites() {
      return JSON.parse(JSON.stringify(this.invites));
    }

    async inviteMember(inviteData) {
      const newInv = {
        id: `inv-${Date.now()}`,
        email: inviteData.email,
        role: inviteData.role || 'SDR / Pré-vendas',
        sentAt: new Date().toISOString().split('T')[0],
        status: 'pending'
      };
      this.invites.unshift(newInv);
      return JSON.parse(JSON.stringify(newInv));
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.team = new MockTeamService();
})();
