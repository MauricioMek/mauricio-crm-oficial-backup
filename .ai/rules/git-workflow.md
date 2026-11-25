# M2K Git & Agent Development Workflow

> **Status:** Authoritative Git and collaboration workflow for M2K n8n SaaS.
> **Audience:** Local Builders (Cursor, Claude, Codex, Antigravity) and Cloud QA (Jules on GitHub).
> **Scope:** Fluxo simplificado e unificado em `develop`, sem branches remotas duplicadas de agentes.

---

## 1. Branch Architecture

Para manter uma **Única Fonte da Verdade** local e eliminar merges manuais duplicados e conflitos entre worktrees, o fluxo foi unificado:

```text
develop (Branch de Desenvolvimento Unificada & Integração Contínua)
   ▲
   ├── Local Builders (Antigravity, Cursor, Claude, Codex)
   │     - Desenvolvem e integram diretamente no `develop` local
   │     - Validação rápida (dotnet build = 0 erros)
   │     - Testam localmente e sobem direto para o develop remoto
   │
   ▼
main (Branch de Produção / Release Estável)
   ▲
   └── Cloud QA (Jules no GitHub)
         - Opera na nuvem validando o `develop`
         - Executa suítes completas de testes e pentest
         - Abre e valida o Pull Request de `develop` para `main`
```

- **`develop`:** Branch oficial e ativa de desenvolvimento. Todo o código integrado no `develop` local deve compilar sem erros (`dotnet build`). O desenvolvedor valida localmente na máquina com o estado real do projeto.
- **`main`:** Baseline estável e pronta para produção / deploy na VPS.
- **Sem branches `agent/*` remotas:** Agentes não deixam branches remotas isoladas acumulando no GitHub. Todo trabalho é commitado no `develop` para que o usuário e outros agentes tenham o estado mais atualizado imediatamente.

---

## 2. Local Builder Lifecycle (Fast Track)

1. **Sincronizar `develop`:**
   ```bash
   git checkout develop
   git pull origin develop
   ```
2. **Implementar a Feature:** Desenvolver a lógica, handlers, endpoints ou interface na branch `develop`.
3. **Validação Rápida do Builder:**
   - Executar `dotnet build` (obrigatoriamente **0 erros e 0 warnings**).
   - Não executar baterias massivas de testes desnecessárias localmente (isso é papel do Jules na nuvem).
4. **Registro de Log & Handoff (OBRIGATÓRIO):**
   - Todo agente (Cursor, Claude, Codex, Antigravity) **DEVE** registrar sua entrega no seu respectivo log em `.ai/logs/<agente>.md` (adicionando a linha com Data, Tarefa, Hash do Commit e Escopo).
   - Atualizar/criar manifesto em `.ai/handoffs/` se a tarefa envolver risco ou entrega de módulo.
5. **Commit & Push:**
   ```bash
   git add .
   git commit -m "feat(<module>): <descrição objetiva>"
   git push origin develop
   ```

---

## 3. Cloud QA Lifecycle (Jules on GitHub)

1. **Freshness da Branch (REGRA OBRIGATÓRIA & CRÍTICA):**
   - **Nunca** iniciar auditoria ou tarefas a partir de branches antigas, branches locais defasadas ou forks desatualizados.
   - Qualquer prompt ou execução do Jules **DEVE** garantir como primeiro passo o checkout e rebase/pull da ponta atualizada de `develop` (`origin/develop`):
     ```bash
     git fetch origin develop
     git checkout origin/develop
     # ou ao criar branch de QA/teste:
     git checkout -B test/<nome-da-tarefa> origin/develop
     ```
   - O tempo de criação da branch de teste do Jules deve ser imediatamente posterior ou coincidente com a entrega do desenvolvedor no `develop`.
2. **Jules monitora e valida o `develop`:**
   - Jules é acionado para o Pull Request de **`develop` para `main`** ou auditoria pontual de handoff em cima do `origin/develop`.
3. **Bateria Completa de Testes:**
   - Jules roda a suíte de integração e validação de regressão na nuvem.
   - Jules realiza testes de robustez, validação de limites de autorização e integridade multi-tenant.
4. **Veredito Formal:**
   - Em caso de `PASS`, Jules aprova a promoção de `develop` para `main`.
   - Em caso de falha, Jules aponta exatamente o teste que quebrou no PR.

