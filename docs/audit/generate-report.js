// Script gerador do relatório técnico completo em PDF
// M2K Nexus CRM - Auditoria Técnica e Arquitetura do Sistema
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

console.log('Iniciando compilação do relatório técnico M2K Nexus CRM...');

const htmlContent = `<!DOCTYPE html>
<html lang="pt-BR">
<head>
  <meta charset="UTF-8">
  <title>M2K NEXUS CRM — DOCUMENTAÇÃO TÉCNICA E ARQUITETURA DO SISTEMA</title>
  <style>
    @import url('https://fonts.googleapis.com/css2?family=Plus+Jakarta+Sans:wght@300;400;500;600;700;800&family=JetBrains+Mono:wght@400;500;600&family=Space+Grotesk:wght@600;700&display=swap');

    @page {
      size: A4;
      margin: 20mm 15mm 20mm 15mm;
      @bottom-right {
        content: counter(page);
        font-family: 'Plus Jakarta Sans', sans-serif;
        font-size: 8pt;
        color: #64748b;
      }
      @bottom-left {
        content: "M2K NEXUS CRM · Auditoria Técnica & Arquitetura";
        font-family: 'Plus Jakarta Sans', sans-serif;
        font-size: 8pt;
        color: #64748b;
      }
    }

    @page:first {
      margin: 0;
      @bottom-right { content: normal; }
      @bottom-left { content: normal; }
    }

    * {
      box-sizing: border-box;
      margin: 0;
      padding: 0;
    }

    body {
      font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
      font-size: 10pt;
      line-height: 1.6;
      color: #1e293b;
      background: #ffffff;
    }

    /* CAPA */
    .cover {
      page-break-after: always;
      height: 297mm;
      padding: 35mm 25mm 25mm 25mm;
      background: linear-gradient(135deg, #090d14 0%, #0f172a 60%, #042f2e 100%);
      color: #ffffff;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      position: relative;
      overflow: hidden;
    }

    .cover::before {
      content: "";
      position: absolute;
      top: -100px;
      right: -100px;
      width: 400px;
      height: 400px;
      background: radial-gradient(circle, rgba(16, 185, 129, 0.25) 0%, transparent 70%);
      border-radius: 50%;
    }

    .cover-brand {
      display: flex;
      align-items: center;
      gap: 12px;
      font-family: 'Space Grotesk', sans-serif;
      font-size: 14pt;
      font-weight: 700;
      letter-spacing: 2px;
      color: #10b981;
      text-transform: uppercase;
    }

    .cover-brand-icon {
      width: 32px;
      height: 32px;
      background: #10b981;
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      color: #04110c;
      font-weight: 900;
    }

    .cover-title-box {
      margin-top: 40mm;
    }

    .cover-tag {
      display: inline-block;
      padding: 6px 14px;
      background: rgba(16, 185, 129, 0.15);
      border: 1px solid rgba(16, 185, 129, 0.4);
      color: #34d399;
      border-radius: 999px;
      font-size: 9pt;
      font-weight: 600;
      letter-spacing: 1px;
      text-transform: uppercase;
      margin-bottom: 20px;
    }

    .cover-title {
      font-family: 'Space Grotesk', sans-serif;
      font-size: 28pt;
      font-weight: 800;
      line-height: 1.15;
      color: #ffffff;
      margin-bottom: 16px;
      letter-spacing: -0.5px;
    }

    .cover-subtitle {
      font-size: 12pt;
      font-weight: 400;
      color: #94a3b8;
      max-width: 520px;
      line-height: 1.5;
    }

    .cover-meta {
      border-top: 1px solid rgba(255, 255, 255, 0.15);
      padding-top: 15mm;
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 20px;
    }

    .cover-meta-item strong {
      display: block;
      font-size: 8pt;
      text-transform: uppercase;
      letter-spacing: 1.5px;
      color: #64748b;
      margin-bottom: 4px;
    }

    .cover-meta-item span {
      font-size: 10pt;
      color: #f1f5f9;
      font-weight: 500;
    }

    /* SUMÁRIO E CORPO */
    .toc-page {
      page-break-after: always;
      padding-top: 10mm;
    }

    h1.toc-title {
      font-family: 'Space Grotesk', sans-serif;
      font-size: 20pt;
      color: #0f172a;
      border-bottom: 3px solid #10b981;
      padding-bottom: 10px;
      margin-bottom: 25px;
    }

    .toc-list {
      list-style: none;
    }

    .toc-item {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      padding: 9px 0;
      border-bottom: 1px dotted #cbd5e1;
      font-size: 10.5pt;
    }

    .toc-item strong {
      color: #0f172a;
      font-weight: 600;
    }

    .toc-item span.page-num {
      color: #10b981;
      font-weight: 700;
      font-family: 'JetBrains Mono', monospace;
    }

    /* SEÇÕES DE CONTEÚDO */
    .chapter {
      page-break-before: always;
      padding-top: 5mm;
    }

    .chapter-number {
      font-family: 'JetBrains Mono', monospace;
      font-size: 11pt;
      font-weight: 700;
      color: #10b981;
      text-transform: uppercase;
      letter-spacing: 1.5px;
      margin-bottom: 6px;
    }

    h1.chapter-title {
      font-family: 'Space Grotesk', sans-serif;
      font-size: 18pt;
      font-weight: 700;
      color: #0f172a;
      border-bottom: 2px solid #e2e8f0;
      padding-bottom: 10px;
      margin-bottom: 20px;
    }

    h2 {
      font-family: 'Space Grotesk', sans-serif;
      font-size: 13pt;
      font-weight: 700;
      color: #1e293b;
      margin-top: 22px;
      margin-bottom: 10px;
      display: flex;
      align-items: center;
      gap: 8px;
    }

    h2::before {
      content: "";
      width: 4px;
      height: 16px;
      background: #10b981;
      border-radius: 2px;
      display: inline-block;
    }

    h3 {
      font-size: 11pt;
      font-weight: 600;
      color: #334155;
      margin-top: 16px;
      margin-bottom: 6px;
    }

    p {
      margin-bottom: 12px;
      color: #334155;
      text-align: justify;
    }

    ul, ol {
      margin-left: 20px;
      margin-bottom: 14px;
      color: #334155;
    }

    li {
      margin-bottom: 5px;
    }

    /* TABELAS */
    table {
      width: 100%;
      border-collapse: collapse;
      margin: 16px 0 22px 0;
      font-size: 9pt;
      page-break-inside: avoid;
    }

    th {
      background: #0f172a;
      color: #f8fafc;
      text-align: left;
      padding: 9px 12px;
      font-weight: 600;
      border: 1px solid #0f172a;
      letter-spacing: 0.5px;
    }

    td {
      padding: 8px 12px;
      border: 1px solid #e2e8f0;
      color: #334155;
      vertical-align: top;
    }

    tr:nth-child(even) td {
      background: #f8fafc;
    }

    /* BOXES E ALERTS */
    .alert-box {
      border-radius: 8px;
      padding: 12px 16px;
      margin: 16px 0;
      font-size: 9.5pt;
      page-break-inside: avoid;
    }

    .alert-info {
      background: #f0fdf4;
      border-left: 4px solid #10b981;
      color: #065f46;
    }

    .alert-warning {
      background: #fffbeb;
      border-left: 4px solid #f59e0b;
      color: #92400e;
    }

    .alert-danger {
      background: #fef2f2;
      border-left: 4px solid #ef4444;
      color: #991b1b;
    }

    .alert-dark {
      background: #0f172a;
      border-left: 4px solid #38bdf8;
      color: #f1f5f9;
    }

    .alert-title {
      font-weight: 700;
      margin-bottom: 4px;
      display: flex;
      align-items: center;
      gap: 6px;
    }

    /* CÓDIGO E COMANDOS */
    code {
      font-family: 'JetBrains Mono', monospace;
      font-size: 8.5pt;
      background: #f1f5f9;
      padding: 2px 5px;
      border-radius: 4px;
      color: #0f172a;
    }

    pre {
      background: #090d14;
      color: #f8fafc;
      padding: 14px;
      border-radius: 8px;
      font-family: 'JetBrains Mono', monospace;
      font-size: 8.5pt;
      line-height: 1.45;
      overflow-x: auto;
      margin: 14px 0 18px 0;
      border: 1px solid #1e293b;
      page-break-inside: avoid;
    }

    /* DIAGRAMAS */
    .diagram-container {
      background: #f8fafc;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      padding: 16px;
      margin: 18px 0;
      text-align: center;
      page-break-inside: avoid;
    }

    .diagram-container svg {
      max-width: 100%;
      height: auto;
    }

    .diagram-caption {
      margin-top: 8px;
      font-size: 8.5pt;
      color: #64748b;
      font-style: italic;
    }

    .badge {
      display: inline-block;
      padding: 2px 7px;
      font-size: 7.5pt;
      font-weight: 700;
      border-radius: 4px;
      text-transform: uppercase;
      letter-spacing: 0.5px;
    }
    .badge-green { background: #dcfce7; color: #166534; }
    .badge-blue { background: #e0f2fe; color: #075985; }
    .badge-amber { background: #fef3c7; color: #92400e; }
    .badge-purple { background: #f3e8ff; color: #6b21a8; }
  </style>
</head>
<body>

  <!-- CAPA -->
  <div class="cover">
    <div class="cover-brand">
      <div class="cover-brand-icon">M</div>
      M2K NEXUS CRM
    </div>

    <div class="cover-title-box">
      <span class="cover-tag">Auditoria Técnica de Arquitetura & Engenharia Reversa</span>
      <h1 class="cover-title">DOCUMENTAÇÃO TÉCNICA E ARQUITETURA DO SISTEMA</h1>
      <p class="cover-subtitle">
        Análise forense completa de software, mapeamento de dependências, banco de dados PostgreSQL, topologia Docker, orquestração n8n, WhatsApp Evolution API, segurança, governança e guia operacional.
      </p>
    </div>

    <div class="cover-meta">
      <div class="cover-meta-item">
        <strong>Proprietário do Sistema</strong>
        <span>Maurício / M2K Tecnologia</span>
      </div>
      <div class="cover-meta-item">
        <strong>Desenvolvedor Original Referenciado</strong>
        <span>Alexssander (Alex)</span>
      </div>
      <div class="cover-meta-item">
        <strong>Versão do Sistema Auditada</strong>
        <span>M2K Nexus v2.0 (Release Multi-Tenant)</span>
      </div>
      <div class="cover-meta-item">
        <strong>Data da Auditoria & Status</strong>
        <span>Novembro de 2026 · Ambiente Operacional</span>
      </div>
    </div>
  </div>

  <!-- SUMÁRIO -->
  <div class="toc-page">
    <h1 class="toc-title">Sumário Executivo</h1>
    <ul class="toc-list">
      <li class="toc-item"><strong>1. Localização e Confirmação do Ambiente</strong> <span class="page-num">Cap. 1</span></li>
      <li class="toc-item"><strong>2. Visão Geral do Projeto & Propósito de Negócio</strong> <span class="page-num">Cap. 2</span></li>
      <li class="toc-item"><strong>3. Stack Tecnológica Completa (Frontend & Backend)</strong> <span class="page-num">Cap. 3</span></li>
      <li class="toc-item"><strong>4. Ambiente de Desenvolvimento e Infraestrutura</strong> <span class="page-num">Cap. 4</span></li>
      <li class="toc-item"><strong>5. Arquitetura do Sistema e Fluxo de Requisições</strong> <span class="page-num">Cap. 5</span></li>
      <li class="toc-item"><strong>6. Banco de Dados, Modelagem e Armazenamento</strong> <span class="page-num">Cap. 6</span></li>
      <li class="toc-item"><strong>7. Módulos Funcionais do CRM (14 Módulos + Extensões)</strong> <span class="page-num">Cap. 7</span></li>
      <li class="toc-item"><strong>8. Integrações Externas (WhatsApp, n8n, OpenAI, Câmbio)</strong> <span class="page-num">Cap. 8</span></li>
      <li class="toc-item"><strong>9. Segurança, Autenticação e Controle Multi-Tenant</strong> <span class="page-num">Cap. 9</span></li>
      <li class="toc-item"><strong>10. Procedimentos de Operação, Manutenção e Backup</strong> <span class="page-num">Cap. 10</span></li>
      <li class="toc-item"><strong>11. Análise de Dependências, Licenciamento e Custos</strong> <span class="page-num">Cap. 11</span></li>
      <li class="toc-item"><strong>12. Riscos Técnicos e Pontos de Atenção Crítica</strong> <span class="page-num">Cap. 12</span></li>
      <li class="toc-item"><strong>13. Perguntas Objetivas para o Desenvolvedor Original (Alex)</strong> <span class="page-num">Cap. 13</span></li>
      <li class="toc-item"><strong>14. Glossário Técnico Didático</strong> <span class="page-num">Cap. 14</span></li>
    </ul>

    <div class="alert-box alert-info" style="margin-top: 30px;">
      <div class="alert-title">Nota do Arquiteto Responsável pela Auditoria</div>
      Esta auditoria foi realizada em modo <strong>somente leitura</strong> diretamente no código-fonte, nos arquivos de configuração, nas migrações do banco de dados, nas rotinas Docker e nos serviços em execução local. Nenhuma alteração foi realizada no código do sistema durante a perícia.
    </div>
  </div>

  <!-- CAPÍTULO 1 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 01</div>
    <h1 class="chapter-title">Localização e Confirmação do Ambiente</h1>
    
    <h2>1.1 Confirmação da Pasta do Projeto</h2>
    <p>
      A auditoria técnica confirmou que a pasta principal do projeto está localizada em:
    </p>
    <pre>C:\\Users\\MAURICIO\\Desktop\\M2K-N8N-LOCAL</pre>
    <p>
      Essa é a pasta oficial de trabalho onde reside todo o código-fonte atualizado, a solução .NET, os controladores, a suíte de testes, os arquivos estáticos do frontend e as rotinas de automação.
    </p>

    <h2>1.2 Estrutura de Diretórios Confirmada</h2>
    <p>A raiz do repositório apresenta a seguinte organização estrutural:</p>
    <table>
      <thead>
        <tr>
          <th>Diretório / Arquivo</th>
          <th>Função no Sistema</th>
          <th>Estado Verificado</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td><code>src/</code></td>
          <td>Camadas de arquitetura limpa (Domain, Application, Infrastructure).</td>
          <td><span class="badge badge-green">Íntegro</span></td>
        </tr>
        <tr>
          <td><code>Controllers/</code></td>
          <td>Controladores REST da API ASP.NET Core (Crm, Admin, Tenant, Públicos).</td>
          <td><span class="badge badge-green">Íntegro</span></td>
        </tr>
        <tr>
          <td><code>wwwroot/</code></td>
          <td>Frontend SPA (app.js, index.html, catalog.js, academia.js, CSS).</td>
          <td><span class="badge badge-green">Íntegro</span></td>
        </tr>
        <tr>
          <td><code>scripts/</code></td>
          <td>Scripts PowerShell de inicialização, encerramento, backup e restauração.</td>
          <td><span class="badge badge-green">Íntegro</span></td>
        </tr>
        <tr>
          <td><code>vendor/Foundation/</code></td>
          <td>Módulos compartilhados da suíte Foundation (código-fonte completo).</td>
          <td><span class="badge badge-green">Presente</span></td>
        </tr>
        <tr>
          <td><code>docker-compose.yml</code></td>
          <td>Orquestração dos containers PostgreSQL 17, n8n e Evolution API.</td>
          <td><span class="badge badge-green">Ativo</span></td>
        </tr>
        <tr>
          <td><code>tests/</code></td>
          <td>Testes unitários e de integração (mais de 112 testes automatizados).</td>
          <td><span class="badge badge-green">Presente</span></td>
        </tr>
        <tr>
          <td><code>backups/</code></td>
          <td>Dumps de banco de dados e exportações criptografadas do n8n.</td>
          <td><span class="badge badge-green">Operacional</span></td>
        </tr>
        <tr>
          <td><code>logs/</code></td>
          <td>Registros de inicialização, auditoria de segurança e saída do servidor.</td>
          <td><span class="badge badge-green">Ativo</span></td>
        </tr>
      </tbody>
    </table>

    <h2>1.3 Atalhos e Automação da Área de Trabalho</h2>
    <p>
      Na Área de Trabalho do usuário (<code>C:\\Users\\MAURICIO\\Desktop</code>), foram identificados os atalhos de uso diário criados pelo sistema:
    </p>
    <ul>
      <li><code>M2K NEXUS - MEU CRM.bat</code>: Executa com privilégios adequados o script <code>scripts\\Start-M2KNexus.ps1</code>.</li>
      <li><code>M2K NEXUS - ENCERRAR MEU CRM.bat</code>: Executa o script <code>scripts\\Stop-M2KNexus.ps1</code>, finalizando processos do backend e pausando containers sem perda de dados.</li>
      <li><code>Foundation</code> (Directory Junction): Junção do sistema operacional apontando <code>Desktop\\Foundation</code> para <code>Desktop\\M2K-N8N-LOCAL\\vendor\\Foundation</code>, necessária para satisfazer caminhos relativos de compilação da biblioteca compartilhada.</li>
    </ul>
  </div>

  <!-- CAPÍTULO 2 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 02</div>
    <h1 class="chapter-title">Visão Geral do Projeto & Propósito de Negócio</h1>

    <h2>2.1 O que é o M2K Nexus CRM?</h2>
    <p>
      O <strong>M2K Nexus CRM</strong> é uma plataforma SaaS (Software as a Service) multi-tenant de gestão de relacionamento com clientes e automação de vendas desenvolvida para empresas brasileiras. O produto se diferencia no mercado por unir em um único ecossistema:
    </p>
    <ul>
      <li><strong>CRM Comercial Completo:</strong> Gestão de Leads, Contatos, Organizações, Atividades e Oportunidades com quadro Kanban visual interativo.</li>
      <li><strong>WhatsApp Integrado (Evolution API):</strong> Atendimento centralizado via WhatsApp, permitindo comunicação direta sem necessidade de trocar de janela.</li>
      <li><strong>Automação de Processos (n8n):</strong> Disparo de fluxos automáticos após eventos de funil, mensagens e cadastros.</li>
      <li><strong>Inteligência Artificial Nativa (OpenAI):</strong> Assistente virtual que qualifica leads, responde clientes no WhatsApp com base em regras de horário e catálogo, resume históricos de atendimento e sugere respostas aos atendentes.</li>
      <li><strong>Catálogo e Pedidos Híbridos:</strong> Vitrine pública personalizada da empresa para pedidos de produtos e agendamento de serviços, com cálculo de frete por distância ou taxa fixa e retirada no local.</li>
      <li><strong>Controle Financeiro Operacional:</strong> Módulo de Caixa Diário (inspirado no conceito Zero Paper) para abertura de caixa, sangrias, reforços e fechamento diário.</li>
      <li><strong>Academia M2K:</strong> Ambiente de treinamento audiovisual embutido, com aulas guiadas, roteiros em Markdown e legendas WebVTT para capacitação de usuários.</li>
      <li><strong>White-Label e Customização:</strong> Cada empresa inquilina (tenant) pode configurar seu logotipo, cores da marca e alternar entre tema claro e escuro, respeitando diretrizes de acessibilidade WCAG 2.1.</li>
    </ul>

    <h2>2.2 Histórico do Desenvolvimento com o Alex</h2>
    <p>
      O projeto foi arquitetado e desenvolvido com base na suíte de bibliotecas <strong>Foundation</strong> (criada originalmente por Alex). O desenvolvimento seguiu marcos rigorosos (checkpoints):
    </p>
    <ol>
      <li><strong>Checkpoints 1 a 4:</strong> Fundação do núcleo de arquitetura limpa, modelo de multi-tenancy estrito no PostgreSQL, camada de autenticação JWT com PBKDF2 e os módulos centrais 1 (Leads & Contatos) e 2 (Pipelines & Oportunidades).</li>
      <li><strong>Checkpoint 5 e 6:</strong> Expansão da interface do usuário (SPA em <code>app.js</code>) cobrindo todos os 14 módulos conceituais e criação da suíte com 112 testes automatizados.</li>
      <li><strong>Fase Outubro/Novembro 2026:</strong> Implementação das migrações de backend para módulos avançados: Gateway Evolution API, IA conversacional com proteção contra loops ("fusível"), Catálogo público, Pedidos e Delivery, Atendimento e Caixa Diário.</li>
      <li><strong>Release v2.0 (Commit e635863 / a97eccf):</strong> Consolidação na branch <code>main</code> com o novo menu lateral enxuto em três blocos operacionais, precificação em três planos comerciais (Start, Pro, Enterprise) e rotinas robustas de backup e recuperação de desastres (DRP).</li>
    </ol>
  </div>

  <!-- CAPÍTULO 3 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 03</div>
    <h1 class="chapter-title">Stack Tecnológica Completa</h1>

    <p>
      A análise profunda dos arquivos <code>.csproj</code>, <code>docker-compose.yml</code>, pacotes e código-fonte permitiu catalogar com exatidão matemática cada tecnologia do ecossistema:
    </p>

    <h2>3.1 Backend</h2>
    <table>
      <thead>
        <tr>
          <th>Componente</th>
          <th>Tecnologia / Biblioteca</th>
          <th>Versão</th>
          <th>Finalidade</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>Linguagem</td>
          <td>C# (C Sharp)</td>
          <td>13.0</td>
          <td>Lógica de negócio fortemente tipada e de alto desempenho.</td>
        </tr>
        <tr>
          <td>Framework Principal</td>
          <td>.NET / ASP.NET Core</td>
          <td>net10.0 (SDK 10.0.404)</td>
          <td>Hospedagem Web, Kestrel, pipeline HTTP e injeção de dependências.</td>
        </tr>
        <tr>
          <td>ORM / Banco de Dados</td>
          <td>Entity Framework Core</td>
          <td>10.0.12</td>
          <td>Mapeamento objeto-relacional, rastreamento de entidades e migrações.</td>
        </tr>
        <tr>
          <td>Provedor PostgreSQL</td>
          <td>Npgsql.EntityFrameworkCore.PostgreSQL</td>
          <td>10.0.3</td>
          <td>Driver de alta velocidade para comunicação com PostgreSQL.</td>
        </tr>
        <tr>
          <td>Mensageria CQRS</td>
          <td>MediatR</td>
          <td>14.2.0</td>
          <td>Desacoplamento de Use Cases (Commands e Queries) e Pipeline Behaviors.</td>
        </tr>
        <tr>
          <td>Validação de Dados</td>
          <td>FluentValidation</td>
          <td>12.1.1</td>
          <td>Regras de validação declarativa antes da execução dos comandos.</td>
        </tr>
        <tr>
          <td>Autenticação</td>
          <td>Microsoft.AspNetCore.Authentication.JwtBearer</td>
          <td>10.0.12</td>
          <td>Validação e emissão de tokens JWT HMAC-SHA256.</td>
        </tr>
        <tr>
          <td>Logging Estruturado</td>
          <td>Serilog.AspNetCore</td>
          <td>10.0.0</td>
          <td>Logs estruturados em JSON, enriquecidos com Correlation ID e contexto.</td>
        </tr>
        <tr>
          <td>Documentação de API</td>
          <td>Microsoft.AspNetCore.OpenApi</td>
          <td>10.0.12</td>
          <td>Geração automática de documentação OpenAPI / Swagger.</td>
        </tr>
        <tr>
          <td>Health Checks</td>
          <td>Microsoft.Extensions.Diagnostics.HealthChecks</td>
          <td>10.0.12</td>
          <td>Verificação contínua de integridade do banco e da aplicação (/health).</td>
        </tr>
      </tbody>
    </table>

    <h2>3.2 A Suíte Modular Foundation (vendor/Foundation)</h2>
    <p>
      O sistema reaproveita uma suíte de bibliotecas desenvolvida para produtos SaaS de missão crítica. Os módulos presentes no código são:
    </p>
    <ul>
      <li><code>Foundation.Core</code>: Tipos primitivos, abstração de relógio <code>IClock</code>, geradores de códigos seguros <code>SecureCodeGenerator</code>, guardas de validação.</li>
      <li><code>Foundation.Domain</code>: Objeto de valor <code>Money</code> (moeda e valor imutável), <code>DateRange</code>, <code>VersionToken</code> (concorrência otimista), <code>Result&lt;T&gt;</code>.</li>
      <li><code>Foundation.Access</code>: Serviços de autenticação SaaS, hash criptográfico de senhas (PBKDF2 com Salt), controle de roles e permissões granulares.</li>
      <li><code>Foundation.Auditing</code>: Registro imutável de eventos de auditoria com sanitização automática de chaves e senhas confidenciais.</li>
      <li><code>Foundation.Assistant</code>: Interfaces e contratos de integração para assistentes inteligentes e canais de mensagens.</li>
      <li><code>Foundation.Storage</code>: Abstrações de armazenamento de arquivos (<code>IObjectStorage</code>) e políticas de validação de arquivos.</li>
      <li><code>Foundation.ExternalApis</code>: Execução resiliente de chamadas HTTP externas com tratamento de falhas.</li>
    </ul>

    <h2>3.3 Frontend</h2>
    <table>
      <thead>
        <tr>
          <th>Componente</th>
          <th>Tecnologia / Abordagem</th>
          <th>Finalidade</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>Arquitetura de Interface</td>
          <td>Single Page Application (SPA) Nativa</td>
          <td>Roteamento client-side sem recarregamento de página.</td>
        </tr>
        <tr>
          <td>Linguagem</td>
          <td>JavaScript Moderno (ES6+)</td>
          <td>Zero dependência de Node.js no build em tempo de execução.</td>
        </tr>
        <tr>
          <td>Estilos e Design System</td>
          <td>CSS3 com CSS Custom Properties (Design Tokens)</td>
          <td>Temas dinâmicos, paleta Titanium Emerald e adaptação WCAG.</td>
        </tr>
        <tr>
          <td>Tipografia Web</td>
          <td>Plus Jakarta Sans, Space Grotesk, JetBrains Mono</td>
          <td>Tipografia de nível institucional de alto padrão visual.</td>
        </tr>
        <tr>
          <td>Comunicação com Backend</td>
          <td>Fetch API com cliente <code>Api.request</code></td>
          <td>Injeção automática de Bearer Token e cabeçalho <code>X-Tenant-Id</code>.</td>
        </tr>
        <tr>
          <td>Módulo de Catálogo</td>
          <td><code>catalog.js</code> e <code>catalog.html</code></td>
          <td>Vitrine pública para clientes realizarem pedidos online.</td>
        </tr>
        <tr>
          <td>Módulo de Academia</td>
          <td><code>academia.js</code> e <code>academia.css</code></td>
          <td>Player de vídeo/áudio com legendas WebVTT e textos Markdown.</td>
        </tr>
      </tbody>
    </table>
  </div>

  <!-- CAPÍTULO 4 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 04</div>
    <h1 class="chapter-title">Ambiente de Desenvolvimento e Infraestrutura</h1>

    <h2>4.1 Topologia de Execução Local</h2>
    <p>
      O ambiente de desenvolvimento atual foi projetado para rodar no Windows 11 utilizando uma combinação entre o runtime nativo do .NET 10 e containers Docker orquestrados pelo Docker Compose:
    </p>

    <table>
      <thead>
        <tr>
          <th>Serviço</th>
          <th>Container / Processo</th>
          <th>Porta Externa</th>
          <th>Porta Interna</th>
          <th>Endereço Local</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>Backend API + Frontend SPA</td>
          <td><code>dotnet.exe</code> (Kestrel)</td>
          <td>5298</td>
          <td>5298</td>
          <td><code>http://localhost:5298</code></td>
        </tr>
        <tr>
          <td>Banco de Dados Principal</td>
          <td><code>m2k-postgres</code> (PostgreSQL 17 Alpine)</td>
          <td>5433</td>
          <td>5432</td>
          <td><code>127.0.0.1:5433</code></td>
        </tr>
        <tr>
          <td>Orquestrador de Automação</td>
          <td><code>m2k-n8n</code> (n8nio/n8n:latest)</td>
          <td>5678</td>
          <td>5678</td>
          <td><code>http://127.0.0.1:5678</code></td>
        </tr>
        <tr>
          <td>Gateway de WhatsApp</td>
          <td><code>m2k-evolution</code> (Evolution API v2.3.7)</td>
          <td>8082</td>
          <td>8080</td>
          <td><code>http://127.0.0.1:8082</code></td>
        </tr>
      </tbody>
    </table>

    <div class="alert-box alert-warning">
      <div class="alert-title">Importante: Mapeamento da Porta do Banco (5433)</div>
      O PostgreSQL está mapeado na porta <strong>5433</strong> da máquina hospedeira para evitar conflitos caso já exista outra instalação local do PostgreSQL na porta padrão 5432. Qualquer cliente de banco de dados (DBeaver, pgAdmin, VS Code) deve conectar em <code>localhost:5433</code>.
    </div>

    <h2>4.2 Volumes Persistentes do Docker</h2>
    <p>Todos os dados dos containers são mantidos de forma persistente através de volumes gerenciados pelo Docker:</p>
    <ul>
      <li><code>m2k_postgres_data</code>: Armazena os dados físicos do PostgreSQL (tabelas, índices, usuários e esquemas).</li>
      <li><code>m2k_n8n_data</code>: Armazena as credenciais, nós e configurações do n8n.</li>
      <li><code>m2k_evolution_instances</code>: Armazena as instâncias de WhatsApp ativas e seus tokens de sessão.</li>
      <li><code>m2k_evolution_store</code>: Armazena o cache local de mensagens e contatos da Evolution API.</li>
    </ul>

    <h2>4.3 Portabilidade para VPS ou Servidor em Nuvem</h2>
    <p>
      O sistema possui <strong>altíssima portabilidade</strong>. Embora esteja rodando hoje localmente no Windows 11 com Docker Desktop, ele está 100% pronto para ser publicado em um servidor dedicado ou VPS Linux (Ubuntu Server 22.04 ou 24.04 LTS):
    </p>
    <ul>
      <li>Existe um <code>Dockerfile</code> multi-estágio oficial na raiz do projeto compilando a imagem de produção em Linux.</li>
      <li>O <code>docker-compose.yml</code> pode ser facilmente estendido para incluir o serviço do backend .NET como um container adicional, conectando-se na mesma rede interna dos demais containers.</li>
      <li>Não há dependências de APIs proprietárias da Microsoft ou do Windows que impeçam a execução em Linux.</li>
    </ul>
  </div>

  <!-- CAPÍTULO 5 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 05</div>
    <h1 class="chapter-title">Arquitetura do Sistema e Fluxo de Requisições</h1>

    <h2>5.1 Padrão Arquitetural</h2>
    <p>
      O backend foi construído seguindo os preceitos da <strong>Clean Architecture (Arquitetura Limpa)</strong> combinada com <strong>Vertical Slice Architecture</strong> e <strong>CQRS (Command Query Responsibility Segregation)</strong>:
    </p>

    <div class="diagram-container">
      <svg viewBox="0 0 700 260" xmlns="http://www.w3.org/2000/svg">
        <rect x="10" y="10" width="680" height="240" rx="12" fill="#0f172a" stroke="#1e293b" stroke-width="2"/>
        
        <!-- Frontend -->
        <rect x="30" y="40" width="130" height="180" rx="8" fill="#1e293b" stroke="#334155" stroke-width="1.5"/>
        <text x="95" y="70" fill="#38bdf8" font-family="'Space Grotesk', sans-serif" font-weight="700" font-size="12" text-anchor="middle">FRONTEND SPA</text>
        <text x="95" y="100" fill="#94a3b8" font-size="10" text-anchor="middle">Vanilla JS (app.js)</text>
        <text x="95" y="125" fill="#94a3b8" font-size="10" text-anchor="middle">Catálogo Público</text>
        <text x="95" y="150" fill="#94a3b8" font-size="10" text-anchor="middle">Academia M2K</text>
        <text x="95" y="175" fill="#94a3b8" font-size="10" text-anchor="middle">CSS Tokens</text>

        <!-- Seta 1 -->
        <path d="M 160 130 L 195 130" stroke="#10b981" stroke-width="2" marker-end="url(#arrow)"/>
        
        <!-- API Host -->
        <rect x="200" y="40" width="140" height="180" rx="8" fill="#1e293b" stroke="#334155" stroke-width="1.5"/>
        <text x="270" y="70" fill="#34d399" font-family="'Space Grotesk', sans-serif" font-weight="700" font-size="12" text-anchor="middle">API & MIDDLEWARES</text>
        <text x="270" y="95" fill="#cbd5e1" font-size="9" text-anchor="middle">Security Headers</text>
        <text x="270" y="115" fill="#cbd5e1" font-size="9" text-anchor="middle">Rate Limiter (IP)</text>
        <text x="270" y="135" fill="#cbd5e1" font-size="9" text-anchor="middle">JWT Authentication</text>
        <text x="270" y="155" fill="#cbd5e1" font-size="9" text-anchor="middle">TenantResolution</text>
        <text x="270" y="175" fill="#cbd5e1" font-size="9" text-anchor="middle">ProblemDetails</text>

        <!-- Seta 2 -->
        <path d="M 340 130 L 375 130" stroke="#10b981" stroke-width="2"/>

        <!-- Core Clean Arch -->
        <rect x="380" y="40" width="140" height="180" rx="8" fill="#1e293b" stroke="#334155" stroke-width="1.5"/>
        <text x="450" y="70" fill="#fbbf24" font-family="'Space Grotesk', sans-serif" font-weight="700" font-size="12" text-anchor="middle">APPLICATION / CQRS</text>
        <text x="450" y="95" fill="#cbd5e1" font-size="9" text-anchor="middle">MediatR Pipeline</text>
        <text x="450" y="115" fill="#cbd5e1" font-size="9" text-anchor="middle">FluentValidation</text>
        <text x="450" y="135" fill="#cbd5e1" font-size="9" text-anchor="middle">Commands & Queries</text>
        <text x="450" y="155" fill="#cbd5e1" font-size="9" text-anchor="middle">Domain Entities</text>
        <text x="450" y="175" fill="#cbd5e1" font-size="9" text-anchor="middle">Audit Interceptor</text>

        <!-- Seta 3 -->
        <path d="M 520 130 L 555 130" stroke="#10b981" stroke-width="2"/>

        <!-- Database -->
        <rect x="560" y="40" width="110" height="180" rx="8" fill="#1e293b" stroke="#334155" stroke-width="1.5"/>
        <text x="615" y="70" fill="#a78bfa" font-family="'Space Grotesk', sans-serif" font-weight="700" font-size="12" text-anchor="middle">PERSISTÊNCIA</text>
        <text x="615" y="100" fill="#cbd5e1" font-size="9" text-anchor="middle">EF Core 10</text>
        <text x="615" y="125" fill="#cbd5e1" font-size="9" text-anchor="middle">Global Filters</text>
        <text x="615" y="150" fill="#cbd5e1" font-size="9" text-anchor="middle">PostgreSQL 17</text>
        <text x="615" y="175" fill="#cbd5e1" font-size="9" text-anchor="middle">m2k_saas</text>
      </svg>
      <div class="diagram-caption">Figura 1 — Diagrama de Camadas e Pipeline de Execução do M2K Nexus</div>
    </div>

    <h2>5.2 O Fluxo Completo de uma Requisição</h2>
    <ol>
      <li><strong>Entrada HTTP:</strong> O cliente web envia uma requisição para <code>http://localhost:5298/api/...</code> incluindo o cabeçalho <code>Authorization: Bearer &lt;token&gt;</code> e <code>X-Tenant-Id: &lt;GUID&gt;</code>.</li>
      <li><strong>Tratamento de Exceções & Segurança:</strong> O <code>UseExceptionHandler()</code> encapsula a requisição para garantir que qualquer erro não tratado retorne no formato RFC 7807 (ProblemDetails). O <code>SecurityHeadersMiddleware</code> adiciona cabeçalhos contra ataques de clickjacking e MIME-sniffing.</li>
      <li><strong>Rastreabilidade (Correlation ID):</strong> O <code>CorrelationIdMiddleware</code> injeta ou reutiliza um identificador único para rastrear a requisição em todos os logs gerados pelo Serilog.</li>
      <li><strong>Rate Limiting:</strong> Rotas de autenticação, uploads e formulários públicos passam pelo limitador de taxa por endereço IP do cliente.</li>
      <li><strong>Autenticação JWT:</strong> O ASP.NET Core valida a assinatura criptográfica do token JWT, o prazo de validade (60 min) e o emissor.</li>
      <li><strong>Resolução de Tenant (TenantResolutionMiddleware):</strong>
        <ul>
          <li>Calcula o hash SHA-256 do token e verifica na tabela <code>Sessions</code> se a sessão não foi revogada.</li>
          <li>Identifica o ID da empresa inquilina no cabeçalho <code>X-Tenant-Id</code> ou nas claims do token.</li>
          <li>Se for <code>PlatformAdmin</code>, libera impersonação com role de Dono.</li>
          <li>Se for usuário comum, busca a associação na tabela <code>Memberships</code>. Se o usuário não pertencer à empresa ou a empresa estiver inativa, rejeita imediatamente com <code>403 Forbidden</code>.</li>
          <li>Calcula as permissões efetivas do usuário e popula a interface <code>ITenantContext</code>.</li>
        </ul>
      </li>
      <li><strong>Controlador & MediatR:</strong> O Controller recebe os parâmetros e despacha um Command ou Query para o MediatR.</li>
      <li><strong>Validação com FluentValidation:</strong> O <code>ValidationBehavior</code> intercepta a requisição antes de atingir o Handler de negócio. Se algum campo for inválido, devolve <code>400 Bad Request</code> com a lista de inconsistências.</li>
      <li><strong>Execução de Negócio e EF Core:</strong> O Handler executa a regra de negócio. Ao consultar o banco via <code>ApplicationDbContext</code>, o <strong>Global Query Filter</strong> do EF Core adiciona automaticamente a cláusula <code>WHERE tenant_id = @CurrentTenantId</code> em todas as tabelas.</li>
      <li><strong>Gravação e Auditoria:</strong> Ao persistir alterações (<code>SaveChangesAsync</code>), o método <code>StampTenant()</code> atribui o TenantId corrente a qualquer entidade nova, e o <code>AuditableEntityInterceptor</code> grava data e usuário de modificação.</li>
    </ol>
  </div>

  <!-- CAPÍTULO 6 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 06</div>
    <h1 class="chapter-title">Banco de Dados, Modelagem e Armazenamento</h1>

    <h2>6.1 Especificações do Banco de Dados</h2>
    <ul>
      <li><strong>Engine:</strong> PostgreSQL 17 (versão <code>17-alpine</code> em container Docker).</li>
      <li><strong>Nome do Banco de Dados:</strong> <code>m2k_saas</code>.</li>
      <li><strong>Porta de Acesso Local:</strong> <code>5433</code> (mapeada para a 5432 interna do container).</li>
      <li><strong>Esquemas Existentes:</strong>
        <ul>
          <li><code>public</code>: Esquema principal que abriga todas as tabelas do CRM, contas, empresas e sessões.</li>
          <li><code>evolution</code>: Esquema exclusivo do gateway WhatsApp para gerenciamento de instâncias, contatos e mensagens recebidas.</li>
        </ul>
      </li>
      <li><strong>ORM Utilizado:</strong> Entity Framework Core 10 com driver Npgsql.</li>
    </ul>

    <h2>6.2 Organização das Entidades e Tabelas</h2>
    <p>O sistema conta com mais de 30 tabelas estruturadas e tipadas:</p>
    <table>
      <thead>
        <tr>
          <th>Tabela / Entidade</th>
          <th>Descrição e Propósito</th>
          <th>Escopo Multi-Tenant</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td><code>tenants</code></td>
          <td>Cadastro das empresas contratantes (nome, plano, módulos, branding).</td>
          <td>Global (Platform)</td>
        </tr>
        <tr>
          <td><code>accounts</code></td>
          <td>Contas de acesso dos usuários (e-mail, hash PBKDF2 da senha, nome).</td>
          <td>Global (Platform)</td>
        </tr>
        <tr>
          <td><code>tenant_memberships</code></td>
          <td>Associação entre usuário e empresa (Papel: Owner/Admin/Agent/Viewer).</td>
          <td>Global (Platform)</td>
        </tr>
        <tr>
          <td><code>user_sessions</code></td>
          <td>Sessões ativas com hash SHA-256 do token para revogação em tempo real.</td>
          <td>Global (Platform)</td>
        </tr>
        <tr>
          <td><code>leads</code></td>
          <td>Leads comerciais com estágio, pontuação IA, origem e dados de contato.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>contacts</code></td>
          <td>Pessoas físicas com visão 360° no CRM (telefone, e-mail, cargo).</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>organizations</code></td>
          <td>Empresas clientes B2B (CNPJ brasileiro, setor, endereço).</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>pipelines</code> / <code>stages</code></td>
          <td>Funis de vendas e etapas do Kanban configuráveis.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>opportunities</code></td>
          <td>Negócios em negociação, valor monetário, probabilidade e fechamento.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>activities</code></td>
          <td>Timeline histórica de interações (ligações, mensagens, notas internas).</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>crm_tasks</code> / <code>calendar_events</code></td>
          <td>Tarefas operacionais com data limite e compromissos da agenda.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>products</code> / <code>categories</code></td>
          <td>Catálogo híbrido de itens vendíveis e serviços agendáveis.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>customer_orders</code></td>
          <td>Pedidos de venda recebidos pelo catálogo público ou WhatsApp.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>attendance_sessions</code></td>
          <td>Sessões ativas de atendimento e triagem de clientes no balcão/chat.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>crm_forms</code> / <code>submissions</code></td>
          <td>Formulários públicos de captura de leads com token único de acesso.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>tenant_message_usage</code></td>
          <td>Controle e tarifação de volume de mensagens de WhatsApp por plano.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
        <tr>
          <td><code>audit_events</code></td>
          <td>Trilha imutável de auditoria com IP, usuário, ação e dados sanitizados.</td>
          <td><span class="badge badge-green">Tenant Scoped</span></td>
        </tr>
      </tbody>
    </table>

    <h2>6.3 Ciclo de Migrações Automáticas</h2>
    <p>
      O sistema utiliza o mecanismo de migrações gerenciadas do EF Core. Toda vez que o backend é iniciado (a menos que esteja no ambiente de testes automatizados), o <code>Program.cs</code> executa:
    </p>
    <pre>await RelationalDatabaseFacadeExtensions.MigrateAsync(dbContext.Database);</pre>
    <p>
      Isso garante que qualquer alteração de esquema estrutural é aplicada automaticamente no banco de dados na inicialização, eliminando a necessidade de intervenção manual via scripts SQL soltos.
    </p>
  </div>

  <!-- CAPÍTULO 7 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 07</div>
    <h1 class="chapter-title">Módulos Funcionais do CRM (14 Módulos + Extensões)</h1>

    <p>
      O M2K Nexus foi projetado em torno de 14 módulos de negócio integrados, além de recursos adicionais que foram adicionados nas versões recentes:
    </p>

    <table>
      <thead>
        <tr>
          <th>Módulo</th>
          <th>Funcionalidade Principal</th>
          <th>Estado no Backend</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>1. Leads & Contatos</td>
          <td>Captura, qualificação, conversão de lead em oportunidade/contato.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>2. Pipelines & Oportunidades</td>
          <td>Quadro Kanban visual, arraste de cards, valor monetário e motivos de perda.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>3. Agenda & Tarefas</td>
          <td>Controle de atividades operacionais, pendências e eventos com data/hora.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>4. Comunicação Multicanal</td>
          <td>Caixa de entrada unificada de mensagens e biblioteca de templates.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>5. Formulários & Captura</td>
          <td>Geração de formulários públicos com token para landing pages e QR Codes.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>6. Automação de Processos</td>
          <td>Regras de gatilho e padrão Outbox para disparo assíncrono para o n8n.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>7. Inteligência Artificial</td>
          <td>Qualificação de leads, sugestão de respostas e atendimento inteligente.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>8. Produtos & Serviços</td>
          <td>Catálogo híbrido de produtos físicos e serviços com precificação.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>9. Arquivos & Documentos</td>
          <td>Upload de anexos associados a leads, negócios e clientes.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>10. Dashboards & Relatórios</td>
          <td>Métricas de conversão, faturamento e relatórios diários de vendas.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>11. Customização do CRM</td>
          <td>Criação de campos personalizados dinâmicos (Custom Fields) por empresa.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>12. Equipe & Permissões</td>
          <td>Gestão de colaboradores, papéis de acesso e matriz de autorização.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>13. Integrações & Webhooks</td>
          <td>Conectores externos e recepção de webhooks com chaves de validação.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>14. Administração & Auditoria</td>
          <td>Painel do SuperAdmin da plataforma, trilha imutável de logs e planos.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>Extensão: Caixa Diário</td>
          <td>Fluxo de caixa operacional (Zero Paper): abertura, sangria e fechamento.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
        <tr>
          <td>Extensão: Academia M2K</td>
          <td>Ambiente de capacitação com aulas em vídeo/áudio e progresso do aluno.</td>
          <td><span class="badge badge-green">100% Operacional</span></td>
        </tr>
      </tbody>
    </table>
  </div>

  <!-- CAPÍTULO 8 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 08</div>
    <h1 class="chapter-title">Integrações Externas (WhatsApp, n8n, OpenAI, Câmbio)</h1>

    <h2>8.1 Gateway WhatsApp (Evolution API)</h2>
    <p>
      O sistema integra o <strong>Evolution API v2.3.7</strong>, uma solução de ponta para automação do WhatsApp baseada na biblioteca Baileys. A Evolution API gerencia as sessões de WhatsApp em background, gerando QR Codes para pareamento direto pelo smartphone.
    </p>

    <h2>8.2 Orquestrador de Automação n8n</h2>
    <p>
      O <strong>n8n</strong> é o cérebro das automações. O M2K Nexus se comunica com o n8n de forma bidirecional:
    </p>
    <ul>
      <li><strong>Saída (M2K → n8n):</strong> Quando um evento importante ocorre no CRM (ex.: lead qualificado, negócio ganho), o cliente <code>N8nAutomationClient</code> dispara um POST HTTP para <code>http://localhost:5678/webhook/{eventName}</code>. Esse disparo é não-bloqueante: caso o n8n esteja indisponível, o CRM apenas registra o alerta em log e a requisição do usuário não falha.</li>
      <li><strong>Entrada (n8n → M2K):</strong> O n8n recebe webhooks da Evolution API quando chegam mensagens de WhatsApp. Em vez de tomar decisões por conta própria, o n8n consulta o M2K em <code>POST /api/public/webhooks/whatsapp/assistant-context</code>.</li>
    </ul>

    <h2>8.3 Atendimento Automatizado com OpenAI</h2>
    <p>
      O M2K Nexus possui uma lógica sofisticada de governança para o uso de Inteligência Artificial nas conversas de WhatsApp:
    </p>
    <ul>
      <li><strong>Horário de Atendimento:</strong> O backend valida se a empresa está no horário comercial. Fora do horário, gera automaticamente uma mensagem pré-configurada (<code>cannedReply</code>) e dispensa a chamada à OpenAI, economizando custos de tokens.</li>
      <li><strong>Lista de Silêncio (Silenced Numbers):</strong> Telefones marcados como silenciados são gravados na timeline, mas a IA não responde automaticamente.</li>
      <li><strong>Fusível de Repetição (Safety Circuit Breaker):</strong> Se a IA enviar 3 mensagens seguidas sem resposta do cliente, o sistema desativa temporariamente a IA para aquela conversa, evitando loops infinitos e desperdício financeiro.</li>
    </ul>

    <h2>8.4 Cotações de Câmbio (AwesomeAPI)</h2>
    <p>
      Para suportar o manuseio de moedas internacionais pelo objeto de valor <code>Money</code>, o backend consulta a API pública <code>https://economia.awesomeapi.com.br/json/last/USD-BRL</code> para obter taxas de conversão atualizadas de dólar para real.
    </p>
  </div>

  <!-- CAPÍTULO 9 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 09</div>
    <h1 class="chapter-title">Segurança, Autenticação e Controle Multi-Tenant</h1>

    <h2>9.1 Autenticação e Criptografia de Senhas</h2>
    <ul>
      <li><strong>Hash Criptográfico de Senhas:</strong> O M2K Nexus não armazena senhas em texto puro. Utiliza o algoritmo <strong>PBKDF2</strong> com derivação de chave e Salt criptográfico de alta entropia através da interface <code>IPasswordHasher</code> do Foundation.</li>
      <li><strong>Tokens de Acesso JWT:</strong> Emissão de tokens com algoritmo HMAC-SHA256, prazo de expiração de 60 minutos, vinculados ao ID do usuário e do inquilino.</li>
    </ul>

    <h2>9.2 Revogação de Sessão em Tempo Real</h2>
    <p>
      Uma falha comum em sistemas JWT convencionais é a incapacidade de revogar um token antes do seu prazo de expiração. O M2K Nexus resolve isso com maestria:
    </p>
    <p>
      Toda vez que um token é emitido, seu hash criptográfico SHA-256 é registrado na tabela <code>user_sessions</code>. Em cada requisição HTTP, o <code>TenantResolutionMiddleware</code> valida se aquele hash possui o campo <code>RevokedAtUtc</code> preenchido. Caso o usuário clique em "Sair" ou o administrador invalide a sessão, a requisição é rejeitada instantaneamente com <code>401 Unauthorized</code> (SESSION_REVOKED).
    </p>

    <h2>9.3 Isolamento Multi-Tenant Estrito</h2>
    <p>
      O modelo de multi-tenancy adotado garante <strong>impossibilidade de vazamento de dados entre empresas</strong> através de três barreiras técnicas independentes:
    </p>
    <ol>
      <li><strong>Barreira de Roteamento:</strong> O middleware verifica na tabela de associação se o usuário autenticado realmente possui permissão para acessar o Tenant informado no cabeçalho <code>X-Tenant-Id</code>.</li>
      <li><strong>Barreira de Consulta (Global Query Filter):</strong> O Entity Framework Core injeta dinamicamente <code>WHERE tenant_id = @CurrentTenantId</code> em todas as consultas SQL geradas para qualquer tabela que implemente <code>ITenantEntity</code>.</li>
      <li><strong>Barreira de Gravação (Automatic Stamping):</strong> O método <code>StampTenant()</code> do <code>ApplicationDbContext</code> força a atribuição do <code>TenantId</code> correto em qualquer entidade nova antes de persistir no banco.</li>
    </ol>

    <h2>9.4 Proteção contra Ataques de Força Bruta (Rate Limiting)</h2>
    <p>Políticas de contenção ativas no <code>Program.cs</code> por endereço IP:</p>
    <ul>
      <li><code>login</code>: Máximo de 10 tentativas por minuto por IP (bloqueio <code>429 Too Many Requests</code>).</li>
      <li><code>public-forms</code>: Máximo de 30 envios por minuto por IP para formulários de captura de leads.</li>
      <li><code>product-image-upload</code>: Máximo de 20 uploads de imagens por minuto por cliente autenticado.</li>
    </ul>
  </div>

  <!-- CAPÍTULO 10 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 10</div>
    <h1 class="chapter-title">Procedimentos de Operação, Manutenção e Backup</h1>

    <h2>10.1 Como Iniciar o Sistema</h2>
    <p>
      Para o usuário final ou operador, o início é 100% automatizado por meio do atalho na Área de Trabalho:
    </p>
    <pre>Clique duas vezes em: "M2K NEXUS - MEU CRM.bat"</pre>
    <p><strong>O que o script executa nos bastidores:</strong></p>
    <ol>
      <li>Verifica se o .NET 10 SDK e o Docker estão presentes na máquina.</li>
      <li>Inicia o motor do Docker Desktop silenciosamente caso esteja parado.</li>
      <li>Executa <code>docker compose up -d</code> e aguarda a saúde do PostgreSQL na porta 5433.</li>
      <li>Verifica e compila os binários em <code>bin\\Debug\\net10.0\\</code> se necessário.</li>
      <li>Inicia o servidor ASP.NET Core em background na porta 5298 e grava o número do processo em <code>.m2k-runtime.pid</code>.</li>
      <li>Valida as rotas <code>/health</code> e <code>/api/ping</code> até obter resposta positiva.</li>
      <li>Abre automaticamente o navegador padrão na tela de login: <code>http://localhost:5298/login</code>.</li>
    </ol>

    <h2>10.2 Como Encerrar o Sistema Corretamente</h2>
    <pre>Clique duas vezes em: "M2K NEXUS - ENCERRAR MEU CRM.bat"</pre>
    <p>
      O script lê o arquivo <code>.m2k-runtime.pid</code>, encerra com segurança o processo do backend na porta 5298 e executa <code>docker compose stop</code> para pausar os containers sem causar corrupção de dados nos volumes.
    </p>

    <h2>10.3 Como Verificar a Saúde do Sistema</h2>
    <p>Execute no PowerShell para um diagnóstico rápido em tempo real:</p>
    <pre># 1. Testar se a API e o banco estão respondendo
Invoke-RestMethod -Uri "http://localhost:5298/health"

# 2. Testar o ping da API
Invoke-RestMethod -Uri "http://localhost:5298/api/ping"

# 3. Verificar o status dos containers Docker
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"</pre>

    <h2>10.4 Como Consultar Logs e Tratar Erros Comuns</h2>
    <ul>
      <li>Logs do servidor backend: <code>logs\\m2k-server.out.log</code></li>
      <li>Logs de erros do backend: <code>logs\\m2k-server.err.log</code></li>
      <li>Histórico de inicialização: <code>logs\\m2k-startup-YYYY-MM-DD.log</code></li>
      <li>Logs de auditoria e segurança: <code>logs\\m2k-security-YYYY-MM-DD.log</code></li>
    </ul>

    <div class="alert-box alert-info">
      <div class="alert-title">Problema Comum: Porta 5298 Travada por Processo Residual</div>
      Se o sistema não subir indicando que a porta 5298 está ocupada, o próprio script <code>Start-M2KNexus.ps1</code> detecta e elimina automaticamente o processo travado. Manualmente, execute no PowerShell:
      <br><code>Stop-Process -Id (Get-NetTCPConnection -LocalPort 5298).OwningProcess -Force</code>
    </div>

    <h2>10.5 Procedimento de Backup e Restauração</h2>
    <p>Para gerar um backup completo a quente (sem parar containers):</p>
    <pre>powershell.exe -ExecutionPolicy Bypass -File "scripts\\Export-M2KDataBackup.ps1"</pre>
    <p>O script exporta:</p>
    <ul>
      <li>Dump SQL consistente do PostgreSQL (<code>m2k_saas_full.sql</code>).</li>
      <li>Exportação completa de todos os workflows do n8n em formato JSON.</li>
      <li>Exportação das credenciais do n8n em formato <strong>criptografado</strong> (preservando total segurança).</li>
      <li>Cópia de integridade para a pasta <code>backups/YYYY-MM-DD_HHmmss/</code>.</li>
    </ul>
  </div>

  <!-- CAPÍTULO 11 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 11</div>
    <h1 class="chapter-title">Análise de Dependências, Licenciamento e Custos</h1>

    <p>
      Para permitir o planejamento financeiro e a gestão sustentável do projeto, todas as ferramentas e componentes foram classificados quanto ao seu modelo de custo e licenciamento:
    </p>

    <table>
      <thead>
        <tr>
          <th>Componente / Serviço</th>
          <th>Classificação de Custo</th>
          <th>Tipo de Licença</th>
          <th>Observação Financeira</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>.NET 10 / ASP.NET Core</td>
          <td><span class="badge badge-green">100% Gratuito</span></td>
          <td>MIT / Open Source</td>
          <td>Mantido pela Microsoft e comunidade. Sem custos de licença.</td>
        </tr>
        <tr>
          <td>PostgreSQL 17</td>
          <td><span class="badge badge-green">100% Gratuito</span></td>
          <td>PostgreSQL License</td>
          <td>Banco de dados relacional aberto de classe empresarial.</td>
        </tr>
        <tr>
          <td>Evolution API v2.3.7</td>
          <td><span class="badge badge-green">100% Gratuito</span></td>
          <td>GPL-3.0 / Open Source</td>
          <td>Gateway de WhatsApp auto-hospedado sem mensalidades.</td>
        </tr>
        <tr>
          <td>Frontend Vanilla JS & CSS</td>
          <td><span class="badge badge-green">100% Gratuito</span></td>
          <td>Proprietário M2K</td>
          <td>Sem custos ou royalties de bibliotecas de terceiros.</td>
        </tr>
        <tr>
          <td>AwesomeAPI (Câmbio)</td>
          <td><span class="badge badge-green">100% Gratuito</span></td>
          <td>Pública / Aberta</td>
          <td>Endpoint público de cotações de moedas sem necessidade de chave.</td>
        </tr>
        <tr>
          <td>n8n (Community Edition)</td>
          <td><span class="badge badge-amber">Gratuito com Limitações</span></td>
          <td>Fair-code (Sustainable Use)</td>
          <td>Gratuito para uso interno na empresa. Se for revender automações como serviço incorporado (embedded), requer checagem de termos.</td>
        </tr>
        <tr>
          <td>OpenAI API (ChatGPT)</td>
          <td><span class="badge badge-blue">Pago por Consumo</span></td>
          <td>Comercial (Pay-as-you-go)</td>
          <td>Custo por milhão de tokens utilizados nas respostas dos leads. Controlado pelo "fusível de repetição" e horário de atendimento.</td>
        </tr>
        <tr>
          <td>Meta WhatsApp Cloud API</td>
          <td><span class="badge badge-blue">Opcional / Por Conversa</span></td>
          <td>Comercial Meta</td>
          <td>O sistema possui suporte no código. Caso queira usar a API oficial em vez da Evolution API, há custo por conversa comercial da Meta.</td>
        </tr>
        <tr>
          <td>Servidor VPS (Nuvem Futura)</td>
          <td><span class="badge badge-blue">Infraestrutura</span></td>
          <td>Mensalidade de Nuvem</td>
          <td>Estimativa de VPS recomendada (4 vCPUs, 8 GB RAM, 80 GB NVMe): em torno de R$ 80 a R$ 250/mês (Hetzner, Contabo, DigitalOcean).</td>
        </tr>
      </tbody>
    </table>
  </div>

  <!-- CAPÍTULO 12 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 12</div>
    <h1 class="chapter-title">Riscos Técnicos e Pontos de Atenção Crítica</h1>

    <h2>12.1 A Dependência da Junção de Diretório da Biblioteca Foundation</h2>
    <div class="alert-box alert-danger">
      <div class="alert-title">Ponto Crítico para Novos Desenvolvedores</div>
      Os projetos <code>M2K.Domain.csproj</code>, <code>M2K.Application.csproj</code> e <code>M2K.Infrastructure.csproj</code> referenciam a biblioteca compartilhada através do caminho relativo:
      <br><code>&lt;ProjectReference Include="..\\..\\..\\Foundation\\src\\...\\*.csproj" /&gt;</code>
      <br><br>
      Isso significa que o compilador espera encontrar a pasta <code>Foundation</code> no diretório pai do projeto (na Área de Trabalho). Para resolver isso, foi criada uma <strong>Directory Junction</strong> (junção de pasta do Windows) apontando <code>Desktop\\Foundation</code> para a pasta interna <code>vendor\\Foundation</code>.
      <br><br>
      <strong>Ação Recomendada:</strong> Ao clonar o projeto em um novo computador, deve-se sempre executar previamente o script <code>scripts\\Restore-M2KEnvironment.ps1</code> para restabelecer essa estrutura automaticamente, ou atualizar os caminhos de <code>ProjectReference</code> nos arquivos <code>.csproj</code> para apontarem diretamente para <code>vendor\\Foundation\\src\\...</code>.
    </div>

    <h2>12.2 Versão do .NET 10</h2>
    <p>
      O projeto foi configurado no <code>TargetFramework</code> <code>net10.0</code> (versão de vanguarda da Microsoft). Qualquer desenvolvedor que for trabalhar no projeto precisa obrigatoriamente ter o <strong>.NET 10 SDK (versão 10.0.400+)</strong> instalado na máquina. Se tentar compilar em uma máquina que possui apenas o .NET 8 ou 9, ocorrerá erro de SDK incompatível.
    </p>

    <h2>12.3 Chave de Criptografia do n8n</h2>
    <p>
      O arquivo <code>.env</code> possui a variável <code>N8N_ENCRYPTION_KEY</code>. Se essa chave for perdida ao migrar de servidor, as credenciais salvas dentro do n8n ficarão ilegíveis e precisarão ser recriadas manualmente. É indispensável armazenar essa chave em um gerenciador seguro de senhas (ex.: Bitwarden ou 1Password).
    </p>

    <h2>12.4 Conexão de WhatsApp não-oficial (Evolution API)</h2>
    <p>
      A Evolution API utiliza conexão baseada em protocolo Web (Baileys). Esse modelo é extremamente econômico por não pagar taxas por mensagem para a Meta, mas exige boas práticas:
    </p>
    <ul>
      <li>Manter o smartphone conectado à internet.</li>
      <li>Evitar disparos em massa indiscriminados para números que não solicitaram contato, o que pode acarretar banimento do chip pelo WhatsApp.</li>
    </ul>
  </div>

  <!-- CAPÍTULO 13 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 13</div>
    <h1 class="chapter-title">Perguntas Objetivas para o Desenvolvedor Original (Alex)</h1>

    <p>
      Para garantir que você, Maurício, tenha 100% de clareza e autonomia sobre qualquer detalhe que não esteja explícito no código-fonte, encaminhe esta lista de perguntas objetivas ao Alex:
    </p>

    <table>
      <thead>
        <tr>
          <th>#</th>
          <th>Pergunta para o Alex</th>
          <th>Objetivo Técnico da Pergunta</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td><strong>01</strong></td>
          <td>O repositório da biblioteca <code>Foundation</code> possui um controle de versão Git separado (remoto no GitHub/GitLab), ou as atualizações devem ser feitas diretamente na pasta <code>vendor/Foundation</code> deste projeto?</td>
          <td>Saber se existe um repositório mestre da Foundation que precisa ser acompanhado ou se ela já foi congelada como parte exclusiva do M2K.</td>
        </tr>
        <tr>
          <td><strong>02</strong></td>
          <td>Qual era o seu plano de arquitetura para a publicação do M2K Nexus em um servidor de produção na nuvem (VPS Linux / Docker Swarm / Kubernetes)? Havia algum script de CI/CD planejado?</td>
          <td>Aproveitar ideias de implantação em nuvem que o Alex possa ter planejado mentalmente.</td>
        </tr>
        <tr>
          <td><strong>03</strong></td>
          <td>Para o gateway de WhatsApp Evolution API em ambiente multi-inquilino com dezenas de clientes simultâneos, você pretendia criar uma instância por tenant dentro do mesmo container ou subir containers isolados?</td>
          <td>Dimensionar a capacidade do servidor quando novas empresas forem cadastradas na plataforma.</td>
        </tr>
        <tr>
          <td><strong>04</strong></td>
          <td>Há alguma chave de API de terceiros ou conta de homologação (OpenAI, Meta, provedor de e-mail SMTP) que você utilizava nos testes e que precisa ser repassada ou substituída?</td>
          <td>Garantir que Maurício cadastre seus próprios cartões e contas nos provedores externos.</td>
        </tr>
        <tr>
          <td><strong>05</strong></td>
          <td>Existe algum fluxo específico do n8n que ainda estava em fase de desenho ou pendente de homologação além dos que já estão salvos na pasta <code>docs/n8n/</code>?</td>
          <td>Mapear possíveis automações adicionais que estavam no radar do desenvolvedor.</td>
        </tr>
        <tr>
          <td><strong>06</strong></td>
          <td>Qual o motivo da escolha do .NET 10 em vez de uma versão LTS como o .NET 8? Há algum recurso exclusivo do .NET 10 do qual o projeto dependa criticamente?</td>
          <td>Avaliar estabilidade e compatibilidade de pacotes a longo prazo.</td>
        </tr>
        <tr>
          <td><strong>07</strong></td>
          <td>O módulo de envio de e-mails transacionais (convites de equipe, redefinição de senha) já possui um provedor SMTP padrão homologado (ex.: SendGrid, Resend, Amazon SES)?</td>
          <td>Configurar o serviço de e-mail adequado para o SaaS em produção.</td>
        </tr>
        <tr>
          <td><strong>08</strong></td>
          <td>No módulo de Catálogo e Pedidos, como estava planejada a liquidação financeira de pagamentos online (PIX automático via Mercado Pago, Asaas, Efí ou Stripe)?</td>
          <td>Saber se havia uma integração de checkout em andamento para o catálogo.</td>
        </tr>
      </tbody>
    </table>
  </div>

  <!-- CAPÍTULO 14 -->
  <div class="chapter">
    <div class="chapter-number">Capítulo 14</div>
    <h1 class="chapter-title">Glossário dos Principais Termos Técnicos</h1>

    <p>
      Este glossário foi elaborado com explicações didáticas para que o proprietário do sistema e gestores possam compreender os termos técnicos com clareza:
    </p>

    <ul>
      <li><strong>Clean Architecture (Arquitetura Limpa):</strong> Metodologia de design de software em camadas concêntricas onde a regra de negócio central não depende de ferramentas externas, facilitando testes, manutenção e trocas de banco de dados.</li>
      <li><strong>CQRS (Command Query Responsibility Segregation):</strong> Padrão que separa as operações do sistema em duas vias distintas: operações que alteram dados (Commands - ex.: Criar Lead) e operações que apenas leem dados (Queries - ex.: Listar Clientes), garantindo velocidade e organização.</li>
      <li><strong>MediatR:</strong> Biblioteca que funciona como uma central de despachos dentro do sistema. Em vez de uma parte do sistema conversar diretamente com outra, ela envia uma mensagem para o MediatR, que encontra quem deve resolvê-la.</li>
      <li><strong>Multi-Tenant (Multilocatário):</strong> Capacidade do sistema de atender centenas de empresas diferentes no mesmo servidor e banco de dados, com a garantia absoluta de que os dados de uma empresa nunca serão visíveis para as outras.</li>
      <li><strong>Entity Framework Core (EF Core):</strong> Ferramenta que traduz as classes em C# para tabelas e comandos SQL no PostgreSQL automaticamente.</li>
      <li><strong>Migration (Migração):</strong> Histórico versionado de alterações na estrutura do banco de dados (criação de colunas, tabelas e chaves) aplicado de forma segura sem perda de dados.</li>
      <li><strong>JWT (JSON Web Token):</strong> Cartão de identidade digital seguro emitido no login. O navegador envia esse token em todas as requisições para provar que o usuário está autenticado.</li>
      <li><strong>PBKDF2:</strong> Função matemática de criptografia usada para transformar a senha do usuário em um hash indecifrável antes de salvar no banco, garantindo que ninguém consiga ler a senha real.</li>
      <li><strong>Evolution API:</strong> Software que conecta o sistema diretamente ao WhatsApp, permitindo enviar e receber mensagens como se fosse um aplicativo de celular.</li>
      <li><strong>n8n:</strong> Ferramenta visual de automação de processos sem código (low-code), onde blocos de tarefas são interligados para executar ações automatizadas.</li>
      <li><strong>Webhook:</strong> Notificação automática enviada de um sistema para outro via internet quando um evento acontece (ex.: o WhatsApp avisa o M2K quando uma mensagem nova chega).</li>
      <li><strong>Rate Limiting (Limitador de Taxa):</strong> Trava de segurança que impede que um robô mal-intencionado faça milhares de tentativas de login ou envie formulários sem parar, bloqueando acessos abusivos.</li>
      <li><strong>Correlation ID:</strong> Código de rastreio único gerado a cada clique do usuário, permitindo aos desenvolvedores rastrear todo o caminho de um erro nos arquivos de log.</li>
      <li><strong>Single Page Application (SPA):</strong> Tipo de aplicativo web onde a página nunca recarrega por completo na tela; as telas mudam de forma instantânea, proporcionando a mesma sensação de um aplicativo de smartphone ou desktop.</li>
    </ul>

    <div style="margin-top: 40px; border-top: 2px solid #e2e8f0; padding-top: 20px; text-align: center; color: #64748b; font-size: 8.5pt;">
      Documento gerado como resultado oficial da Auditoria Técnica de Arquitetura do M2K Nexus CRM.<br>
      © 2026 M2K Tecnologia. Todos os direitos reservados.
    </div>
  </div>

</body>
</html>
`;

// Gravar arquivo HTML
const htmlPath = path.join(__dirname, 'report.html');
fs.writeFileSync(htmlPath, htmlContent, 'utf8');
console.log('Arquivo HTML compilado com sucesso em: ' + htmlPath);

// Destinos do PDF
const desktopPdfPath = 'C:\\Users\\MAURICIO\\Desktop\\M2K_Nexus_CRM_Documentacao_Tecnica.pdf';
const docsPdfPath = 'C:\\Users\\MAURICIO\\Desktop\\M2K-N8N-LOCAL\\docs\\M2K_Nexus_CRM_Documentacao_Tecnica.pdf';

const chromePath = 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';

console.log('Iniciando geração do PDF via Chrome Headless...');
const chromeCmd = `"${chromePath}" --headless=new --disable-gpu --run-all-compositor-stages-before-draw --print-to-pdf="${desktopPdfPath}" "${htmlPath}"`;

try {
  execSync(chromeCmd, { stdio: 'inherit' });
  console.log('PDF gerado com sucesso na Área de Trabalho: ' + desktopPdfPath);
  
  // Copiar também para a pasta docs/
  fs.copyFileSync(desktopPdfPath, docsPdfPath);
  console.log('PDF copiado com sucesso para a pasta docs: ' + docsPdfPath);
} catch (err) {
  console.error('Erro ao gerar o PDF via Chrome:', err);
}
