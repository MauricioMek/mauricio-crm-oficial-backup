# Design QA — descrições contextuais do catálogo

## Evidências

- Fonte visual: `C:/Users/ALEXSS~1/AppData/Local/Temp/codex-clipboard-e2f332c0-12ca-4023-8f4a-b44afdcf6d34.png` (686 × 447 px).
- Implementação: `.ai/evidence/TASK-CATALOG-CONTEXT-CHIPS-001/implementation-services.jpg` (319 × 451 px, Browser in-app, DPR 1).
- Comparação conjunta: `.ai/evidence/TASK-CATALOG-CONTEXT-CHIPS-001/comparison-services.png`.
- Estado comparado: `clinica-vida-saude`, Catálogo de Serviços.
- Normalização: imagens mantidas na escala nativa e colocadas lado a lado; a implementação usa o viewport estreito disponível no Browser in-app.

## Achados e correção

- P1 inicial: os chips “Retirada” e “Entrega” apareciam no Catálogo de Serviços e descreviam um fluxo de produto físico.
- Correção: os chips agora dependem da visão selecionada.
- Serviços: “Agendamento com data e horário”, modalidades reais disponíveis e “Duração informada antes de agendar”.
- Produtos: “Retirada” e “Entrega”, com os tempos configurados pelo tenant.
- Verificação pós-correção: a comparação conjunta confirma a remoção completa de retirada/entrega na visão de serviços. A aba Produtos foi acionada e restaurou apenas as informações logísticas.

## Superfícies de fidelidade

- Fontes e tipografia: escala e pesos dos chips preservados.
- Espaçamento e layout: chips continuam quebrando naturalmente sem overflow.
- Cores e tokens: superfícies, bordas e contraste existentes preservados.
- Imagens e ativos: nenhum ativo novo ou modificado.
- Copy: cada visão usa termos diretamente relacionados à sua ação principal.

## Interações verificadas

- Abertura direta em `?tipo=servico`.
- Alternância Serviços → Produtos.
- Atualização imediata dos chips, busca, categorias e navegação inferior.
- Nenhum P0, P1 ou P2 remanescente.

final result: passed
