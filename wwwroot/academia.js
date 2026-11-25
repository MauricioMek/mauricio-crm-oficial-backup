/**
 * ============================================================================
 * ACADEMIA M2K NEXUS — MÓDULO OFICIAL DE EDUCAÇÃO & PLAYER AUDIOVISUAL
 * Plataforma: M2K Nexus
 * Responsabilidade: Escola virtual integrada, catálogo de aulas dos 6 módulos,
 * player audiovisual interativo com simulação de tela real, narração em PT-BR,
 * legendas sincronizadas (CC), controle de progresso multi-tenant e multi-usuário.
 * ============================================================================
 */

(function (window) {
  'use strict';

  // --------------------------------------------------------------------------
  // 1. CATÁLOGO COMPLETO DE CONTEÚDO DOS 6 MÓDULOS REAIS DO M2K NEXUS
  // --------------------------------------------------------------------------
  const MODULES_DATA = [
    {
      id: 'mod1',
      num: 1,
      title: 'Módulo 1 — Primeiros passos',
      desc: 'Domine a navegação, conheça a proposta do M2K Nexus e realize as configurações essenciais do seu negócio.',
      icon: '<path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"/>',
      lessons: [
        {
          id: 'mod1_aula1',
          title: 'Conhecendo o M2K Nexus',
          duration: 195, // 03:15 exatos
          durationStr: '03:15',
          synopsis: 'Apresentação detalhada da plataforma: entenda como o M2K Nexus unifica Pedidos ao Vivo, Gestão de Clientes, WhatsApp com IA e métricas financeiras em uma única operação.',
          totalSteps: 9,
          steps: [
            'ETAPA 1: Apresentação da proposta — Eliminar planilhas e centralizar o atendimento.',
            'ETAPA 2: Painel Operacional — Leitura dos cards de faturamento, pedidos e conexão de IA.',
            'ETAPA 3: Operação ao Vivo — Onde ocorrem os atendimentos, agenda e caixa diário.',
            'ETAPA 4: Pedidos ao Vivo — Fluxo no Kanban de recebimento, preparação e despacho.',
            'ETAPA 5: Catálogo & Vendas — Base unificada de clientes, histórico e vitrine online.',
            'ETAPA 6: Gestão & Inteligência — Parametrização da Assistente Virtual e relatórios.',
            'ETAPA 7: Atalhos Essenciais — Navegação ultra-rápida com Ctrl+K e recolhimento com Ctrl+B.',
            'ETAPA 8: Dicas Práticas — Abertura de caixa e monitoramento da Central de Alertas.',
            'ETAPA 9: Recapitulação — Síntese do conhecimento e transição para o login seguro.'
          ],
          tip: 'Fixe a aba do M2K Nexus no seu navegador durante o expediente e use o atalho Ctrl + K para abrir qualquer módulo em um segundo sem usar o mouse.',
          scenes: [
            {
              time: 0,
              endTime: 20,
              stepIndex: 1,
              stepTag: 'ETAPA 1 DE 9',
              stepTitle: 'Apresentação do Ecossistema M2K Nexus',
              view: 'dashboard',
              zoom: { scale: 1.0, origin: '50% 50%' },
              cursor: { x: 50, y: 35 },
              action: 'move',
              highlight: null,
              caption: 'Olá! Seja muito bem-vindo à Academia M2K Nexus. Nesta primeira aula, vamos conhecer a estrutura da plataforma.',
              narration: 'Olá! Seja muito bem-vindo à Academia M2K Nexus. Nesta aula de abertura, você vai aprender como a plataforma funciona, como ela unifica suas vendas, pedidos e WhatsApp em um único ambiente, e como navegar pelos menus com total segurança e agilidade.'
            },
            {
              time: 20,
              endTime: 42,
              stepIndex: 2,
              stepTag: 'ETAPA 2 DE 9',
              stepTitle: 'Finalidade & Painel Operacional',
              view: 'dashboard',
              zoom: { scale: 1.12, origin: 'center top' },
              cursor: { x: 45, y: 22 },
              action: 'move',
              highlight: { x: 230, y: 65, w: 530, h: 90 },
              arrow: { x: 500, y: 40, dir: 'down' },
              badge: {
                step: 'ETAPA 2',
                title: 'Indicadores Diários em Tempo Real',
                desc: 'Acompanhe faturamento, volume de pedidos e conexão do WhatsApp.',
                x: 230,
                y: 165
              },
              caption: 'O painel inicial centraliza o faturamento do dia, os pedidos em andamento e o status da sua Assistente IA.',
              narration: 'O M2K Nexus foi desenvolvido para eliminar planilhas paralelas e descentralizadas. Logo no painel principal, você acompanha o faturamento do dia em tempo real, a quantidade de pedidos em andamento e o status de conexão da sua inteligência artificial no WhatsApp.'
            },
            {
              time: 42,
              endTime: 65,
              stepIndex: 3,
              stepTag: 'ETAPA 3 DE 9',
              stepTitle: 'Barra Lateral & Operação ao Vivo',
              view: 'dashboard',
              zoom: { scale: 1.15, origin: 'left top' },
              cursor: { x: 12, y: 22 },
              action: 'move',
              highlight: { x: 8, y: 65, w: 185, h: 145 },
              arrow: { x: 205, y: 110, dir: 'left' },
              badge: {
                step: 'ETAPA 3',
                title: 'Grupo Operação ao Vivo',
                desc: 'Pedidos ao Vivo, Agenda, Caixa Diário e WhatsApp integrados.',
                x: 205,
                y: 75
              },
              caption: 'O grupo Operação ao Vivo reúne Pedidos, Agenda, Caixa Diário e WhatsApp para o atendimento ágil.',
              narration: 'Observe a barra lateral à esquerda. O primeiro grande grupo é a Operação ao Vivo. É aqui que você e sua equipe vão passar a maior parte do dia, operando os pedidos que chegam, gerenciando a agenda de clientes e controlando as entradas e saídas no Caixa Diário.'
            },
            {
              time: 65,
              endTime: 88,
              stepIndex: 4,
              stepTag: 'ETAPA 4 DE 9',
              stepTitle: 'Kanban de Pedidos ao Vivo',
              view: 'orders',
              zoom: { scale: 1.10, origin: 'center center' },
              cursor: { x: 38, y: 42 },
              action: 'click',
              highlight: { x: 240, y: 75, w: 225, h: 280 },
              arrow: { x: 350, y: 48, dir: 'down' },
              badge: {
                step: 'ETAPA 4',
                title: 'Fluxo Contínuo de Preparação',
                desc: 'Arraste os cards de Recebidos até Despachado sem atrasos.',
                x: 480,
                y: 80
              },
              caption: 'No Kanban de Pedidos, você arrasta os cards entre as etapas de preparação e despacho sem perder nenhuma entrega.',
              narration: 'Vejamos o quadro de Pedidos ao Vivo. Cada pedido feito pelo cliente no catálogo online ou pelo WhatsApp cria um card automático. Conforme a equipe separa ou prepara os itens, você arrasta o card para Em Preparação e depois para Despachado, mantendo a expedição em sincronia perfeita.'
            },
            {
              time: 88,
              endTime: 112,
              stepIndex: 5,
              stepTag: 'ETAPA 5 DE 9',
              stepTitle: 'Catálogo de Vendas & Clientes',
              view: 'leads',
              zoom: { scale: 1.12, origin: 'center center' },
              cursor: { x: 80, y: 35 },
              action: 'click',
              highlight: { x: 240, y: 70, w: 540, h: 220 },
              arrow: { x: 740, y: 40, dir: 'down' },
              badge: {
                step: 'ETAPA 5',
                title: 'Base de Clientes & WhatsApp Direto',
                desc: 'Abra conversas no WhatsApp com 1 clique sem salvar contato.',
                x: 250,
                y: 300
              },
              caption: 'Em Catálogo e Vendas, você organiza seus produtos, clientes e dispara conversas no WhatsApp com um único clique.',
              narration: 'No segundo grupo, Catálogo e Vendas, você gerencia toda a sua carteira de clientes, produtos e o funil comercial. Aqui você pode cadastrar novos clientes, acompanhar o histórico de compras e iniciar conversas no WhatsApp com apenas um clique, sem precisar salvar o contato no celular.'
            },
            {
              time: 112,
              endTime: 136,
              stepIndex: 6,
              stepTag: 'ETAPA 6 DE 9',
              stepTitle: 'Gestão Inteligente & Automação com IA',
              view: 'ai',
              zoom: { scale: 1.12, origin: 'center center' },
              cursor: { x: 45, y: 40 },
              action: 'move',
              highlight: { x: 240, y: 80, w: 540, h: 240 },
              arrow: { x: 500, y: 55, dir: 'down' },
              badge: {
                step: 'ETAPA 6',
                title: 'Assistente IA & Relatórios de Venda',
                desc: 'Atendimento inteligente 24h e análise de receita e conversão.',
                x: 250,
                y: 330
              },
              caption: 'Em Gestão e Inteligência, você configura a Inteligência Artificial e visualiza relatórios de desempenho e ticket médio.',
              narration: 'O terceiro grupo é Gestão e Inteligência. É nele que você parametriza o comportamento da sua Assistente Virtual com Inteligência Artificial, define instruções do cardápio e acessa relatórios detalhados com gráficos de faturamento, ticket médio e produtos mais vendidos.'
            },
            {
              time: 136,
              endTime: 160,
              stepIndex: 7,
              stepTag: 'ETAPA 7 DE 9',
              stepTitle: 'Atalhos Globais (Ctrl+K e Ctrl+B)',
              view: 'dashboard',
              zoom: { scale: 1.14, origin: 'center top' },
              cursor: { x: 75, y: 15 },
              action: 'click',
              highlight: { x: 620, y: 8, w: 190, h: 36 },
              arrow: { x: 710, y: 50, dir: 'up' },
              badge: {
                step: 'ETAPA 7',
                title: 'Navegação Ultra-Rápida',
                desc: 'Pressione Ctrl+K para buscar qualquer tela e Ctrl+B para recolher o menu.',
                x: 420,
                y: 50
              },
              caption: 'Use Ctrl+K para a busca rápida global e Ctrl+B para recolher a barra lateral e ampliar a visualização da tela.',
              narration: 'Para acelerar sua rotina, o M2K Nexus possui atalhos de alta produtividade. Pressione Ctrl mais K a qualquer momento para abrir a busca rápida e navegar para qualquer tela em um segundo. E para ganhar mais espaço visual, use Ctrl mais B ou clique no ícone da logo para recolher a barra lateral.'
            },
            {
              time: 160,
              endTime: 180,
              stepIndex: 8,
              stepTag: 'ETAPA 8 DE 9',
              stepTitle: 'Boas Práticas & Erros Comuns',
              view: 'dashboard',
              zoom: { scale: 1.12, origin: 'right top' },
              cursor: { x: 80, y: 12 },
              action: 'move',
              highlight: { x: 755, y: 6, w: 45, h: 42 },
              arrow: { x: 775, y: 55, dir: 'up' },
              badge: {
                step: 'ETAPA 8',
                title: 'Rotina Sem Gargalos',
                desc: 'Abra o Caixa no início do dia e mantenha a Central de Alertas zerada.',
                x: 480,
                y: 55
              },
              caption: 'Dica prática: abra o Caixa Diário no início do expediente e monitore a Central de Alertas para não deixar pedidos esperando.',
              narration: 'Uma dica prática indispensável: no início de cada turno, certifique-se de que o Caixa Diário esteja aberto com o saldo inicial e verifique o sino de alertas no topo para responder pedidos pendentes. Isso evita atrasos e garante a satisfação dos seus clientes.'
            },
            {
              time: 180,
              endTime: 195,
              stepIndex: 9,
              stepTag: 'ETAPA 9 DE 9',
              stepTitle: 'Recapitulação & Conclusão',
              view: 'dashboard',
              zoom: { scale: 1.0, origin: 'center center' },
              cursor: { x: 50, y: 50 },
              action: 'move',
              highlight: null,
              badge: {
                step: 'CONCLUÍDO',
                title: 'Parabéns pela conclusão!',
                desc: 'Você dominou a visão geral. Próxima aula: Como acessar com segurança.',
                x: 250,
                y: 160
              },
              caption: 'Excelente trabalho! Você concluiu a Aula 1.1. Na próxima aula, aprenderemos sobre acesso seguro e gestão de perfil.',
              narration: 'Excelente trabalho! Agora você já domina a visão geral do M2K Nexus. Na próxima aula, vamos aprender como realizar o login com segurança e gerenciar seu perfil. Clique no botão de próxima aula para continuar!'
            }
          ]
        },
        {
          id: 'mod1_aula2',
          title: 'Como acessar a plataforma e segurança',
          duration: 165, // 02:45
          durationStr: '02:45',
          synopsis: 'Aprenda como fazer login com segurança, manter sua sessão ativa e alterar sua senha de acesso.',
          steps: [
            'Acesse o endereço da sua plataforma no navegador (ex.: http://localhost:5298/login).',
            'Informe seu e-mail corporativo cadastrado e sua senha segura.',
            'Marque a opção "Lembrar-me neste dispositivo" se estiver no seu computador pessoal.',
            'Clique no botão verde "Entrar no Nexus".',
            'Caso precise alterar a senha, acesse o menu Perfil no canto inferior da tela.'
          ],
          tip: 'Nunca compartilhe sua senha administrativa. O M2K Nexus permite cadastrar múltiplos operadores com perfis e permissões individuais.',
          scenes: [
            { time: 0, view: 'login', cursor: { x: 50, y: 40 }, action: 'move', caption: 'Bem-vindo! Vamos aprender a acessar o M2K Nexus com segurança.', narration: 'Bem-vindo! Vamos aprender a acessar o M2K Nexus com segurança pelo formulário de autenticação.' },
            { time: 6, view: 'login', cursor: { x: 50, y: 46 }, action: 'type', spotlight: { x: 380, y: 220, w: 260, h: 42, tip: 'Informe seu e-mail' }, caption: 'Digite seu e-mail de acesso corporativo cadastrado.', narration: 'Digite seu e-mail corporativo no campo indicado.' },
            { time: 14, view: 'login', cursor: { x: 50, y: 56 }, action: 'type', spotlight: { x: 380, y: 280, w: 260, h: 42, tip: 'Digite sua senha' }, caption: 'Digite sua senha de alta segurança e confirme.', narration: 'Em seguida, digite sua senha de acesso com caracteres seguros.' },
            { time: 22, view: 'login', cursor: { x: 50, y: 68 }, action: 'click', spotlight: { x: 380, y: 340, w: 260, h: 46, tip: 'Clique em Entrar' }, caption: 'Clique no botão verde Entrar no Nexus.', narration: 'Clique no botão verde Entrar no Nexus para abrir o painel principal com suas permissões validadas.' },
            { time: 30, view: 'dashboard', cursor: { x: 50, y: 30 }, action: 'move', caption: 'Acesso realizado com sucesso ao seu workspace seguro!', narration: 'Pronto! Você está autenticado no seu workspace exclusivo com proteção total dos seus dados.' }
          ]
        },
        {
          id: 'mod1_aula3',
          title: 'Conhecendo o painel principal e atalhos',
          duration: 210, // 03:30
          durationStr: '03:30',
          synopsis: 'Explore o Dashboard operacional, a barra superior de alertas e aprenda a usar atalhos rápidos como Ctrl+K e Ctrl+B.',
          steps: [
            'Observe os cards de métricas no topo do Dashboard com faturamento e pedidos de hoje.',
            'Pressione Ctrl + K no teclado (ou clique na lupa superior) para abrir a Busca Rápida.',
            'Digite o nome de qualquer módulo (ex: "Clientes" ou "Caixa") e aperte Enter para navegar imediatamente.',
            'Pressione Ctrl + B ou clique no ícone da logo no topo da barra lateral para recolher o menu e ganhar mais espaço em tela.'
          ],
          tip: 'O atalho Ctrl+K acelera drasticamente sua rotina diária, permitindo criar um novo cliente ou pedido sem tirar as mãos do teclado.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 50, y: 20 }, action: 'move', caption: 'Nesta aula, você vai aprender a navegar pelo painel e usar atalhos produtivos.', narration: 'Nesta aula, você vai aprender a navegar pelo painel principal e usar atalhos que multiplicam sua produtividade.' },
            { time: 8, view: 'dashboard', cursor: { x: 80, y: 15 }, action: 'click', spotlight: { x: 620, y: 12, w: 200, h: 36, tip: 'Atalho Busca Rápida (Ctrl+K)' }, caption: 'Pressione Ctrl + K ou clique na barra de busca superior.', narration: 'Pressione a combinação Ctrl mais K ou clique na busca superior para abrir a paleta de comandos rápidos.' },
            { time: 18, view: 'command_palette', cursor: { x: 50, y: 40 }, action: 'type', spotlight: { x: 320, y: 140, w: 380, h: 44, tip: 'Digite o que procura' }, caption: 'Digite o nome de uma tela, ação ou cliente.', narration: 'Digite o que você precisa, como Novo Cliente ou Pedidos ao Vivo, e pressione Enter para abrir na hora.' },
            { time: 28, view: 'dashboard', cursor: { x: 8, y: 12 }, action: 'click', spotlight: { x: 8, y: 10, w: 40, h: 40, tip: 'Recolher Menu (Ctrl+B)' }, caption: 'Clique na logo ou aperte Ctrl+B para recolher a barra lateral.', narration: 'Para ganhar mais espaço visual na tela, aperte Ctrl mais B ou clique no ícone de recolhimento da barra lateral.' }
          ]
        },
        {
          id: 'mod1_aula4',
          title: 'Navegação pelos menus e grupos funcionais',
          duration: 190, // 03:10
          durationStr: '03:10',
          synopsis: 'Entenda como os menus estão agrupados e como abrir e recolher cada grupo para manter a tela limpa.',
          steps: [
            'Verifique os 3 grupos: Operação ao Vivo, Catálogo & Vendas e Gestão & Inteligência.',
            'Clique no título de um grupo para recolhê-lo ou expandi-lo conforme sua necessidade.',
            'O M2K Nexus salva sua preferência de grupos abertos automaticamente no navegador.',
            'No celular ou tablet, use o botão de menu sanduíche no canto superior esquerdo.'
          ],
          tip: 'Se você trabalha principalmente no balcão de vendas, mantenha aberto apenas o grupo "Operação ao Vivo".',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 15, y: 15 }, action: 'move', caption: 'Vamos entender como a barra lateral organiza sua rotina de trabalho.', narration: 'Vamos entender como a barra lateral do M2K Nexus organiza os recursos de forma inteligente.' },
            { time: 8, view: 'dashboard', cursor: { x: 12, y: 22 }, action: 'click', spotlight: { x: 10, y: 70, w: 220, h: 32, tip: 'Grupo Operação ao Vivo' }, caption: 'O grupo Operação ao Vivo cuida do atendimento, caixa e pedidos.', narration: 'O grupo Operação ao Vivo cuida das tarefas que acontecem minuto a minuto, como pedidos, caixa e WhatsApp.' },
            { time: 18, view: 'dashboard', cursor: { x: 12, y: 42 }, action: 'click', spotlight: { x: 10, y: 160, w: 220, h: 32, tip: 'Grupo Catálogo & Vendas' }, caption: 'O grupo Catálogo & Vendas gerencia seus produtos, clientes e funil.', narration: 'Já o grupo Catálogo e Vendas centraliza os produtos que você vende, seus clientes e o funil comercial.' },
            { time: 28, view: 'dashboard', cursor: { x: 12, y: 62 }, action: 'click', spotlight: { x: 10, y: 250, w: 220, h: 32, tip: 'Grupo Gestão & Inteligência' }, caption: 'E em Gestão & Inteligência, você tem a IA e relatórios estratégicos.', narration: 'E em Gestão e Inteligência, você configura o cérebro da Inteligência Artificial e visualiza métricas de crescimento.' }
          ]
        },
        {
          id: 'mod1_aula5',
          title: 'Configurações iniciais da sua empresa',
          duration: 240, // 04:00
          durationStr: '04:00',
          synopsis: 'Configure os dados institucionais da sua empresa: nome comercial, logotipo, telefone oficial de WhatsApp e horários de funcionamento.',
          steps: [
            'No rodapé do menu lateral, clique no seu nome de usuário ou vá em "Minha Empresa & Perfil".',
            'Preencha o Nome Fantasia e a Razão Social da sua empresa.',
            'Insira o número oficial de WhatsApp com DDD (ex: 11 99999-9999).',
            'Faça o upload do logotipo da sua marca (em PNG ou JPEG com boa resolução).',
            'Configure o endereço comercial para cálculo de entregas e os horários de atendimento.',
            'Clique em "Salvar Configurações".'
          ],
          tip: 'O logotipo e o nome da sua empresa configurados aqui serão exibidos no seu catálogo online público para os seus clientes.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 12, y: 88 }, action: 'move', caption: 'Agora vamos personalizar os dados da sua empresa no sistema.', narration: 'Agora vamos personalizar as informações da sua empresa para que seu catálogo e atendimento fiquem com a sua cara.' },
            { time: 8, view: 'profile', cursor: { x: 12, y: 88 }, action: 'click', spotlight: { x: 260, y: 80, w: 580, h: 380, tip: 'Tela Minha Empresa & Perfil' }, caption: 'Acesse Minha Empresa & Perfil no menu inferior.', narration: 'Acesse Minha Empresa e Perfil no menu inferior da barra lateral.' },
            { time: 18, view: 'profile', cursor: { x: 40, y: 35 }, action: 'type', spotlight: { x: 280, y: 130, w: 340, h: 38, tip: 'Nome da sua Empresa' }, caption: 'Preencha o nome comercial que seus clientes conhecem.', narration: 'Preencha o nome comercial da sua empresa e o telefone principal com DDD.' },
            { time: 28, view: 'profile', cursor: { x: 40, y: 55 }, action: 'click', spotlight: { x: 280, y: 220, w: 220, h: 42, tip: 'Upload do Logotipo' }, caption: 'Adicione o logotipo da sua marca para estampar seu catálogo.', narration: 'Envie o logotipo da sua marca para que seu catálogo online fique profissional e atraente.' },
            { time: 38, view: 'profile', cursor: { x: 40, y: 80 }, action: 'click', spotlight: { x: 280, y: 380, w: 180, h: 40, tip: 'Salvar Configurações' }, caption: 'Clique em Salvar para atualizar instantaneamente o sistema.', narration: 'Clique em Salvar para aplicar as configurações a todos os seus atendimentos e canais de venda.' }
          ]
        }
      ]
    },
    {
      id: 'mod2',
      num: 2,
      title: 'Módulo 2 — Gestão de clientes',
      desc: 'Aprenda a cadastrar, organizar, filtrar e manter o histórico completo de clientes e contatos.',
      icon: '<path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>',
      lessons: [
        {
          id: 'mod2_aula1',
          title: 'Como cadastrar um cliente',
          duration: 220, // 03:40
          durationStr: '03:40',
          synopsis: 'Aprenda o passo a passo completo para cadastrar novos clientes, com telefone, WhatsApp, e-mail e tags de segmentação.',
          steps: [
            'Acesse o menu "Clientes" em Catálogo & Vendas.',
            'Clique no botão verde "+ Novo Cliente" no canto superior direito.',
            'Preencha o Nome Completo ou Razão Social do cliente.',
            'Digite o WhatsApp com DDD para habilitar mensagens automáticas.',
            'Selecione a fase inicial no Funil (ex: Novo Lead ou Qualificado).',
            'Adicione tags relevantes (ex.: "VIP", "Indicação", "Restaurante").',
            'Clique em "Salvar Cliente" para gravar o registro.'
          ],
          tip: 'Sempre cadastre o WhatsApp com o DDD correto. Isso permite que a IA e os disparos do sistema funcionem sem erros.',
          scenes: [
            { time: 0, view: 'leads', cursor: { x: 12, y: 38 }, action: 'click', caption: 'Nesta aula, você vai aprender a cadastrar um novo cliente no sistema.', narration: 'Nesta aula prática, você vai aprender o procedimento exato para cadastrar um novo cliente no M2K Nexus.' },
            { time: 6, view: 'leads', cursor: { x: 88, y: 14 }, action: 'click', spotlight: { x: 740, y: 12, w: 150, h: 38, tip: '1. Clique em + Novo Cliente' }, caption: 'No canto superior direito, clique em + Novo Cliente.', narration: 'No menu Clientes, clique no botão superior Novo Cliente para abrir o painel lateral de cadastro.' },
            { time: 14, view: 'lead_form', cursor: { x: 75, y: 30 }, action: 'type', spotlight: { x: 620, y: 120, w: 320, h: 40, tip: '2. Digite o Nome do Cliente' }, caption: 'Digite o nome do cliente ou da empresa.', narration: 'No primeiro campo, digite o nome completo do cliente ou a razão social da empresa.' },
            { time: 24, view: 'lead_form', cursor: { x: 75, y: 44 }, action: 'type', spotlight: { x: 620, y: 190, w: 320, h: 40, tip: '3. Preencha o WhatsApp com DDD' }, caption: 'Preencha o número de WhatsApp com DDD.', narration: 'Preencha o número de WhatsApp com DDD. Este número será usado para atendimentos e envio de avisos de pedidos.' },
            { time: 34, view: 'lead_form', cursor: { x: 75, y: 88 }, action: 'click', spotlight: { x: 620, y: 420, w: 320, h: 42, tip: '4. Clique em Salvar Cliente' }, caption: 'Clique no botão verde Salvar Cliente.', narration: 'Revise os dados e clique em Salvar Cliente. O cliente já aparece instantaneamente na sua lista operacional!' },
            { time: 42, view: 'leads', cursor: { x: 45, y: 35 }, action: 'move', spotlight: { x: 260, y: 110, w: 640, h: 56, tip: '5. Cliente salvo e disponível' }, caption: 'Perfeito! O cliente foi salvo e já está disponível para atendimento.', narration: 'Perfeito! O cadastro está concluído e pronto para receber pedidos e mensagens pelo WhatsApp.' }
          ]
        },
        {
          id: 'mod2_aula2',
          title: 'Como editar informações e dados cadastrais',
          duration: 170, // 02:50
          durationStr: '02:50',
          synopsis: 'Veja como atualizar dados, corrigir telefones, trocar tags de segmentação e adicionar notas importantes ao cadastro.',
          steps: [
            'Localize o cliente na lista de Clientes.',
            'Clique sobre o nome do cliente ou no botão "Editar".',
            'O drawer lateral com todos os dados será exibido.',
            'Atualize as informações desejadas (endereço, e-mail, observações).',
            'Clique no botão "Salvar Alterações".'
          ],
          tip: 'Utilize o campo de Observações para registrar preferências especiais do cliente, como restrições alimentares ou instruções de entrega.',
          scenes: [
            { time: 0, view: 'leads', cursor: { x: 45, y: 30 }, action: 'move', caption: 'Aprenda a editar informações de um cliente já cadastrado.', narration: 'Aprenda a editar e atualizar as informações de qualquer cliente cadastrado no M2K Nexus.' },
            { time: 8, view: 'leads', cursor: { x: 45, y: 32 }, action: 'click', spotlight: { x: 260, y: 110, w: 640, h: 56, tip: 'Clique no cliente para abrir a ficha' }, caption: 'Clique na linha do cliente para abrir a ficha completa.', narration: 'Basta clicar na linha do cliente para abrir a gaveta lateral com todas as informações.' },
            { time: 18, view: 'lead_form', cursor: { x: 75, y: 55 }, action: 'type', spotlight: { x: 620, y: 250, w: 320, h: 80, tip: 'Adicione anotações e observações' }, caption: 'Modifique os dados ou adicione preferências nas anotações.', narration: 'Atualize os dados desejados ou adicione anotações sobre os hábitos de compra do cliente.' },
            { time: 28, view: 'lead_form', cursor: { x: 75, y: 88 }, action: 'click', spotlight: { x: 620, y: 420, w: 320, h: 42, tip: 'Clique em Salvar Alterações' }, caption: 'Salve as alterações para atualizar o cadastro.', narration: 'Clique em Salvar Alterações e as atualizações ficarão imediatamente visíveis para toda a equipe.' }
          ]
        },
        {
          id: 'mod2_aula3',
          title: 'Histórico e linha do tempo de atividades',
          duration: 200, // 03:20
          durationStr: '03:20',
          synopsis: 'Acompanhe todas as interações com o cliente: ligações, reuniões, orçamentos enviados e histórico de pedidos.',
          steps: [
            'Abra os detalhes do cliente desejado.',
            'Role até a seção "Linha do Tempo de Atividades".',
            'Para registrar um novo contato, clique em "Nova Atividade".',
            'Escolha o tipo: Ligação, Mensagem, Reunião ou Tarefa.',
            'Digite o resumo do que foi tratado e clique em Salvar.'
          ],
          tip: 'Registrar cada ligação evita retrabalho e permite que qualquer membro da sua equipe assuma o atendimento com contexto total.',
          scenes: [
            { time: 0, view: 'leads', cursor: { x: 45, y: 35 }, action: 'click', caption: 'Conheça a linha do tempo de atividades de cada cliente.', narration: 'Vamos conhecer a linha do tempo de atividades, que registra tudo o que acontece com o cliente.' },
            { time: 8, view: 'lead_timeline', cursor: { x: 60, y: 45 }, action: 'move', spotlight: { x: 300, y: 140, w: 540, h: 260, tip: 'Linha do Tempo de Interações' }, caption: 'Veja todo o histórico cronológico de ligações, mensagens e pedidos.', narration: 'Aqui você visualiza todas as ligações, orçamentos e mensagens trocadas em ordem cronológica.' },
            { time: 18, view: 'lead_timeline', cursor: { x: 78, y: 22 }, action: 'click', spotlight: { x: 640, y: 90, w: 160, h: 36, tip: '+ Registrar Atividade' }, caption: 'Clique em Registrar Atividade para adicionar uma nova anotação.', narration: 'Clique em Registrar Atividade para documentar um contato telefônico ou um retorno agendado.' }
          ]
        },
        {
          id: 'mod2_aula4',
          title: 'Como localizar clientes com busca e filtros',
          duration: 150, // 02:30
          durationStr: '02:30',
          synopsis: 'Use a barra de pesquisa rápida e filtros avançados para encontrar qualquer cliente em segundos por nome, telefone ou status.',
          steps: [
            'Na tela de Clientes, localize a barra de pesquisa no topo da tabela.',
            'Digite parte do nome ou os dígitos do telefone.',
            'Use os botões de filtro por status: "Novos", "Em Contato", "Ganhos".',
            'Filtre por tags como "VIP" para campanhas promocionais direcionadas.'
          ],
          tip: 'Você pode digitar apenas os 4 últimos dígitos do telefone do cliente para localizá-lo rapidamente enquanto atende ao telefone.',
          scenes: [
            { time: 0, view: 'leads', cursor: { x: 40, y: 15 }, action: 'move', caption: 'Aprenda a pesquisar clientes em segundos.', narration: 'Aprenda a pesquisar e filtrar clientes em bases com milhares de registros de forma instantânea.' },
            { time: 8, view: 'leads', cursor: { x: 35, y: 15 }, action: 'type', spotlight: { x: 260, y: 12, w: 260, h: 38, tip: 'Digite o nome ou telefone' }, caption: 'Digite parte do nome ou número do cliente na barra de busca.', narration: 'Digite o nome do cliente ou apenas alguns números do telefone na caixa de busca.' },
            { time: 18, view: 'leads', cursor: { x: 65, y: 15 }, action: 'click', spotlight: { x: 530, y: 12, w: 110, h: 38, tip: 'Filtro por Status' }, caption: 'Selecione o filtro por status da negociação.', narration: 'Use os botões de filtro para ver somente clientes com propostas abertas ou compras recentes.' }
          ]
        },
        {
          id: 'mod2_aula5',
          title: 'Ações diretas e conversa no WhatsApp',
          duration: 135, // 02:15
          durationStr: '02:15',
          synopsis: 'Dispare conversas com um clique direto da listagem de clientes para o WhatsApp oficial.',
          steps: [
            'Ao lado de qualquer cliente, localize o ícone verde do WhatsApp.',
            'Clique no ícone para abrir a conversa instantaneamente.',
            'Você pode iniciar pelo WhatsApp Web ou diretamente pelo Atendimento Integrado do M2K Nexus.'
          ],
          tip: 'Não há necessidade de salvar o número do cliente na agenda do seu celular: o M2K Nexus abre a conversa diretamente.',
          scenes: [
            { time: 0, view: 'leads', cursor: { x: 80, y: 35 }, action: 'move', caption: 'Conecte-se com seu cliente pelo WhatsApp com 1 clique.', narration: 'No M2K Nexus, você conversa com o cliente pelo WhatsApp com apenas um clique, sem precisar salvar o contato no celular.' },
            { time: 8, view: 'leads', cursor: { x: 82, y: 35 }, action: 'click', spotlight: { x: 780, y: 115, w: 38, h: 38, tip: 'Botão Falar no WhatsApp' }, caption: 'Clique no ícone verde do WhatsApp na linha do cliente.', narration: 'Basta clicar no botão verde do WhatsApp ao lado do nome do cliente para abrir a conversa imediatamente.' }
          ]
        }
      ]
    },
    {
      id: 'mod3',
      num: 3,
      title: 'Módulo 3 — Gestão e financeiro',
      desc: 'Domine os pedidos ao vivo, caixa diário, vitrine online de produtos e relatórios de vendas.',
      icon: '<rect x="2" y="4" width="20" height="16" rx="2"/><line x1="2" y1="10" x2="22" y2="10"/><circle cx="12" cy="15" r="2"/>',
      lessons: [
        {
          id: 'mod3_aula1',
          title: 'Gestão de pedidos ao vivo no Kanban',
          duration: 255, // 04:15
          durationStr: '04:15',
          synopsis: 'Como operar o quadro de pedidos ao vivo: etapas de recebimento, preparação, despacho, entrega e aviso automático.',
          steps: [
            'Acesse o menu "Pedidos ao Vivo" em Operação ao Vivo.',
            'Visualize as colunas: Recebido, Em Preparação, Pronto, Despachado e Concluído.',
            'Arraste o card do pedido conforme o progresso na sua cozinha ou expedição.',
            'Ao mover para "Despachado", o cliente pode receber o link com acompanhamento em tempo real.',
            'Clique no card para ver itens, endereço de entrega e telefone.'
          ],
          tip: 'Mantenha o painel de Pedidos em uma tela visível para a equipe de separação ou cozinha para agilizar a entrega.',
          scenes: [
            { time: 0, view: 'orders', cursor: { x: 20, y: 20 }, action: 'move', caption: 'Aprenda a gerenciar os pedidos da sua operação em tempo real.', narration: 'Nesta aula fundamental, vamos aprender a operar o quadro Kanban de Pedidos ao Vivo do M2K Nexus.' },
            { time: 8, view: 'orders', cursor: { x: 35, y: 40 }, action: 'click', spotlight: { x: 250, y: 80, w: 220, h: 360, tip: 'Coluna Recebidos' }, caption: 'Novos pedidos chegam automaticamente na coluna Recebido.', narration: 'Quando um cliente faz um pedido no catálogo ou no WhatsApp, o card aparece instantaneamente na coluna de Recebidos.' },
            { time: 18, view: 'orders', cursor: { x: 35, y: 45 }, action: 'move', spotlight: { x: 480, y: 80, w: 220, h: 360, tip: 'Arrastar para Em Preparação' }, caption: 'Arraste o pedido para Em Preparação para avisar a equipe.', narration: 'Arraste o card para Em Preparação assim que a equipe iniciar a separação ou produção dos itens.' },
            { time: 28, view: 'orders', cursor: { x: 60, y: 45 }, action: 'move', spotlight: { x: 710, y: 80, w: 220, h: 360, tip: 'Coluna Despachado / Entrega' }, caption: 'Mova para Despachado quando o motoboy sair para entrega.', narration: 'Ao despachar o pedido, mova o card para a coluna de entrega para manter o status sempre atualizado.' }
          ]
        },
        {
          id: 'mod3_aula2',
          title: 'Caixa diário e controle de movimentações',
          duration: 270, // 04:30
          durationStr: '04:30',
          synopsis: 'Aprenda a abrir o caixa do dia, lançar entradas, saídas/sangrias de valores e realizar o fechamento seguro com conferência.',
          steps: [
            'Acesse o menu "Caixa Diário" em Operação ao Vivo.',
            'Verifique se o caixa do dia está aberto ou informe o saldo inicial em dinheiro.',
            'Para registrar uma venda no balcão, clique em "Nova Entrada" e selecione o método (Dinheiro, PIX, Cartão).',
            'Para registrar pagamentos de despesas ou retirada de sócios, clique em "Nova Saída/Sangria".',
            'No fim do turno, clique em "Fechar Caixa Diário" e confira o total em mãos contra o sistema.'
          ],
          tip: 'Sempre confira os valores em dinheiro antes de fechar o caixa. O M2K Nexus gera um resumo de conferência detalhado por forma de pagamento.',
          scenes: [
            { time: 0, view: 'cash', cursor: { x: 30, y: 15 }, action: 'move', caption: 'Controle todo o dinheiro da sua empresa com o Caixa Diário.', narration: 'O módulo de Caixa Diário garante total transparência financeira das entradas e saídas do seu negócio.' },
            { time: 8, view: 'cash', cursor: { x: 78, y: 15 }, action: 'click', spotlight: { x: 640, y: 15, w: 140, h: 38, tip: '+ Nova Entrada' }, caption: 'Lance entradas em dinheiro, PIX ou cartão com 1 clique.', narration: 'Clique em Nova Entrada para lançar recebimentos em dinheiro, PIX ou cartões de débito e crédito.' },
            { time: 18, view: 'cash', cursor: { x: 62, y: 15 }, action: 'click', spotlight: { x: 490, y: 15, w: 140, h: 38, tip: '- Registrar Saída/Sangria' }, caption: 'Registre sangrias e compras rápidas para não perder o controle.', narration: 'Sempre que houver pagamento de despesa ou sangria de dinheiro, lance imediatamente na opção de Saída.' },
            { time: 28, view: 'cash', cursor: { x: 88, y: 15 }, action: 'click', spotlight: { x: 790, y: 15, w: 120, h: 38, tip: 'Fechar Caixa Diário' }, caption: 'No final do dia, feche o caixa e confira o saldo com precisão.', narration: 'No encerramento do expediente, clique em Fechar Caixa para conferir os totais e emitir o relatório de fechamento.' }
          ]
        },
        {
          id: 'mod3_aula3',
          title: 'Vitrine e catálogo online de produtos',
          duration: 240, // 04:00
          durationStr: '04:00',
          synopsis: 'Cadastre seus produtos, insira fotos, defina categorias e gere o link público para seus clientes comprarem pelo celular.',
          steps: [
            'Acesse o menu "Vitrine & Catálogo" em Catálogo & Vendas.',
            'Clique em "+ Novo Produto".',
            'Preencha o Nome, Categoria, Preço de venda e Descrição atraente.',
            'Adicione fotos nítidas dos produtos.',
            'Copie o Link Público do Catálogo (ex: /c/sua-loja) e compartilhe na bio do Instagram ou envie pelo WhatsApp.'
          ],
          tip: 'Coloque fotos reais e bem iluminadas dos seus produtos. Clientes compram até 3x mais quando visualizam fotos nítidas.',
          scenes: [
            { time: 0, view: 'products', cursor: { x: 25, y: 15 }, action: 'move', caption: 'Crie seu catálogo digital e venda 24 horas por dia.', narration: 'Com a Vitrine Digital do M2K Nexus, seus clientes visualizam fotos e fazem pedidos pelo próprio smartphone.' },
            { time: 8, view: 'products', cursor: { x: 85, y: 14 }, action: 'click', spotlight: { x: 720, y: 12, w: 160, h: 38, tip: '+ Novo Produto' }, caption: 'Clique em + Novo Produto para cadastrar um item.', narration: 'Clique em Novo Produto para abrir a ficha de cadastro do seu item.' },
            { time: 18, view: 'products', cursor: { x: 45, y: 35 }, action: 'type', spotlight: { x: 300, y: 120, w: 320, h: 40, tip: 'Preencha Nome e Preço' }, caption: 'Defina nome, preço, categoria e opções adicionais.', narration: 'Defina o nome, valor de venda, categoria e opcionais que o cliente pode escolher.' },
            { time: 28, view: 'products', cursor: { x: 60, y: 14 }, action: 'click', spotlight: { x: 460, y: 12, w: 180, h: 38, tip: 'Copiar Link do Catálogo' }, caption: 'Copie seu link público exclusivo e envie para clientes.', narration: 'Depois de cadastrado, copie seu link público exclusivo para divulgar no WhatsApp e redes sociais.' }
          ]
        },
        {
          id: 'mod3_aula4',
          title: 'Funil comercial e negociações',
          duration: 225, // 03:45
          durationStr: '03:45',
          synopsis: 'Gerencie orçamentos e vendas consultivas com o Funil Comercial, acompanhando o valor total em negociação por etapa.',
          steps: [
            'Acesse "Funil Comercial" em Catálogo & Vendas.',
            'Veja o fluxo de vendas dividido em etapas.',
            'Arraste as oportunidades conforme o cliente avança de "Proposta" para "Fechamento".',
            'Analise a soma monetária de cada etapa para prever o faturamento da semana.'
          ],
          tip: 'Nunca deixe uma oportunidade sem uma data de retorno agendada na Linha do Tempo.',
          scenes: [
            { time: 0, view: 'pipeline', cursor: { x: 25, y: 20 }, action: 'move', caption: 'Controle suas oportunidades de venda no Funil Comercial.', narration: 'O Funil Comercial permite acompanhar cada proposta de venda desde o primeiro contato até o fechamento.' },
            { time: 10, view: 'pipeline', cursor: { x: 40, y: 40 }, action: 'move', spotlight: { x: 260, y: 80, w: 200, h: 350, tip: 'Etapas de Negociação' }, caption: 'Acompanhe o valor total acumulado em cada coluna.', narration: 'Veja no topo de cada coluna o valor total que você tem em negociação aberta.' }
          ]
        },
        {
          id: 'mod3_aula5',
          title: 'Relatórios financeiros e métricas de vendas',
          duration: 200, // 03:20
          durationStr: '03:20',
          synopsis: 'Entenda os gráficos de faturamento, ticket médio, dias de pico de vendas e taxas de conversão de clientes.',
          steps: [
            'Acesse o menu "Métricas & Vendas" em Gestão & Inteligência.',
            'Escolha o período de análise: Hoje, 7 dias, Mês Atual.',
            'Verifique o Faturamento Total e a quantidade de pedidos entregues.',
            'Analise o Ticket Médio por pedido para planejar combos promocionais.'
          ],
          tip: 'Monitore os horários de maior volume de pedidos para reforçar sua equipe de atendimento nesses horários.',
          scenes: [
            { time: 0, view: 'reports', cursor: { x: 40, y: 15 }, action: 'move', caption: 'Analise o desempenho do seu negócio com dados precisos.', narration: 'Em Métricas e Vendas, você tem visibilidade completa sobre o faturamento e crescimento da sua empresa.' },
            { time: 10, view: 'reports', cursor: { x: 50, y: 35 }, action: 'move', spotlight: { x: 260, y: 100, w: 640, h: 280, tip: 'Gráficos de Vendas' }, caption: 'Gráficos claros de receita diária e produtos mais vendidos.', narration: 'Identifique quais produtos geram mais lucro e quais dias da semana têm maior procura.' }
          ]
        }
      ]
    },
    {
      id: 'mod4',
      num: 4,
      title: 'Módulo 4 — Lembretes e organização',
      desc: 'Organize sua rotina de trabalho com a agenda ao vivo, tarefas com prazos e central de alertas.',
      icon: '<rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/>',
      lessons: [
        {
          id: 'mod4_aula1',
          title: 'Agenda ao vivo e horários de atendimento',
          duration: 210, // 03:30
          durationStr: '03:30',
          synopsis: 'Como utilizar a Agenda ao Vivo para agendar atendimentos, reservas ou visitas e gerenciar comparecimentos.',
          steps: [
            'Acesse "Agenda ao Vivo" no menu Operação ao Vivo.',
            'Selecione a data e o horário desejado.',
            'Vincule o agendamento ao cadastro de um cliente.',
            'Atualize o status conforme o cliente comparece (Confirmado, Atendido, Falta).'
          ],
          tip: 'A integração com WhatsApp pode enviar lembretes automáticos de agendamento horas antes para diminuir faltas.',
          scenes: [
            { time: 0, view: 'agenda', cursor: { x: 30, y: 20 }, action: 'move', caption: 'Organize horários e atendimentos com a Agenda ao Vivo.', narration: 'A Agenda ao Vivo do M2K Nexus elimina conflitos de horários e faltas de clientes.' },
            { time: 10, view: 'agenda', cursor: { x: 75, y: 15 }, action: 'click', spotlight: { x: 620, y: 12, w: 160, h: 38, tip: '+ Novo Agendamento' }, caption: 'Clique para agendar um novo compromisso.', narration: 'Basta clicar no botão superior para reservar um horário para o seu cliente.' }
          ]
        },
        {
          id: 'mod4_aula2',
          title: 'Gestão de tarefas e prazos',
          duration: 180, // 03:00
          durationStr: '03:00',
          synopsis: 'Crie tarefas com data limite, prioridade alta/média e atribua aos membros da sua equipe.',
          steps: [
            'Acesse o menu Tarefas ou use o atalho Ctrl+K e digite "Tarefas".',
            'Clique em "+ Nova Tarefa" e defina o título da ação.',
            'Defina a data e horário de vencimento.',
            'Marque a caixa de conclusão quando a tarefa for finalizada.'
          ],
          tip: 'Revise suas tarefas pendentes no início de cada manhã para planejar o dia com prioridades claras.',
          scenes: [
            { time: 0, view: 'tasks', cursor: { x: 35, y: 20 }, action: 'move', caption: 'Nunca mais esqueça um compromisso com o gestor de tarefas.', narration: 'O módulo de tarefas mantém toda a equipe alinhada com prazos e entregas sob controle.' }
          ]
        },
        {
          id: 'mod4_aula3',
          title: 'Central de alertas e notificações',
          duration: 160, // 02:40
          durationStr: '02:40',
          synopsis: 'Como monitorar a central de alertas para saber quando há pedidos pendentes, mensagens aguardando ou falhas operacionais.',
          steps: [
            'Observe o sino de notificações no canto superior direito do M2K Nexus.',
            'O badge numérico vermelho indica a quantidade de pendências urgentes.',
            'Clique no sino para abrir a Central de Alertas e resolver pendências diretamente.'
          ],
          tip: 'Mantenha o contador de alertas sempre zerado ao longo do dia para garantir excelência no atendimento.',
          scenes: [
            { time: 0, view: 'alerts', cursor: { x: 80, y: 12 }, action: 'click', spotlight: { x: 760, y: 8, w: 42, h: 42, tip: 'Central de Alertas' }, caption: 'Fique atento ao sino de notificações no topo da tela.', narration: 'O sino de alertas no topo avisa sobre pedidos urgentes e mensagens não respondidas.' }
          ]
        },
        {
          id: 'mod4_aula4',
          title: 'Rotina de trabalho e organização diária',
          duration: 190, // 03:10
          durationStr: '03:10',
          synopsis: 'Um checklist completo das melhores práticas de abertura e fechamento de turno no M2K Nexus.',
          steps: [
            '1. Abertura do dia: Verifique conexão do WhatsApp e abra o Caixa Diário com o saldo inicial.',
            '2. Ao longo do dia: Opere o quadro de Pedidos e responda chamados no Atendimento.',
            '3. Fechamento do dia: Confira recebimentos, feche o Caixa Diário e confira as tarefas pendentes.'
          ],
          tip: 'Criar uma rotina consistente de abertura e fechamento garante que seu estoque e financeiro nunca fiquem desajustados.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 50, y: 30 }, action: 'move', caption: 'Veja a rotina de trabalho recomendada para sua equipe.', narration: 'Adote este fluxo diário simples para manter sua operação organizada e sem surpresas.' }
          ]
        }
      ]
    },
    {
      id: 'mod5',
      num: 5,
      title: 'Módulo 5 — Automações e inteligência artificial',
      desc: 'Configure o WhatsApp oficial via QR Code, parametrize a Assistente com IA e use o modo de teste seguro.',
      icon: '<path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/>',
      lessons: [
        {
          id: 'mod5_aula1',
          title: 'O ecossistema de automações M2K Nexus',
          duration: 230, // 03:50
          durationStr: '03:50',
          synopsis: 'Conheça a arquitetura por trás das automações: como o n8n e a Evolution API trabalham em conjunto com a IA.',
          steps: [
            'Entenda como as mensagens do WhatsApp entram pela Evolution API.',
            'Como o M2K Nexus consulta a Inteligência Artificial para responder dúvidas de cardápio e preços.',
            'Como pedidos finalizados geram o card no quadro e notificam o operador.'
          ],
          tip: 'Tudo roda de forma local ou em nuvem segura, garantindo velocidade máxima e privacidade total para seus dados.',
          scenes: [
            { time: 0, view: 'automation', cursor: { x: 30, y: 20 }, action: 'move', caption: 'Conheça o motor de inteligência e automação do M2K Nexus.', narration: 'O M2K Nexus integra ferramentas de ponta para automatizar mensagens sem perder o toque humanizado.' }
          ]
        },
        {
          id: 'mod5_aula2',
          title: 'Conectando o WhatsApp via QR Code',
          duration: 210, // 03:30
          durationStr: '03:30',
          synopsis: 'Passo a passo para parear o WhatsApp oficial da sua empresa usando o QR Code no sistema.',
          steps: [
            'Acesse "WhatsApp" no menu Operação ao Vivo.',
            'Se a instância estiver desconectada, clique em "Conectar WhatsApp".',
            'Abra o WhatsApp no celular da sua empresa, vá em "Aparelhos Conectados" > "Conectar um Aparelho".',
            'Aponte a câmera para o QR Code na tela do computador.',
            'Aguarde o status mudar para o badge verde "Conectado".'
          ],
          tip: 'Mantenha o celular sempre conectado à internet (Wi-Fi estável ou 4G) e com bateria suficiente para manter a sincronização ativa.',
          scenes: [
            { time: 0, view: 'whatsapp_qr', cursor: { x: 45, y: 25 }, action: 'move', spotlight: { x: 380, y: 120, w: 260, h: 260, tip: 'QR Code de Conexão' }, caption: 'Conecte seu WhatsApp com facilidade pelo QR Code na tela.', narration: 'No menu WhatsApp, aponte a câmera do seu WhatsApp Business para o QR Code exibido na tela.' },
            { time: 12, view: 'whatsapp_connected', cursor: { x: 45, y: 40 }, action: 'move', spotlight: { x: 380, y: 120, w: 260, h: 60, tip: 'Status: Conectado' }, caption: 'Pronto! Conexão estabelecida com sucesso.', narration: 'Em segundos, o status mudará para Conectado e suas mensagens passarão a ser gerenciadas pela plataforma.' }
          ]
        },
        {
          id: 'mod5_aula3',
          title: 'Configurando a Assistente Virtual com IA',
          duration: 285, // 04:45
          durationStr: '04:45',
          synopsis: 'Defina a personalidade da sua IA, regras de atendimento, horários, instruções do cardápio e tom de voz da sua marca.',
          steps: [
            'Acesse o menu "Assistente IA" em Gestão & Inteligência.',
            'Preencha o Prompt Base com as regras do seu negócio (ex.: horário, formas de pagamento, link do catálogo).',
            'Defina o tom de voz: Formal, Descontraído, Acolhedor ou Consultivo.',
            'Defina quando a IA deve transferir o cliente para um atendente humano.',
            'Clique em "Salvar Configurações da IA".'
          ],
          tip: 'Instrua a IA a ser concisa e sempre direcionar o cliente para o link do catálogo quando ele pedir para ver os produtos.',
          scenes: [
            { time: 0, view: 'ai', cursor: { x: 25, y: 20 }, action: 'move', caption: 'Dê personalidade e conhecimento à sua Assistente de IA.', narration: 'Personalize o prompt da inteligência artificial para que ela converse com o tom de voz exato da sua marca.' },
            { time: 10, view: 'ai', cursor: { x: 45, y: 40 }, action: 'type', spotlight: { x: 260, y: 110, w: 580, h: 220, tip: 'Instruções da IA (Prompt Base)' }, caption: 'Digite as instruções de atendimento e regras da sua empresa.', narration: 'Escreva suas regras de atendimento, formas de pagamento e orientações sobre produtos.' }
          ]
        },
        {
          id: 'mod5_aula4',
          title: 'Modo de homologação e teste seguro da IA',
          duration: 220, // 03:40
          durationStr: '03:40',
          synopsis: 'Como ativar o Modo de Homologação para que a IA responda apenas ao seu número de teste antes de liberar ao público.',
          steps: [
            'Acesse "Atendimento & Inbox" ou "WhatsApp".',
            'Localize o card "Modo de Teste da IA (Homologação)".',
            'Clique no botão para "Ligar".',
            'Insira o seu número pessoal de celular com DDD para teste.',
            'Clique em "Salvar números".',
            'Envie mensagens de teste do seu celular para validar as respostas com 100% de segurança.'
          ],
          tip: 'O Modo de Teste garante que nenhum cliente real receba mensagens automáticas enquanto você estiver ajustando o prompt.',
          scenes: [
            { time: 0, view: 'attendance', cursor: { x: 60, y: 25 }, action: 'move', spotlight: { x: 500, y: 90, w: 320, h: 220, tip: 'Card Modo de Teste' }, caption: 'Teste a IA com segurança total usando o Modo de Homologação.', narration: 'Com o Modo de Teste ligado, a IA responde exclusivamente para os números autorizados por você.' },
            { time: 10, view: 'attendance', cursor: { x: 62, y: 35 }, action: 'click', spotlight: { x: 520, y: 150, w: 80, h: 32, tip: 'Ligar Modo de Teste' }, caption: 'Ligue o modo e digite seu número pessoal com DDD.', narration: 'Ligue a chave e informe seu WhatsApp para testar todas as respostas antes de liberar para o público.' }
          ]
        },
        {
          id: 'mod5_aula5',
          title: 'Inbox e atendimento humano',
          duration: 205, // 03:25
          durationStr: '03:25',
          synopsis: 'Como acompanhar conversas em tempo real, intervir manualmente e pausar a IA quando um humano assumir.',
          steps: [
            'Acesse "Atendimento & Inbox".',
            'Veja a lista de conversas ativas no WhatsApp.',
            'Clique na conversa para ler as mensagens trocadas entre o cliente e a IA.',
            'Para assumir o atendimento, digite no campo de resposta e clique no botão de pausar IA.',
            'Envie áudios, textos e confirme pedidos diretamente pela plataforma.'
          ],
          tip: 'Sempre que enviar uma mensagem manual para o cliente, a IA é silenciada temporariamente para não sobrepor suas respostas.',
          scenes: [
            { time: 0, view: 'attendance', cursor: { x: 30, y: 30 }, action: 'move', caption: 'Assuma conversas em tempo real sempre que desejar.', narration: 'O Inbox unificado permite que seus operadores humanos intervenham na conversa a qualquer instante.' }
          ]
        }
      ]
    },
    {
      id: 'mod6',
      num: 6,
      title: 'Módulo 6 — Dúvidas e boas práticas',
      desc: 'Soluções para problemas comuns, prevenção de bloqueios no WhatsApp e rotinas de backup.',
      icon: '<circle cx="12" cy="12" r="10"/><path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3"/><line x1="12" y1="17" x2="12.01" y2="17"/>',
      lessons: [
        {
          id: 'mod6_aula1',
          title: 'Dúvidas frequentes da operação',
          duration: 210, // 03:30
          durationStr: '03:30',
          synopsis: 'Respostas para as dúvidas mais comuns: o que fazer se a internet oscilar, como reconectar instâncias e recuperar pedidos.',
          steps: [
            'Se o WhatsApp desconectar: acesse /app/whatsapp e clique em reconectar.',
            'Se a página não atualizar: pressione Ctrl + F5 no teclado para limpar o cache.',
            'Se precisar de suporte adicional: use o canal de apoio oficial do M2K Nexus.'
          ],
          tip: 'Mantenha o atalho Ctrl+F5 em mente para atualizar a interface caso ocorra alguma oscilação de rede.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 50, y: 30 }, action: 'move', caption: 'Soluções rápidas para as dúvidas mais comuns do dia a dia.', narration: 'Aqui você encontra respostas diretas para resolver qualquer dúvida operacional em segundos.' }
          ]
        },
        {
          id: 'mod6_aula2',
          title: 'Boas práticas no WhatsApp e prevenção de bloqueios',
          duration: 225, // 03:45
          durationStr: '03:45',
          synopsis: 'Como manter seu número de WhatsApp seguro e aquecido, respeitando as políticas do WhatsApp e evitando bloqueios.',
          steps: [
            'Nunca dispare mensagens em massa para números desconhecidos ou sem consentimento prévio.',
            'Aqueça novos números gradualmente nas primeiras semanas.',
            'Utilize linguagem amigável e ofereça opção clara de sair da lista de mensagens.',
            'Mantenha o perfil comercial do WhatsApp completo com foto, bio e endereço.'
          ],
          tip: 'Envie mensagens preferencialmente para clientes que já interagiram com sua empresa ou fizeram pedidos.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 50, y: 40 }, action: 'move', caption: 'Proteja seu número de WhatsApp com boas práticas de envio.', narration: 'Siga estas práticas essenciais para garantir que seu número de WhatsApp tenha máxima reputação e segurança.' }
          ]
        },
        {
          id: 'mod6_aula3',
          title: 'Boas práticas de segurança, backups e encerramento',
          duration: 195, // 03:15
          durationStr: '03:15',
          synopsis: 'Como utilizar os scripts de inicialização, encerramento seguro e manter backups diários da sua operação.',
          steps: [
            'Para abrir o sistema no início do dia: execute "M2K NEXUS - MEU CRM.bat" na área de trabalho.',
            'Para encerrar no fim do dia: execute "M2K NEXUS - ENCERRAR MEU CRM.bat".',
            'O banco de dados PostgreSQL preserva todos os dados nos volumes dedicados com total segurança.'
          ],
          tip: 'Sempre encerre o sistema pelo ícone oficial na Área de Trabalho para que todos os arquivos sejam salvos de forma limpa.',
          scenes: [
            { time: 0, view: 'dashboard', cursor: { x: 50, y: 40 }, action: 'move', caption: 'Aprenda a inicializar, encerrar e manter seus dados 100% seguros.', narration: 'Utilize os atalhos oficiais na Área de Trabalho para iniciar e encerrar o M2K Nexus com segurança total dos seus dados.' }
          ]
        }
      ]
    }
  ];

  // --------------------------------------------------------------------------
  // 2. GERENCIADOR DE PROGRESSO & PERSISTÊNCIA MULTI-TENANT
  // --------------------------------------------------------------------------
  const ProgressManager = {
    cache: {
      completedLessonIds: [],
      lastLessonId: null,
      lastWatchedAtUtc: null
    },

    getStorageKey() {
      const tenantId = (window.AuthStore?.activeTenant?.id) || 'global';
      const userId = (window.AuthStore?.user?.id) || (window.AuthStore?.user?.email) || 'user';
      return `m2k_academia_progress_${tenantId}_${userId}`;
    },

    async load() {
      // 1. Tenta carregar do localStorage imediatamente (resposta síncrona instantânea)
      try {
        const raw = localStorage.getItem(this.getStorageKey());
        if (raw) {
          const parsed = JSON.parse(raw);
          if (Array.isArray(parsed.completedLessonIds)) {
            this.cache = parsed;
          }
        }
      } catch (_) {}

      // 2. Sincroniza com o backend seguro do M2K Nexus
      try {
        const token = window.AuthStore?.token;
        if (token) {
          const res = await fetch('/api/crm/academia/progress', {
            headers: {
              'Authorization': `Bearer ${token}`,
              'Content-Type': 'application/json'
            }
          });
          if (res.ok) {
            const data = await res.json();
            if (Array.isArray(data.completedLessonIds)) {
              this.cache = data;
              localStorage.setItem(this.getStorageKey(), JSON.stringify(data));
            }
          }
        }
      } catch (_) {}

      return this.cache;
    },

    async save() {
      localStorage.setItem(this.getStorageKey(), JSON.stringify(this.cache));

      // Sincroniza com a API em segundo plano
      try {
        const token = window.AuthStore?.token;
        if (token) {
          await fetch('/api/crm/academia/progress', {
            method: 'POST',
            headers: {
              'Authorization': `Bearer ${token}`,
              'Content-Type': 'application/json'
            },
            body: JSON.stringify(this.cache)
          });
        }
      } catch (_) {}
    },

    isCompleted(lessonId) {
      return this.cache.completedLessonIds.includes(lessonId);
    },

    async toggleCompleted(lessonId) {
      const idx = this.cache.completedLessonIds.indexOf(lessonId);
      if (idx >= 0) {
        this.cache.completedLessonIds.splice(idx, 1);
      } else {
        this.cache.completedLessonIds.push(lessonId);
      }
      this.cache.lastLessonId = lessonId;
      this.cache.lastWatchedAtUtc = new Date().toISOString();
      await this.save();
      return this.isCompleted(lessonId);
    },

    setLastWatched(lessonId) {
      this.cache.lastLessonId = lessonId;
      this.cache.lastWatchedAtUtc = new Date().toISOString();
      this.save();
    },

    getStats() {
      const allLessons = MODULES_DATA.flatMap(m => m.lessons);
      const total = allLessons.length;
      const completed = allLessons.filter(l => this.isCompleted(l.id)).length;
      const pct = total > 0 ? Math.round((completed / total) * 100) : 0;
      return { total, completed, pct, allLessons };
    }
  };

  // --------------------------------------------------------------------------
  // 3. AUDIOVISUAL SIMULATION & VIDEO PLAYER ENGINE
  // --------------------------------------------------------------------------
  const PlayerEngine = {
    currentLesson: null,
    isPlaying: false,
    currentTime: 0,
    duration: 180,
    playbackRate: 1.0,
    captionsEnabled: true,
    voiceEnabled: true,
    timerInterval: null,
    speechSynth: window.speechSynthesis,
    currentUtterance: null,
    voices: [],

    initSpeech() {
      if (!this.speechSynth) return;
      const loadVoices = () => {
        this.voices = this.speechSynth.getVoices().filter(v => v.lang.startsWith('pt'));
      };
      loadVoices();
      if (this.speechSynth.onvoiceschanged !== undefined) {
        this.speechSynth.onvoiceschanged = loadVoices;
      }
    },

    speak(text) {
      if (!this.voiceEnabled || !this.speechSynth || !text) return;
      this.speechSynth.cancel();
      const utt = new SpeechSynthesisUtterance(text);
      utt.lang = 'pt-BR';
      utt.rate = this.playbackRate;
      if (this.voices.length > 0) {
        // Prefere vozes neurais brasileiras se existirem
        const ptBr = this.voices.find(v => v.lang === 'pt-BR' && (v.name.includes('Google') || v.name.includes('Natural') || v.name.includes('Luciana') || v.name.includes('Daniel')));
        utt.voice = ptBr || this.voices[0];
      }
      this.currentUtterance = utt;
      this.speechSynth.speak(utt);
    },

    stopSpeech() {
      if (this.speechSynth) this.speechSynth.cancel();
    },

    mount(container, lesson) {
      this.currentLesson = lesson;
      this.currentTime = 0;
      this.duration = lesson.duration || 180;
      this.isPlaying = false;
      this.stopSpeech();
      this.initSpeech();

      // Marca como última aula assistida
      ProgressManager.setLastWatched(lesson.id);

      container.innerHTML = `
        <div class="academia-player-box" id="academiaPlayerBox">
          <!-- Viewport do Simulador em Tela Real do M2K Nexus -->
          <div class="academia-sim-stage" id="simStage">
            <div class="academia-sim-window-bar">
              <div class="academia-sim-dots">
                <span class="academia-sim-dot red"></span>
                <span class="academia-sim-dot yellow"></span>
                <span class="academia-sim-dot green"></span>
              </div>
              <span class="academia-sim-title">M2K Nexus — Workspace Oficial [Produção Segura]</span>
              <span>1080p 60fps</span>
            </div>

            <div class="academia-sim-viewport" id="simViewport">
              <!-- Render Dinâmico da Tela Real do M2K Nexus -->
              <div id="simScreenContent" style="width:100%; height:100%; position:relative;"></div>

              <!-- Spotlight / Destaque de Clique -->
              <div class="academia-spotlight" id="simSpotlight" style="display:none;">
                <span class="academia-spotlight-tip" id="simSpotlightTip">Clique Aqui</span>
              </div>

              <!-- Cursor Virtual do Mouse -->
              <div class="academia-sim-cursor" id="simCursor">
                <svg viewBox="0 0 24 24"><path d="M3 3l7 18 3-7 7-3L3 3z"/></svg>
              </div>

              <!-- Closed Captions (Legendas em PT-BR) -->
              <div class="academia-player-captions" id="simCaptions" style="display:${this.captionsEnabled ? 'block' : 'none'};">
                Iniciando aula...
              </div>
            </div>
          </div>

          <!-- Barra de Controles Inferior -->
          <div class="academia-player-controls">
            <button type="button" class="academia-ctrl-btn" id="playerPlayBtn" title="Play/Pause (Espaço)">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="currentColor"><polygon points="5 3 19 12 5 21 5 3"/></svg>
            </button>

            <span class="academia-time-display" id="playerTime">00:00 / ${lesson.durationStr}</span>

            <div class="academia-timeline" id="playerTimeline" title="Clique para avançar ou retroceder">
              <div class="academia-timeline-bar" id="playerTimelineBar"></div>
            </div>

            <button type="button" class="academia-ctrl-btn" id="playerSpeedBtn" title="Velocidade de reprodução">
              1x
            </button>

            <button type="button" class="academia-ctrl-btn ${this.captionsEnabled ? 'active' : ''}" id="playerCcBtn" title="Ativar/Desativar Legendas (CC)">
              CC
            </button>

            <button type="button" class="academia-ctrl-btn ${this.voiceEnabled ? 'active' : ''}" id="playerVoiceBtn" title="Ligar/Desligar Narração em Áudio">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M19.07 4.93a10 10 0 0 1 0 14.14M15.54 8.46a5 5 0 0 1 0 7.07"/></svg>
            </button>

            <button type="button" class="academia-ctrl-btn" id="playerFullscreenBtn" title="Tela Cheia">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M8 3H5a2 2 0 0 0-2 2v3m18 0V5a2 2 0 0 0-2-2h-3m0 18h3a2 2 0 0 0 2-2v-3M3 16v3a2 2 0 0 0 2 2h3"/></svg>
            </button>
          </div>
        </div>
      `;

      this.bindEvents(container);
      this.renderSceneAt(0);
    },

    bindEvents(container) {
      const playBtn = container.querySelector('#playerPlayBtn');
      const timeline = container.querySelector('#playerTimeline');
      const speedBtn = container.querySelector('#playerSpeedBtn');
      const ccBtn = container.querySelector('#playerCcBtn');
      const voiceBtn = container.querySelector('#playerVoiceBtn');
      const fsBtn = container.querySelector('#playerFullscreenBtn');
      const playerBox = container.querySelector('#academiaPlayerBox');

      playBtn?.addEventListener('click', () => this.togglePlay());
      
      timeline?.addEventListener('click', (e) => {
        const rect = timeline.getBoundingClientRect();
        const clickRatio = Math.max(0, Math.min(1, (e.clientX - rect.left) / rect.width));
        this.seek(clickRatio * this.duration);
      });

      speedBtn?.addEventListener('click', () => {
        if (this.playbackRate === 1.0) this.playbackRate = 1.25;
        else if (this.playbackRate === 1.25) this.playbackRate = 1.5;
        else if (this.playbackRate === 1.5) this.playbackRate = 2.0;
        else this.playbackRate = 1.0;
        speedBtn.textContent = `${this.playbackRate}x`;
      });

      ccBtn?.addEventListener('click', () => {
        this.captionsEnabled = !this.captionsEnabled;
        ccBtn.classList.toggle('active', this.captionsEnabled);
        const captions = container.querySelector('#simCaptions');
        if (captions) captions.style.display = this.captionsEnabled ? 'block' : 'none';
      });

      voiceBtn?.addEventListener('click', () => {
        this.voiceEnabled = !this.voiceEnabled;
        voiceBtn.classList.toggle('active', this.voiceEnabled);
        if (!this.voiceEnabled) this.stopSpeech();
        else {
          const currentScene = this.getSceneForTime(this.currentTime);
          if (currentScene?.narration) this.speak(currentScene.narration);
        }
      });

      fsBtn?.addEventListener('click', () => {
        if (!document.fullscreenElement) {
          playerBox?.requestFullscreen?.();
        } else {
          document.exitFullscreen?.();
        }
      });
    },

    togglePlay() {
      if (this.isPlaying) this.pause();
      else this.play();
    },

    play() {
      if (this.isPlaying) return;
      this.isPlaying = true;
      const playBtn = document.querySelector('#playerPlayBtn');
      if (playBtn) playBtn.innerHTML = '<svg width="20" height="20" viewBox="0 0 24 24" fill="currentColor"><rect x="6" y="4" width="4" height="16"/><rect x="14" y="4" width="4" height="16"/></svg>';

      const stepMs = 250;
      this.timerInterval = setInterval(() => {
        this.currentTime += (stepMs / 1000) * this.playbackRate;
        if (this.currentTime >= this.duration) {
          this.currentTime = this.duration;
          this.pause();
          this.onLessonFinished();
        }
        this.updateTimeDisplay();
        this.renderSceneAt(this.currentTime);
      }, stepMs);

      // Inicia narração do ponto atual
      const scene = this.getSceneForTime(this.currentTime);
      if (scene?.narration) this.speak(scene.narration);
    },

    pause() {
      this.isPlaying = false;
      if (this.timerInterval) {
        clearInterval(this.timerInterval);
        this.timerInterval = null;
      }
      const playBtn = document.querySelector('#playerPlayBtn');
      if (playBtn) playBtn.innerHTML = '<svg width="20" height="20" viewBox="0 0 24 24" fill="currentColor"><polygon points="5 3 19 12 5 21 5 3"/></svg>';
      this.stopSpeech();
    },

    seek(seconds) {
      this.currentTime = Math.max(0, Math.min(seconds, this.duration));
      this.updateTimeDisplay();
      this.renderSceneAt(this.currentTime);
      if (this.isPlaying) {
        const scene = this.getSceneForTime(this.currentTime);
        if (scene?.narration) this.speak(scene.narration);
      }
    },

    updateTimeDisplay() {
      const curStr = this.formatTime(this.currentTime);
      const durStr = this.formatTime(this.duration);
      const timeEl = document.querySelector('#playerTime');
      const barEl = document.querySelector('#playerTimelineBar');
      if (timeEl) timeEl.textContent = `${curStr} / ${durStr}`;
      if (barEl) {
        const pct = (this.currentTime / this.duration) * 100;
        barEl.style.width = `${pct}%`;
      }
    },

    formatTime(sec) {
      const m = Math.floor(sec / 60);
      const s = Math.floor(sec % 60);
      return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
    },

    getSceneForTime(sec) {
      if (!this.currentLesson?.scenes?.length) return null;
      const sorted = [...this.currentLesson.scenes].sort((a, b) => a.time - b.time);
      let match = sorted[0];
      for (const scene of sorted) {
        if (sec >= scene.time) match = scene;
        else break;
      }
      return match;
    },

    lastRenderedScene: null,

    renderSceneAt(sec) {
      const scene = this.getSceneForTime(sec);
      if (!scene) return;

      const cursor = document.querySelector('#simCursor');
      const spotlight = document.querySelector('#simSpotlight');
      const spotlightTip = document.querySelector('#simSpotlightTip');
      const captions = document.querySelector('#simCaptions');
      const screenContent = document.querySelector('#simScreenContent');

      // Atualiza Legendas
      if (captions && scene.caption) {
        captions.textContent = scene.caption;
      }

      // Se mudou de cena ou de view, renderiza o mockup da tela real
      if (this.lastRenderedScene !== scene) {
        this.lastRenderedScene = scene;
        if (screenContent) {
          screenContent.innerHTML = this.getMockupHtml(scene.view, scene);
        }
        if (this.isPlaying && scene.narration) {
          this.speak(scene.narration);
        }
      }

      // Atualiza Posição do Cursor
      if (cursor && scene.cursor) {
        cursor.style.transform = `translate(${scene.cursor.x * 7.5}px, ${scene.cursor.y * 3.8}px)`;
        if (scene.action === 'click') {
          this.spawnRipple(scene.cursor.x * 7.5, scene.cursor.y * 3.8);
        }
      }

      // Atualiza Spotlight
      if (spotlight && scene.spotlight) {
        spotlight.style.display = 'block';
        spotlight.style.left = `${scene.spotlight.x}px`;
        spotlight.style.top = `${scene.spotlight.y}px`;
        spotlight.style.width = `${scene.spotlight.w}px`;
        spotlight.style.height = `${scene.spotlight.h}px`;
        if (spotlightTip) spotlightTip.textContent = scene.spotlight.tip || 'Clique Aqui';
      } else if (spotlight) {
        spotlight.style.display = 'none';
      }
    },

    spawnRipple(x, y) {
      const viewport = document.querySelector('#simViewport');
      if (!viewport) return;
      const rip = document.createElement('div');
      rip.className = 'academia-sim-ripple';
      rip.style.left = `${x}px`;
      rip.style.top = `${y}px`;
      viewport.appendChild(rip);
      setTimeout(() => rip.remove(), 450);
    },

    onLessonFinished() {
      if (this.currentLesson) {
        ProgressManager.toggleCompleted(this.currentLesson.id);
        const toggleBtn = document.querySelector('#roomToggleDoneBtn');
        if (toggleBtn) {
          toggleBtn.className = 'academia-toggle-done-btn is-completed';
          toggleBtn.innerHTML = '✔ Aula Concluída';
        }
        // Dispara som suave ou notificação
      }
    },

    // ------------------------------------------------------------------------
    // GERADOR DE MOCKUPS DE TELA REAL DO M2K NEXUS DENTRO DO SIMULADOR
    // ------------------------------------------------------------------------
    getMockupHtml(viewName, scene) {
      // Mockup realista com barra lateral, header e área de conteúdo fiel ao M2K Nexus
      const sidebarHtml = `
        <div style="width: 200px; height: 100%; background: #121721; border-right: 1px solid rgba(255,255,255,0.07); display: flex; flex-direction: column; padding: 12px; gap: 8px; flex-shrink: 0;">
          <div style="display:flex; align-items:center; gap:8px; margin-bottom: 12px; padding: 4px;">
            <div style="width:24px; height:24px; border-radius:6px; background:#10B981; display:flex; align-items:center; justify-content:center; color:#fff; font-size:11px; font-weight:800;">N</div>
            <span style="font-size:12px; font-weight:800; color:#fff; letter-spacing:0.04em;">NEXUS CRM</span>
          </div>
          <div style="font-size:9px; font-weight:700; color:#10B981; text-transform:uppercase; margin-top:4px;">⚡ Operação ao Vivo</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName === 'orders' ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName === 'orders' ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">📦 Pedidos ao Vivo</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName === 'agenda' ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName === 'agenda' ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">📅 Agenda ao Vivo</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName === 'cash' ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName === 'cash' ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">💵 Caixa Diário</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName.includes('whatsapp') ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName.includes('whatsapp') ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">💬 WhatsApp</div>
          <div style="font-size:9px; font-weight:700; color:#10B981; text-transform:uppercase; margin-top:8px;">🛍️ Catálogo & Vendas</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName === 'products' ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName === 'products' ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">🏷️ Vitrine & Catálogo</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName.includes('lead') ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName.includes('lead') ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">👥 Clientes</div>
          <div style="padding:6px 10px; border-radius:6px; background:${viewName === 'pipeline' ? 'rgba(16,185,129,0.2)' : 'transparent'}; color:${viewName === 'pipeline' ? '#34D399' : '#94A3B8'}; font-size:11px; font-weight:600;">📊 Funil Comercial</div>
        </div>
      `;

      const topbarHtml = `
        <div style="height: 40px; background: #121721; border-bottom: 1px solid rgba(255,255,255,0.07); display:flex; align-items:center; justify-content:space-between; padding: 0 16px;">
          <span style="font-size:12px; font-weight:700; color:#F1F5F9;">M2K Nexus Operacional</span>
          <div style="display:flex; align-items:center; gap:8px;">
            <span style="padding:4px 8px; border-radius:9999px; background:rgba(16,185,129,0.15); color:#34D399; font-size:10px; font-weight:700;">● Online</span>
            <div style="width:22px; height:22px; border-radius:50%; background:#1E293B; border:1px solid #10B981; display:flex; align-items:center; justify-content:center; font-size:10px; color:#fff;">OP</div>
          </div>
        </div>
      `;

      let mainBodyHtml = '';

      if (viewName === 'dashboard') {
        mainBodyHtml = `
          <div style="padding: 16px; display:flex; flex-direction:column; gap:14px;">
            <div style="display:grid; grid-template-columns: repeat(3, 1fr); gap:12px;">
              <div style="background:#18202F; padding:12px; border-radius:8px; border:1px solid rgba(255,255,255,0.06);">
                <div style="font-size:10px; color:#94A3B8;">Vendas Hoje</div>
                <div style="font-size:18px; font-weight:700; color:#34D399;">R$ 2.450,00</div>
              </div>
              <div style="background:#18202F; padding:12px; border-radius:8px; border:1px solid rgba(255,255,255,0.06);">
                <div style="font-size:10px; color:#94A3B8;">Pedidos ao Vivo</div>
                <div style="font-size:18px; font-weight:700; color:#F1F5F9;">18 pedidos</div>
              </div>
              <div style="background:#18202F; padding:12px; border-radius:8px; border:1px solid rgba(255,255,255,0.06);">
                <div style="font-size:10px; color:#94A3B8;">WhatsApp IA</div>
                <div style="font-size:18px; font-weight:700; color:#10B981;">Conectado</div>
              </div>
            </div>
            <div style="background:#18202F; border-radius:8px; padding:14px; border:1px solid rgba(255,255,255,0.06); display:flex; flex-direction:column; gap:8px;">
              <span style="font-size:12px; font-weight:700; color:#F1F5F9;">Últimos Pedidos e Atendimentos</span>
              <div style="font-size:11px; color:#94A3B8; padding:6px 0; border-bottom:1px solid rgba(255,255,255,0.04); display:flex; justify-content:space-between;">
                <span>#1042 — Dra. Camila Souza (Delivery)</span>
                <span style="color:#34D399; font-weight:600;">R$ 145,00 • Em Preparação</span>
              </div>
              <div style="font-size:11px; color:#94A3B8; padding:6px 0; border-bottom:1px solid rgba(255,255,255,0.04); display:flex; justify-content:space-between;">
                <span>#1041 — Marcos Oliveira (Balcão)</span>
                <span style="color:#10B981; font-weight:600;">R$ 89,00 • Concluído</span>
              </div>
            </div>
          </div>
        `;
      } else if (viewName === 'leads' || viewName === 'lead_form') {
        mainBodyHtml = `
          <div style="padding: 16px; display:flex; flex-direction:column; gap:12px; position:relative;">
            <div style="display:flex; justify-content:space-between; align-items:center;">
              <span style="font-size:14px; font-weight:700; color:#F1F5F9;">Clientes Cadastrados</span>
              <button style="padding:6px 14px; border-radius:6px; background:#10B981; color:#064E3B; border:none; font-size:11px; font-weight:800;">+ Novo Cliente</button>
            </div>
            <div style="background:#18202F; border-radius:8px; border:1px solid rgba(255,255,255,0.06); overflow:hidden;">
              <div style="background:rgba(255,255,255,0.03); padding:8px 12px; display:flex; font-size:10px; color:#64748B; font-weight:700;">
                <span style="flex:2;">NOME DO CLIENTE</span>
                <span style="flex:2;">WHATSAPP</span>
                <span style="flex:1;">STATUS</span>
                <span style="flex:1;">AÇÕES</span>
              </div>
              <div style="padding:10px 12px; display:flex; font-size:11px; color:#E2E8F0; border-bottom:1px solid rgba(255,255,255,0.04); align-items:center;">
                <span style="flex:2; font-weight:600;">Renata Alcantara</span>
                <span style="flex:2; color:#94A3B8;">(11) 98765-4321</span>
                <span style="flex:1;"><span style="background:rgba(16,185,129,0.15); color:#34D399; padding:2px 8px; border-radius:4px; font-size:9px; font-weight:700;">Ativo</span></span>
                <span style="flex:1; color:#10B981; font-weight:700; cursor:pointer;">Abrir WhatsApp</span>
              </div>
              <div style="padding:10px 12px; display:flex; font-size:11px; color:#E2E8F0; align-items:center;">
                <span style="flex:2; font-weight:600;">Carlos Eduardo Lima</span>
                <span style="flex:2; color:#94A3B8;">(11) 97654-3210</span>
                <span style="flex:1;"><span style="background:rgba(16,185,129,0.15); color:#34D399; padding:2px 8px; border-radius:4px; font-size:9px; font-weight:700;">VIP</span></span>
                <span style="flex:1; color:#10B981; font-weight:700; cursor:pointer;">Abrir WhatsApp</span>
              </div>
            </div>

            ${viewName === 'lead_form' ? `
              <div style="position:absolute; top:0; right:0; width:340px; height:100%; background:#121721; border-left:1px solid rgba(16,185,129,0.4); padding:16px; display:flex; flex-direction:column; gap:10px; box-shadow:-10px 0 30px rgba(0,0,0,0.7);">
                <div style="font-size:13px; font-weight:700; color:#34D399;">Novo Cadastro de Cliente</div>
                <input style="background:#0F141D; border:1px solid #10B981; padding:8px; border-radius:6px; color:#fff; font-size:11px;" value="Ana Carolina Silveira" />
                <input style="background:#0F141D; border:1px solid rgba(255,255,255,0.1); padding:8px; border-radius:6px; color:#fff; font-size:11px;" value="(11) 99123-4567" />
                <button style="padding:8px; border-radius:6px; background:#10B981; color:#064E3B; border:none; font-weight:800; font-size:11px; margin-top:auto;">Salvar Cliente</button>
              </div>
            ` : ''}
          </div>
        `;
      } else if (viewName === 'orders') {
        mainBodyHtml = `
          <div style="padding: 16px; display:flex; flex-direction:column; gap:12px; height:100%;">
            <div style="display:flex; justify-content:space-between; align-items:center;">
              <span style="font-size:14px; font-weight:700; color:#F1F5F9;">Kanban de Pedidos ao Vivo</span>
              <span style="font-size:11px; color:#34D399; font-weight:600;">● Atualizando em tempo real</span>
            </div>
            <div style="display:grid; grid-template-columns: repeat(4, 1fr); gap:10px; flex:1;">
              <div style="background:#18202F; border-radius:8px; padding:10px; border:1px solid rgba(255,255,255,0.06); display:flex; flex-direction:column; gap:8px;">
                <span style="font-size:10px; font-weight:700; color:#94A3B8;">RECEBIDOS (2)</span>
                <div style="background:#0F141D; padding:8px; border-radius:6px; border:1px solid rgba(16,185,129,0.3); font-size:11px;">
                  <div style="font-weight:700; color:#fff;">#1043 — Lucas Prado</div>
                  <div style="color:#94A3B8; font-size:10px;">1x Combo Premium • R$ 98</div>
                </div>
              </div>
              <div style="background:#18202F; border-radius:8px; padding:10px; border:1px solid rgba(255,255,255,0.06); display:flex; flex-direction:column; gap:8px;">
                <span style="font-size:10px; font-weight:700; color:#F59E0B;">EM PREPARAÇÃO (1)</span>
                <div style="background:#0F141D; padding:8px; border-radius:6px; border:1px solid rgba(245,158,11,0.3); font-size:11px;">
                  <div style="font-weight:700; color:#fff;">#1042 — Camila Souza</div>
                  <div style="color:#94A3B8; font-size:10px;">2x Pedido Especial • R$ 145</div>
                </div>
              </div>
              <div style="background:#18202F; border-radius:8px; padding:10px; border:1px solid rgba(255,255,255,0.06); display:flex; flex-direction:column; gap:8px;">
                <span style="font-size:10px; font-weight:700; color:#3B82F6;">DESPACHADO (3)</span>
                <div style="background:#0F141D; padding:8px; border-radius:6px; font-size:11px; color:#94A3B8;">3 em rota de entrega</div>
              </div>
              <div style="background:#18202F; border-radius:8px; padding:10px; border:1px solid rgba(255,255,255,0.06); display:flex; flex-direction:column; gap:8px;">
                <span style="font-size:10px; font-weight:700; color:#10B981;">CONCLUÍDOS (14)</span>
                <div style="background:#0F141D; padding:8px; border-radius:6px; font-size:11px; color:#10B981;">14 finalizados hoje</div>
              </div>
            </div>
          </div>
        `;
      } else if (viewName.includes('whatsapp')) {
        mainBodyHtml = `
          <div style="padding: 24px; display:flex; flex-direction:column; align-items:center; justify-content:center; gap:16px; height:100%;">
            <div style="font-size:15px; font-weight:700; color:#F1F5F9;">Conectar WhatsApp da sua Empresa</div>
            <div style="width:160px; height:160px; background:#fff; border-radius:10px; padding:10px; display:flex; align-items:center; justify-content:center; box-shadow:0 0 20px rgba(16,185,129,0.4);">
              <div style="width:100%; height:100%; background:repeating-linear-gradient(45deg, #000, #000 8px, #fff 8px, #fff 16px); border-radius:4px;"></div>
            </div>
            <div style="font-size:12px; color:#94A3B8; text-align:center;">Abra o WhatsApp no celular > Aparelhos Conectados > Conectar um Aparelho</div>
            <span style="padding:6px 14px; border-radius:9999px; background:rgba(16,185,129,0.15); color:#34D399; font-size:11px; font-weight:700;">Aguardando leitura do QR Code...</span>
          </div>
        `;
      } else {
        mainBodyHtml = `
          <div style="padding: 20px; display:flex; flex-direction:column; gap:12px;">
            <div style="font-size:14px; font-weight:700; color:#F1F5F9;">M2K Nexus — Visão Operacional</div>
            <div style="background:#18202F; border-radius:8px; padding:16px; border:1px solid rgba(255,255,255,0.06); color:#94A3B8; font-size:12px;">
              Interface em tempo real com dados sincronizados e isolamento seguro por Tenant.
            </div>
          </div>
        `;
      }

      return `
        <div style="display:flex; width:100%; height:100%; overflow:hidden;">
          ${sidebarHtml}
          <div style="flex:1; display:flex; flex-direction:column; overflow:hidden;">
            ${topbarHtml}
            <div style="flex:1; overflow-y:auto; background:#0B0E14;">
              ${mainBodyHtml}
            </div>
          </div>
        </div>
      `;
    }
  };

  // --------------------------------------------------------------------------
  // 4. INTERFACE DA ACADEMIA (HOME & LESSON ROOM VIEWS)
  // --------------------------------------------------------------------------
  const Academia = {
    activeModuleId: 'all',
    searchQuery: '',
    statusFilter: 'all',

    async init() {
      await ProgressManager.load();
    },

    render(container, subRoute = '') {
      this.init();

      // Roteamento interno da academia: se passar ID de aula, abre a sala da aula
      if (subRoute && subRoute.startsWith('aula/')) {
        const lessonId = subRoute.replace('aula/', '').trim();
        this.renderLesson(container, lessonId);
      } else if (subRoute && subRoute !== '') {
        this.renderLesson(container, subRoute);
      } else {
        this.renderHome(container);
      }
    },

    renderHome(container) {
      PlayerEngine.pause();
      const stats = ProgressManager.getStats();

      // Última aula assistida para o botão de retomar
      const lastId = ProgressManager.cache.lastLessonId || stats.allLessons[0]?.id;
      const lastLesson = stats.allLessons.find(l => l.id === lastId) || stats.allLessons[0];

      container.innerHTML = `
        <div class="academia-container">
          <!-- Banner Hero de Boas-Vindas -->
          <div class="academia-hero">
            <div class="academia-hero-layout">
              <div class="academia-hero-content">
                <div class="academia-badge-lead">
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"/></svg>
                  Escola Oficial M2K Nexus
                </div>
                <h1 class="academia-hero-title">
                  Academia <span>M2K Nexus</span>
                </h1>
                <p class="academia-hero-desc">
                  Aprenda a operar todas as funcionalidades da sua plataforma com vídeos didáticos, demonstrações na tela real, narração em português e instruções passo a passo.
                </p>
              </div>

              <!-- Card de Progresso do Aluno -->
              <div class="academia-progress-card">
                <div class="academia-prog-head">
                  <span class="academia-prog-label">Seu Progresso</span>
                  <span class="academia-prog-value">${stats.pct}%</span>
                </div>
                <div class="academia-prog-track">
                  <div class="academia-prog-bar" style="width: ${stats.pct}%;"></div>
                </div>
                <div class="academia-prog-sub">
                  <span>${stats.completed} de ${stats.total} aulas concluídas</span>
                  <span>${stats.pct === 100 ? '🎉 Concluído' : 'Em andamento'}</span>
                </div>
                ${lastLesson ? `
                  <a href="/app/academia/${lastLesson.id}" data-link class="academia-resume-btn" id="resumeLastBtn">
                    ▶ Continuar: ${this.escape(lastLesson.title.slice(0, 24))}...
                  </a>
                ` : ''}
              </div>
            </div>
          </div>

          <!-- Barra de Controles, Busca e Abas dos Módulos -->
          <div class="academia-controls">
            <div class="academia-toolbar">
              <div class="academia-search-box">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
                <input type="text" id="academiaSearchInput" placeholder="Buscar por tema (ex.: clientes, caixa, whatsapp, ia)..." value="${this.escape(this.searchQuery)}" />
              </div>

              <div class="academia-filter-group">
                <button type="button" class="academia-filter-chip ${this.statusFilter === 'all' ? 'active' : ''}" data-filter="all">Todas</button>
                <button type="button" class="academia-filter-chip ${this.statusFilter === 'pending' ? 'active' : ''}" data-filter="pending">Pendentes</button>
                <button type="button" class="academia-filter-chip ${this.statusFilter === 'completed' ? 'active' : ''}" data-filter="completed">Concluídas</button>
              </div>
            </div>

            <!-- Abas dos Módulos -->
            <div class="academia-module-tabs">
              <button type="button" class="academia-mod-tab ${this.activeModuleId === 'all' ? 'active' : ''}" data-mod="all">
                Todos os Módulos
                <span class="academia-mod-tab-badge">${stats.total}</span>
              </button>
              ${MODULES_DATA.map(mod => {
                const modTotal = mod.lessons.length;
                const modDone = mod.lessons.filter(l => ProgressManager.isCompleted(l.id)).length;
                return `
                  <button type="button" class="academia-mod-tab ${this.activeModuleId === mod.id ? 'active' : ''}" data-mod="${mod.id}">
                    ${this.escape(mod.title.split('—')[1] || mod.title)}
                    <span class="academia-mod-tab-badge">${modDone}/${modTotal}</span>
                  </button>
                `;
              }).join('')}
            </div>
          </div>

          <!-- Grade de Módulos e Cards de Aulas -->
          <div id="academiaGridContainer">
            ${this.renderModulesGrid()}
          </div>
        </div>
      `;

      this.bindHomeEvents(container);
    },

    bindHomeEvents(container) {
      // Input de Busca
      const searchInput = container.querySelector('#academiaSearchInput');
      searchInput?.addEventListener('input', (e) => {
        this.searchQuery = e.target.value.toLowerCase().trim();
        const grid = container.querySelector('#academiaGridContainer');
        if (grid) grid.innerHTML = this.renderModulesGrid();
      });

      // Filtro de Status
      container.querySelectorAll('.academia-filter-chip').forEach(btn => {
        btn.addEventListener('click', () => {
          this.statusFilter = btn.dataset.filter;
          container.querySelectorAll('.academia-filter-chip').forEach(b => b.classList.toggle('active', b === btn));
          const grid = container.querySelector('#academiaGridContainer');
          if (grid) grid.innerHTML = this.renderModulesGrid();
        });
      });

      // Abas de Módulos
      container.querySelectorAll('.academia-mod-tab').forEach(tab => {
        tab.addEventListener('click', () => {
          this.activeModuleId = tab.dataset.mod;
          container.querySelectorAll('.academia-mod-tab').forEach(t => t.classList.toggle('active', t === tab));
          const grid = container.querySelector('#academiaGridContainer');
          if (grid) grid.innerHTML = this.renderModulesGrid();
        });
      });
    },

    renderModulesGrid() {
      let filteredModules = MODULES_DATA;
      if (this.activeModuleId !== 'all') {
        filteredModules = MODULES_DATA.filter(m => m.id === this.activeModuleId);
      }

      const html = filteredModules.map(mod => {
        let lessons = mod.lessons;

        // Filtro de busca
        if (this.searchQuery) {
          lessons = lessons.filter(l => 
            l.title.toLowerCase().includes(this.searchQuery) ||
            l.synopsis.toLowerCase().includes(this.searchQuery) ||
            mod.title.toLowerCase().includes(this.searchQuery)
          );
        }

        // Filtro de status
        if (this.statusFilter === 'completed') {
          lessons = lessons.filter(l => ProgressManager.isCompleted(l.id));
        } else if (this.statusFilter === 'pending') {
          lessons = lessons.filter(l => !ProgressManager.isCompleted(l.id));
        }

        if (lessons.length === 0) return '';

        const modDone = mod.lessons.filter(l => ProgressManager.isCompleted(l.id)).length;

        return `
          <div class="academia-section-block">
            <div class="academia-section-header">
              <div class="academia-sec-title-wrap">
                <span class="academia-sec-eyebrow">MÓDULO 0${mod.num}</span>
                <h2 class="academia-sec-title">${this.escape(mod.title)}</h2>
              </div>
              <span class="academia-sec-stats">${modDone} de ${mod.lessons.length} aulas concluídas</span>
            </div>

            <div class="academia-lessons-grid">
              ${lessons.map(lesson => this.renderLessonCard(lesson, mod)).join('')}
            </div>
          </div>
        `;
      }).filter(Boolean).join('');

      if (!html) {
        return `
          <div style="text-align:center; padding:64px 20px; background:#121721; border-radius:12px; border:1px solid rgba(255,255,255,0.08);">
            <p style="font-size:1.1rem; color:#94A3B8; margin-bottom:8px;">Nenhuma aula encontrada com os filtros selecionados.</p>
            <small style="color:#64748B;">Tente buscar por outro termo ou limpar os filtros.</small>
          </div>
        `;
      }

      return html;
    },

    renderLessonCard(lesson, mod) {
      const isDone = ProgressManager.isCompleted(lesson.id);

      return `
        <a href="/app/academia/${lesson.id}" data-link class="academia-lesson-card ${isDone ? 'is-completed' : ''}">
          <div class="academia-thumb">
            <div class="academia-thumb-canvas">
              <div class="academia-thumb-screen-mock">
                <div class="academia-mock-header">
                  <span class="academia-mock-dot"></span>
                  <span class="academia-mock-dot"></span>
                  <span class="academia-mock-dot"></span>
                </div>
                <div class="academia-mock-body">
                  <div class="academia-mock-line accent"></div>
                  <div class="academia-mock-line" style="width: 75%;"></div>
                  <div class="academia-mock-line" style="width: 60%;"></div>
                </div>
              </div>
            </div>

            <div class="academia-thumb-status ${isDone ? 'completed' : 'pending'}">
              ${isDone ? '✔ Concluída' : 'Pendente'}
            </div>

            <div class="academia-thumb-play">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="currentColor"><polygon points="5 3 19 12 5 21 5 3"/></svg>
            </div>

            <span class="academia-thumb-duration">${lesson.durationStr}</span>
          </div>

          <div class="academia-card-content">
            <span class="academia-card-tag">Módulo ${mod.num}</span>
            <h3 class="academia-card-title">${this.escape(lesson.title)}</h3>
            <p class="academia-card-desc">${this.escape(lesson.synopsis)}</p>
          </div>

          <div class="academia-card-footer">
            <span class="academia-card-action">
              ${isDone ? 'Rever Aula' : 'Assistir Aula'}
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="9 18 15 12 9 6"/></svg>
            </span>
          </div>
        </a>
      `;
    },

    // ------------------------------------------------------------------------
    // TELA COMPLETA DA AULA (SALA DE VÍDEO & DIDÁTICA)
    // ------------------------------------------------------------------------
    renderLesson(container, lessonId) {
      const allLessons = MODULES_DATA.flatMap(m => m.lessons);
      const lesson = allLessons.find(l => l.id === lessonId);

      if (!lesson) {
        container.innerHTML = `
          <div class="academia-container" style="text-align:center; padding:60px 20px;">
            <h2>Aula não encontrada</h2>
            <p style="margin: 12px 0 24px;">A aula solicitada não existe ou foi movida.</p>
            <a href="/app/academia" data-link class="btn btn-emerald">Voltar para a Academia</a>
          </div>
        `;
        return;
      }

      const mod = MODULES_DATA.find(m => m.lessons.some(l => l.id === lesson.id));
      const isDone = ProgressManager.isCompleted(lesson.id);

      // Aulas anterior e próxima para navegação sequencial
      const currIdx = allLessons.findIndex(l => l.id === lesson.id);
      const prevLesson = currIdx > 0 ? allLessons[currIdx - 1] : null;
      const nextLesson = currIdx < allLessons.length - 1 ? allLessons[currIdx + 1] : null;

      container.innerHTML = `
        <div class="academia-container academia-room">
          <!-- Topbar de Navegação da Aula -->
          <div class="academia-room-topbar">
            <a href="/app/academia" data-link class="academia-back-link">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="19" y1="12" x2="5" y2="12"/><polyline points="12 19 5 12 12 5"/></svg>
              Voltar para a Academia
            </a>

            <div class="academia-room-actions">
              <button type="button" class="academia-toggle-done-btn ${isDone ? 'is-completed' : ''}" id="roomToggleDoneBtn">
                ${isDone ? '✔ Aula Concluída' : 'Marcar como Concluída'}
              </button>
            </div>
          </div>

          <!-- Grid Principal: Player 16:9 + Playlist do Módulo -->
          <div class="academia-room-grid">
            <div class="academia-player-wrapper">
              <!-- Player Audiovisual Interativo em Tela Real -->
              <div id="playerMountPoint"></div>

              <!-- Seção Didática da Aula -->
              <div class="academia-lesson-details">
                <div class="academia-details-header">
                  <span class="academia-badge-lead" style="margin-bottom:4px;">${this.escape(mod?.title || '')}</span>
                  <h1 class="academia-details-title">${this.escape(lesson.title)}</h1>
                  <p class="academia-details-desc">${this.escape(lesson.synopsis)}</p>
                </div>

                <!-- Passos Práticos: Onde Clicar -->
                <div style="display:flex; flex-direction:column; gap:8px;">
                  <h3 style="font-size:1.05rem; font-weight:700; color:#F1F5F9;">📋 Passo a Passo — Onde Clicar na Plataforma</h3>
                  <div class="academia-steps-container">
                    ${lesson.steps.map((stepText, idx) => `
                      <div class="academia-step-item">
                        <span class="academia-step-num">${idx + 1}</span>
                        <span class="academia-step-text">${this.escape(stepText)}</span>
                      </div>
                    `).join('')}
                  </div>
                </div>

                <!-- Dica de Ouro -->
                ${lesson.tip ? `
                  <div class="academia-tip-box">
                    <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/></svg>
                    <div>
                      <strong style="color:#34D399; display:block; margin-bottom:2px;">Dica de Ouro do M2K Nexus:</strong>
                      ${this.escape(lesson.tip)}
                    </div>
                  </div>
                ` : ''}

                <!-- Navegação Sequencial: Anterior / Próxima -->
                <div class="academia-nav-buttons">
                  ${prevLesson ? `
                    <a href="/app/academia/${prevLesson.id}" data-link class="academia-back-link">
                      ← Aula Anterior: ${this.escape(prevLesson.title.slice(0, 20))}...
                    </a>
                  ` : '<div></div>'}

                  ${nextLesson ? `
                    <a href="/app/academia/${nextLesson.id}" data-link class="btn btn-emerald" style="padding:8px 18px; font-size:0.85rem;">
                      Próxima Aula: ${this.escape(nextLesson.title.slice(0, 20))}... →
                    </a>
                  ` : '<div></div>'}
                </div>
              </div>
            </div>

            <!-- Playlist Lateral do Módulo -->
            <div class="academia-playlist-card">
              <div class="academia-playlist-head">
                <span class="academia-sec-eyebrow">AULAS DO MÓDULO</span>
                <h3 class="academia-playlist-title">${this.escape(mod?.title || '')}</h3>
                <span class="academia-playlist-prog">
                  ${mod?.lessons.filter(l => ProgressManager.isCompleted(l.id)).length} de ${mod?.lessons.length} concluídas
                </span>
              </div>

              <div class="academia-playlist-items">
                ${mod?.lessons.map((item, i) => {
                  const done = ProgressManager.isCompleted(item.id);
                  const isCurrent = item.id === lesson.id;
                  return `
                    <a href="/app/academia/${item.id}" data-link class="academia-playlist-item ${isCurrent ? 'active' : ''}">
                      <div class="academia-pl-status-icon ${done ? 'done' : 'pending'}">
                        ${done ? '✔' : i + 1}
                      </div>
                      <div class="academia-pl-info">
                        <span class="academia-pl-title">${this.escape(item.title)}</span>
                        <span class="academia-pl-meta">${item.durationStr} • ${done ? 'Concluída' : 'Pendente'}</span>
                      </div>
                    </a>
                  `;
                }).join('')}
              </div>
            </div>
          </div>
        </div>
      `;

      // Monta o Player Engine
      const mount = container.querySelector('#playerMountPoint');
      if (mount) {
        PlayerEngine.mount(mount, lesson);
      }

      // Evento de Marcar/Desmarcar como Concluída
      const toggleBtn = container.querySelector('#roomToggleDoneBtn');
      toggleBtn?.addEventListener('click', async () => {
        const completed = await ProgressManager.toggleCompleted(lesson.id);
        toggleBtn.className = `academia-toggle-done-btn ${completed ? 'is-completed' : ''}`;
        toggleBtn.innerHTML = completed ? '✔ Aula Concluída' : 'Marcar como Concluída';
        // Atualiza playlist lateral
        const plIcon = container.querySelector(`.academia-playlist-item.active .academia-pl-status-icon`);
        if (plIcon) {
          plIcon.className = `academia-pl-status-icon ${completed ? 'done' : 'pending'}`;
          plIcon.innerHTML = completed ? '✔' : String(currIdx + 1);
        }
      });
    },

    escape(str) {
      if (!str) return '';
      return String(str).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }
  };

  // Expõe no escopo global do M2K Nexus
  window.Academia = Academia;
  window.MODULES_DATA = MODULES_DATA;

})(window);
