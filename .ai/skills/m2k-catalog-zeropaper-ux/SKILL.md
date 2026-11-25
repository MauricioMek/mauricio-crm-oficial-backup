---
name: m2k-catalog-zeropaper-ux
description: Contexto completo da reformulação do Catálogo & Cardápio M2K no padrão Zero Paper. Contém arquitetura de backend já concluída (.NET 10/EF Core), governança de design, checklist de UX/UI pendente (Painel do Lojista e Vitrine Pública) e credenciais de teste.
---

# M2K Catálogo & Cardápio (Padrão Zero Paper) — Contexto & Handoff

## 1. Visão Geral & Objetivo
Elevar o módulo de **"Vitrine & Cardápio"** do M2K (`M2K n8n Saas`) ao nível de maturidade e taxa de conversão do **Zero Paper** (`C:\Users\Alexssander\Desktop\Programação\ZeroPaper`), tanto na gestão do lojista (backoffice simples e ágil) quanto na experiência do cliente (celular ergonômico e desktop com carrinho lateral).

---

## 2. Estado Atual do Backend (100% Concluído & Testado)
O backend em C# .NET 10 e EF Core foi completamente implementado, migrado e testado.
- **Build:** 0 Erros, 0 Avisos (`dotnet build "M2K n8n Saas.sln"`).
- **Testes:** 155 testes unitários aprovados (`dotnet test "tests/M2K.UnitTests/M2K.UnitTests.csproj"`).

### 2.1 Modelos & Banco de Dados:
- **Entidade `ProductCategory`** (`src/M2K.Domain/Entities/ProductCategory.cs`):
  - Tabela `crm_product_categories` com `TenantId`, `Name`, `ImageUrl`, `DisplayOrder`, `IsActive`.
- **Vínculo em `Product`** (`src/M2K.Domain/Entities/Product.cs`):
  - `CategoryId` (FK opcional para categoria), `ImageUrl`, `AccentLabel`, `DisplayOrder`, `EstimatedDurationMinutes`.
- **Migration aplicada:** `20261103152100_ProductCategories.cs`.

### 2.2 Endpoints da API Disponíveis:
- **Gestão de Categorias (Backoffice):**
  - `GET /api/crm/categories` -> Lista categorias ordenadas com contagem de produtos (`total`, `visible`, `missingPhotos`).
  - `POST /api/crm/categories` -> Cria categoria com nome, foto opcional e ordem.
  - `PUT /api/crm/categories/{id}` -> Edita nome, foto e status ativo.
  - `DELETE /api/crm/categories/{id}` -> Remove categoria (desvincula produtos com FK SET NULL).
- **Gestão Ágil de Produtos (Backoffice):**
  - `PATCH /api/crm/products/{id}/status` -> Alterna visibilidade com 1 clique (`isActive`).
  - `GET /api/crm/products/missing-photos` -> Devolve lista rápida de produtos sem foto para upload em lote.
- **Vitrine Pública do Cliente:**
  - `GET /api/crm/catalog/{slug}` -> Retorna dados do tenant, regras de entrega/retirada, lista ordenada de `Categories` (id, nome, foto, ordem) e `Products` com `categoryId`.
  - `POST /api/crm/catalog/{slug}/freight` -> Calcula frete por CEP com cache e distância real.
  - `POST /api/crm/catalog/{slug}/orders` -> Recebe pedido, calcula frete no servidor, aceita `PaymentMethod` (Pix, Dinheiro, Cartão, Balcão) e `ChangeFor` (troco), gerando oportunidade no CRM e notas completas.

---

## 3. Diretrizes de UX/UI (O Padrão Zero Paper)

### 3.1 Blindagem Visual & Governança de Cores (Mobile)
- **Fundo da página:** Fundo creme/off-white suave (`#faf7f2` ou `#f8f6f0`). **Nunca usar preto fúnebre nem verde-neon na base.**
- **Cards dos Produtos:** Retangulares, horizontais, fundo branco puro (`#ffffff`), cantos arredondados (`14px` a `16px`), sombra sutil (`0 2px 8px rgba(0,0,0,0.04)`).
  - Lado esquerdo: Nome em negrito, descrição concisa cinza, preço destacado (`#18181b`), badge de destaque se houver.
  - Lado direito: Foto quadrada arredondada (`72x72px` ou `80x80px`, `object-fit: cover`).
  - Botão de adicionar ou selo `+ 1 no pedido` intuitivo.
- **Botões de Ação Principal:** Preto sólido (`#18181b` ou `#09090b`) com texto branco em alto contraste, legível sob a luz do sol.
- **Cor Primária do Tenant:** Apenas para detalhes finos (accent: linhas de destaque, badge de categoria ativa, logo).

### 3.2 Vantagem de Desktop (Superior ao Zero Paper)
- O Zero Paper no PC apenas centraliza uma coluna estreita de celular.
- O M2K no desktop usa **duas colunas confortáveis**:
  - **Coluna Esquerda (65-70%):** Vitrine ampla com grade de produtos e abas de categorias.
  - **Coluna Direita (30-35%):** Carrinho lateral fixo/aberto em tempo real, permitindo ver itens, subtotal e avançar direto para o checkout sem modais intrusivos.

---

## 4. Backlog de Execução de UX/UI (Para retomar amanhã)

### Frente 1: Painel do Lojista (`/app/products` em `wwwroot/app.js` e `app.css`)
- [ ] **Limpar o topo:** Eliminar o antigo card escuro com rádio buttons e color pickers partidos.
- [ ] **Barra de Métricas do Topo:**
  - Chips limpos: `X Categorias`, `Y Produtos`, `Z Visíveis`, `W Sem Foto`.
  - O chip `Sem Foto` deve ser interativo e abrir direto o modal de upload em lote (`GET /api/crm/products/missing-photos`).
- [ ] **Ação Rápida de Compartilhamento:**
  - Botão limpo `[ 🔗 Link do Cardápio ]` no topo.
  - Modal com: Link curto `/d/{slug}`, link direto `/c/{slug}`, botão de 1 clique "Copiar" e QR Code em SVG/Canvas para imprimir.
- [ ] **Grid Visual de Categorias:**
  - Cards estilo pasta/categoria com foto de capa, nome, quantidade de itens e status.
  - Botão `+ Nova Categoria` com modal simples (Nome + Foto).
- [ ] **Gaveta / Visualização da Categoria Aberta:**
  - Ao clicar na categoria, lista de produtos com:
    - Foto miniatura + Nome + Preço.
    - Switch estilo iOS (verde ativo / cinza inativo) conectado ao `PATCH /api/crm/products/{id}/status` para ligar/desligar com 1 toque.
    - Botão de edição rápida do produto.

### Frente 2: Vitrine Pública do Cliente (`catalog.html`, `catalog.js`, `catalog.css`)
- [ ] **Carrossel de Categorias no Topo:**
  - Abas horizontais com foto circular de cada categoria + nome, com rolagem suave (scroll spy) até a seção correspondente.
- [ ] **Cards Horizontais de Produtos (Mobile):**
  - Aplicar o layout horizontal do Zero Paper com foto à direita e texto/preço à esquerda.
- [ ] **Modal Rico de Personalização de Item:**
  - Ao clicar em um produto: modal com foto grande, descrição completa, seletor de quantidade (+ / -), **total da linha dinâmico** (`Qtd × Preço`) e campo de observação ("sem cebola", "ponto da carne", etc.).
- [ ] **Barra Inferior Fixa em 3 Etapas:**
  - 1. `Cardápio` (navegando) -> Barra flutuante `Ver Sacola (X itens) • R$ Total`.
  - 2. `Carrinho / Sacola` -> Revisão com ajuste de quantidades, observações e escolha Entrega vs. Retirada (cálculo de frete por CEP).
  - 3. `Finalizar` -> Nome, Telefone, Endereço e **Forma de Pagamento** (Pix com chave/QR, Dinheiro com campo "Troco para quanto?", Cartão na maquininha ou Balcão).
- [ ] **Layout Desktop:**
  - Breakpoint `>= 1024px` ativando layout em 2 colunas com o carrinho aberto na lateral direita.

---

## 5. Credenciais & Ambiente de Teste
- **URL Base:** `http://localhost:5298` (ou a porta configurada no launchSettings).
- **Tenant de Teste:** `clinica-vida-saude` (ou o configurado para delivery).
- **Usuário de Teste:** `dr.clinica@m2kmatrix.com`
- **Senha:** `Password123!`
- **Link do Catálogo Público:** `http://localhost:5298/c/clinica-vida-saude`

---

## 6. Comandos Úteis & Resolução de Travas
- **Build:** `dotnet build "M2K n8n Saas.sln"`
- **Testes Unitários:** `dotnet test "tests/M2K.UnitTests/M2K.UnitTests.csproj"`
- **Se a porta 5298 estiver travada no Windows antes de compilar:**
  ```powershell
  $p = (Get-NetTCPConnection -LocalPort 5298 -ErrorAction SilentlyContinue).OwningProcess
  if ($p) { Stop-Process -Id $p -Force }
  ```
- **Rodar a aplicação:**
  ```powershell
  dotnet run --project "src/M2K.Web/M2K.Web.csproj"
  ```

---

## 7. Instruções para Limpeza / Descarte Pós-Finalização
Quando todas as telas de UX/UI estiverem finalizadas e aprovadas amanhã:
- Basta excluir a pasta `.ai/skills/m2k-catalog-zeropaper-ux/` e o arquivo `.ai/handoffs/TASK-CATALOG-ZEROPAPER-UX.yaml`.
- O repositório ficará 100% limpo, sem arquivos mortos.

