---
name: daily-engineering-kickoff
description: Rotina obrigatória de início de dia (Morning Standup / Health Check). Mata processos que travam portas (5298), alinha branch develop com origin, roda build (.NET 10), executa bateria de testes unitários, checa tarefas ativas em .ai/handoffs/ e emite briefing executivo de 10 linhas.
---

# Daily Engineering Kickoff & Sanity Check (M2K SaaS)

Esta skill deve ser executada pelo agente antes de iniciar qualquer trabalho de codificação do dia, ou sob o comando:
> *"Roda o kickoff matinal"* / *"Daily kickoff"* / *"Sanity check"*

---

## 1. Passo a Passo de Execução

### Passo 1: Higiene de Processos & Portas (Windows)
Encerra processos travados em segundo plano que bloqueiam as DLLs de `bin/Debug/net10.0/` ou a porta de desenvolvimento (5298).
```powershell
$proc = (Get-NetTCPConnection -LocalPort 5298 -ErrorAction SilentlyContinue).OwningProcess
if ($proc) {
    Stop-Process -Id $proc -Force
    Write-Host "Porta 5298 liberada (PID $proc finalizado)."
}
```

### Passo 2: Sincronização do Git & Verificação de Branch
Garante que a base de trabalho está em `develop` e atualizada com o repositório remoto:
```powershell
git checkout develop
git fetch origin develop
git status -s
```
*Se houver divergência ou commits remotos não mesclados, alertar o desenvolvedor antes de alterar código.*

### Passo 3: Compilação Limpa (.NET 10)
Garante integridade de build com 0 erros e 0 warnings:
```powershell
dotnet build "M2K n8n Saas.sln"
```

### Passo 4: Execução da Bateria de Testes
Verifica se todas as suites unitárias passam (regra: 100% verde):
```powershell
dotnet test "tests/M2K.UnitTests/M2K.UnitTests.csproj"
```

### Passo 5: Mapeamento de Tarefas Ativas & Handoffs
Inspeciona os arquivos mais recentes na pasta `.ai/handoffs/` e `.ai/skills/` ativas para identificar o estado da última sessão e os próximos passos.

---

## 2. Formato do Briefing Executivo Emitido ao Usuário

Ao concluir a rotina, o agente **deve emitir um resumo conciso** no seguinte formato:

```markdown
☀️ Kickoff de Engenharia Concluído:
• Git: develop [atualizada / pendente] com origin/develop (commit <hash>)
• Portas & Processos: Porta 5298 limpa e pronta para dotnet run
• Compilação (.NET 10): Êxito (<0> Erros, <0> Avisos)
• Testes Unitários: <X>/<X> Aprovados (100% Verdes)
• Tarefa / Contexto Ativo: TASK-<ID> (.ai/skills/<skill-name>)
• Foco Recomendado para Hoje: <Resumo em 1 frase das ações prioritárias>
```
