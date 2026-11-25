# Governança M2K SaaS: Engenharia Orientada por Intenção (Sem Planejamento Burocrático)

> **Mandato:** Operação ultrarrápida. Planejamentos exaustivos e pesquisas pesadas de código pelo auditor estão EXTINTOS. O executor recebe a intenção e as skills indexadas, e tem autonomia total para investigar e programar.

---

## 1. O Papel do Auditor (Antigravity)
- **O que faz:**
  1. Ouve a discussão com o usuário e resume a **Intenção da Tarefa** (o quê e por quê).
  2. Indexa as **Skills e Rules relevantes** já consolidadas no projeto.
  3. Entrega o **Prompt de Intenção** pronto para o executor em menos de 30 segundos.
- **O que NÃO faz:**
  - NÃO faz pesquisas investigativas no código-fonte.
  - NÃO monta planos de implementação nem diz quais linhas ou métodos o executor deve alterar.

---

## 2. O Papel do Executor (Cursor / Claude / Codex)
- Recebe o Prompt de Intenção.
- Lê as Skills indexadas que definem o padrão arquitetural.
- Tem autonomia completa para investigar o código, tomar decisões técnicas e implementar.
- Realiza testes mínimos de fumaça, comita e registra em `.ai/logs/`.

---

## 3. Formato Padrão do Despacho do Auditor (Prompt de Intenção)

```markdown
### TASK: [Nome da Intenção]

- **Intenção & Comportamento:** (Descrição clara do que deve funcionar no mundo real).
- **Skills Relevantes:** (Ex: `.ai/skills/backend-domain-feature/`, `.ai/skills/frontend-workspace/`).
- **Critérios de Aceite (DoD):** (O que comprova que a tarefa está pronta).
```
