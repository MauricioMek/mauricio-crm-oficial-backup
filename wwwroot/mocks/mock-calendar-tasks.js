/**
 * M2K Matrix CRM - Calendar & Tasks Mock Service
 * Clean architecture boundary: In-memory store and operations for scheduling,
 * calendar events, and operational task lists.
 */

(function () {
  'use strict';

  let events = [
    { id: 'ev-1', title: 'Reunião de Alinhamento Enterprise', start: '2026-09-22T14:00:00', end: '2026-09-22T15:00:00', type: 'meeting', responsible: 'Alex Silva', entityName: 'TechCorp Brasil', status: 'confirmed' },
    { id: 'ev-2', title: 'Apresentação Comercial & Demo M2K', start: '2026-09-23T10:30:00', end: '2026-09-23T11:30:00', type: 'demo', responsible: 'Dra. Beatriz', entityName: 'Hospital São Lucas', status: 'confirmed' },
    { id: 'ev-3', title: 'Follow-up de Fechamento de Contrato', start: '2026-09-24T16:00:00', end: '2026-09-24T16:30:00', type: 'followup', responsible: 'Alex Silva', entityName: 'Vanguarda Negócios', status: 'pending' },
    { id: 'ev-4', title: 'Onboarding Operacional - Fase 1', start: '2026-09-25T09:00:00', end: '2026-09-25T10:00:00', type: 'meeting', responsible: 'Equipe CS', entityName: 'Consultoria Nexus', status: 'confirmed' }
  ];

  let tasks = [
    { id: 'tsk-1', title: 'Enviar proposta comercial personalizada', status: 'pending', priority: 'high', dueDate: '2026-09-22', assignee: 'Alex Silva', entityType: 'Opportunity', entityName: 'Contrato Enterprise Alpha', completed: false },
    { id: 'tsk-2', title: 'Revisar cláusula de confidencialidade', status: 'in-progress', priority: 'medium', dueDate: '2026-09-23', assignee: 'Dra. Beatriz', entityType: 'Organization', entityName: 'TechCorp Brasil', completed: false },
    { id: 'tsk-3', title: 'Ligar para validar interesse em upgrade', status: 'overdue', priority: 'high', dueDate: '2026-09-20', assignee: 'Alex Silva', entityType: 'Lead', entityName: 'Carlos Mendonça', completed: false },
    { id: 'tsk-4', title: 'Cadastrar novos contatos da holding', status: 'completed', priority: 'low', dueDate: '2026-09-19', assignee: 'Equipe Operação', entityType: 'Organization', entityName: 'Grupo Vanguarda', completed: true },
    { id: 'tsk-5', title: 'Configurar automação n8n de boas-vindas', status: 'pending', priority: 'medium', dueDate: '2026-09-24', assignee: 'Alex Silva', entityType: 'Opportunity', entityName: 'Onboarding Digital', completed: false }
  ];

  const MockCalendarTasksService = {
    // Calendar API contracts
    async getEvents(filters = {}) {
      await new Promise(r => setTimeout(r, 20));
      return [...events];
    },

    async createEvent(eventData) {
      await new Promise(r => setTimeout(r, 20));
      const newEv = {
        id: 'ev-' + Date.now(),
        ...eventData,
        status: 'confirmed'
      };
      events.push(newEv);
      return newEv;
    },

    // Tasks API contracts
    async getTasks(filters = {}) {
      await new Promise(r => setTimeout(r, 20));
      let filtered = [...tasks];
      if (filters.view === 'my-tasks') {
        filtered = filtered.filter(t => t.assignee === 'Alex Silva');
      } else if (filters.view === 'today') {
        filtered = filtered.filter(t => t.dueDate === '2026-09-22');
      } else if (filters.view === 'overdue') {
        filtered = filtered.filter(t => t.status === 'overdue' || (t.dueDate < '2026-09-21' && !t.completed));
      } else if (filters.view === 'completed') {
        filtered = filtered.filter(t => t.completed);
      }
      return filtered;
    },

    async createTask(taskData) {
      await new Promise(r => setTimeout(r, 20));
      const newTask = {
        id: 'tsk-' + Date.now(),
        title: taskData.title || 'Nova Tarefa',
        status: 'pending',
        priority: taskData.priority || 'medium',
        dueDate: taskData.dueDate || new Date().toISOString().split('T')[0],
        assignee: taskData.assignee || 'Alex Silva',
        entityType: taskData.entityType || 'Lead',
        entityName: taskData.entityName || 'Geral',
        completed: false
      };
      tasks.unshift(newTask);
      return newTask;
    },

    async toggleTask(id) {
      await new Promise(r => setTimeout(r, 20));
      const task = tasks.find(t => t.id === id);
      if (task) {
        task.completed = !task.completed;
        task.status = task.completed ? 'completed' : 'pending';
      }
      return task;
    }
  };

  if (!window.M2K_Mocks) window.M2K_Mocks = {};
  window.M2K_Mocks.CalendarTasksService = MockCalendarTasksService;
})();
