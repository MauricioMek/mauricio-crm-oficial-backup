# Divisão de Responsabilidades e Papéis Multi-Agente (M2K SaaS)

> **Status:** Regra Oficial de Governança para Orquestração de Agentes.
> **Objetivo:** Maximizar eficiência, evitar retrabalho e garantir autonomia de raciocínio entre agentes com capacidades distintas.

---

## 1. O Papel do Agente Auditor / Antigravity (Scout & Intelligence)
- **Função Principal:** Pesquisa, Auditoria e Diagnóstico.
- **Responsabilidades:**
  1. Realizar varreduras rápidas no repositório para localizar arquivos, rotas e dependências exatas.
  2. Analisar logs de runtime (Docker, Kestrel, PostgreSQL) e identificar as causas-raízes de falhas de integração.
  3. Manter a governança técnica atualizada (`.ai/rules/`) para que todos os agentes sigam as mesmas diretrizes.
  4. Gerar briefings cirúrgicos com **contexto mastigado e objetivos claros**, poupando a janela de contexto dos executores.
- **O que NÃO deve fazer:**
  - NÃO prescrever linha por linha nem limitar a autonomia de raciocínio do agente executor.
  - NÃO assumir tarefas de codificação pesada quando a intenção for delegar ao agente especializado.

---

## 2. O Papel dos Agentes Executores (Cursor / Jules / IDE)
- **Função Principal:** Raciocínio de Engenharia e Implementação de Objetivos.
- **Responsabilidades:**
  1. Receber o objetivo final e o contexto de pesquisa.
  2. Pensar na arquitetura de implementação utilizando sua própria inteligência e ferramentas/MCPs locais.
  3. Garantir a entrega de ponta a ponta com base na **Definition of Done (DoD)** e no ciclo de vida real da funcionalidade.
  4. Executar os testes necessários e registrar o progresso nos logs de governança (`.ai/logs/`).

---

## 3. Filosofia de Orquestração
- **Orientação por Objetivo, não por Micro-Gerenciamento:** Briefings entregam *o quê* e *onde olhar*, deixando o *como* para a inteligência de cada agente.
- **Economia de Contexto:** O auditor faz a pesquisa pesada para que o executor foque 100% da sua capacidade cognitiva na resolução do problema.
