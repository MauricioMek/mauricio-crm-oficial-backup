# GUIA OFICIAL DE PRODUÇÃO AUDIOVISUAL — ACADEMIA M2K NEXUS

Este documento estabelece as diretrizes e padrões oficiais para a produção, gravação, narração e publicação de conteúdos audiovisuais da **Academia M2K Nexus**.

---

## 1. IDENTIDADE VISUAL E DIRETRIZES DE MARCA

- **Nome Oficial da Plataforma**: M2K Nexus
- **Nome da Área de Treinamento**: Academia M2K Nexus
- **Paleta de Cores e Estética**:
  - Tema escuro institucional (Dark Titanium): `#0B0E14` (Base), `#121721` (Superfície), `#1E293B` (Bordas e divisores).
  - Acentos e Destaques: Verde Esmeralda Neon (`#10B981` / `#34D399`) com gradientes titanium.
  - Tipografia: *Plus Jakarta Sans* para textos e botões, *Space Grotesk* para títulos principais e números de destaque, e *JetBrains Mono* para códigos ou atalhos de teclado.
- **Resolução e Aspect Ratio**:
  - Resolução nativa de gravação: **Full HD (1920x1080)** ou **4K (3840x2160)**.
  - Formato de tela: **16:9 Widescreen**.
  - Taxa de quadros: **60 fps** (mínimo de 30 fps) para capturas de tela com animações fluidas.

---

## 2. DIRETRIZES DE GRAVAÇÃO DE TELA (SCREENCAST)

1. **Ambiente Limpo e Profissional**:
   - Abrir o M2K Nexus em tela cheia (F11 no navegador).
   - Ocultar a barra de favoritos, extensões desnecessárias e notificações do Windows.
   - Utilizar dados de demonstração realistas (ex.: nomes de clientes reais no Brasil, telefones com DDD brasileiro válido, produtos do catálogo com fotos nítidas e preços reais).
2. **Movimentos do Mouse**:
   - Movimentar o ponteiro com suavidade e velocidade constante (sem movimentos bruscos ou circulares repetitivos).
   - Pausar o mouse sobre o botão ou menu por 0,5 a 1 segundo antes de clicar.
   - Utilizar efeito visual sutil de destaque no clique (ripple/círculo translúcido esmeralda).
3. **Formulários e Digitação**:
   - Digitar campos com ritmo natural (evitar colar blocos inteiros instantaneamente, simulando a digitação humana real para o aluno acompanhar).
   - Destacar com zoom de tela (110% a 125%) campos críticos como telefone de WhatsApp e valor de vendas.

---

## 3. PADRÃO DE LOCUÇÃO E ÁUDIO

- **Idioma**: Português do Brasil (PT-BR).
- **Tom de Voz**: Profissional, acolhedor, objetivo, seguro e didático (estilo consultoria premium de SaaS).
- **Ritmo de Fala**: Médio (aprox. 130 a 145 palavras por minuto), com pausas claras entre as instruções de clique.
- **Sincronia Áudio-Vídeo**: O locutor deve enunciar o comando exatamente quando a tela estiver destacando a ação (ex: "Clique no botão Novo Cliente no canto superior direito...").
- **Áudio de Alta Qualidade**: Captação sem eco, ruído de fundo ou distorções, com normalização em -14 LUFS para padrões web/LMS.

---

## 4. ESTRUTURA PADRÃO DE CADA AULA

Cada aula curta (2 a 4 minutos) segue rigorosamente a estrutura didática de 4 atos:
1. **Abertura (15s)**: Apresentação da aula, objetivo prático e benefício direto para o negócio.
2. **Contextualização e Onde Acessar (30s)**: Mostra no menu lateral ou atalho (`Ctrl+K`) onde a funcionalidade se localiza.
3. **Demonstração Prática Passo a Passo (1m30s - 2m30s)**: Execução real na tela, com preenchimento, cliques, salvamento e validação.
4. **Fechamento e Dica de Ouro (20s)**: Resumo da aula, boa prática recomendada e convite para a próxima aula.

---

## 5. REPRODUÇÃO NO AMBIENTE M2K NEXUS

A Academia M2K Nexus possui uma arquitetura híbrida de reprodução:
- **Modo 1 (Simulador Audiovisual Interativo em Tela Real)**: Funciona diretamente no navegador, animando a interface real do M2K Nexus, movimentando o cursor virtual, clicando nos botões, preenchendo os formulários, sintetizando a voz em PT-BR e exibindo legendas sincronizadas.
- **Modo 2 (Vídeo Pré-Gravado MP4/WebM)**: Sempre que um arquivo `.mp4` correspondente for colocado na pasta `wwwroot/academia/videos/{lessonId}.mp4`, o player detecta e reproduz o arquivo de vídeo com as legendas WebVTT correspondentes em `wwwroot/academia/subtitles/{lessonId}.vtt`.

---
*M2K Nexus — Todos os direitos reservados.*
