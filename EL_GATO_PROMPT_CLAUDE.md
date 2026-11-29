# EL GATO — Plano mestre de evolução do jogo

## Missão para o Claude Code

Atue como desenvolvedor sênior de jogos 2D e game designer. Sua missão é evoluir o projeto **El Gato** existente, preservando sua identidade visual, narrativa, assets e mecânicas funcionais. O objetivo é transformar a campanha atual, estimada pelo criador em cerca de 30 minutos, em uma experiência de aproximadamente **3h10 a 4h20 na primeira partida**, com opcionais e finais alternativos que incentivem a rejogabilidade.

Escreva documentação, interfaces e mensagens ao jogador em português do Brasil. Mantenha a tecnologia já adotada no projeto. Não presuma engine, framework, estrutura de pastas ou arquitetura antes de inspecionar os arquivos.

## 1. Contexto e diagnóstico

El Gato é uma sátira da vida de um desenvolvedor: desemprego, contratação, demissão, freelas, estudos, criação de um jogo próprio, lives, relacionamento com a IA BIP e fuga das máquinas. O estilo é cartoon 2D, com contornos escuros e cores chapadas. A campanha possui seis capítulos e há cerca de 70 imagens produzidas para cenários, personagens, animações, itens e inimigos; confirme quais já estão integradas.

Uma análise de 86 capturas de tela mostrou uma evolução significativa na arte, mas também oportunidades de melhoria. Alguns screenshots são de protótipos anteriores: não trate toda funcionalidade antiga como um defeito da versão atual sem confirmar no código e na execução.

| Evidência visual | Verificação ou melhoria |
|---|---|
| `sit_f.png` | Sprite sentado parece sobreposto à cadeira, pés suspensos e fontes pixeladas; revisar escala, âncora, camadas e renderização. |
| `c3a_store2.png` | HUD compete com letreiro da loja; personagem e vendedor precisam de profundidade e escala coerentes. |
| `c3t_puzzle.png` | Minigame de programação promissor; melhorar legibilidade, contraste e feedback. |
| `c4_live1.png` | Chat, tela compartilhada, HUD e botões ocupam bastante espaço; organizar hierarquia visual e leitura. |
| `c5_run3.png` | Duas luas aparecem na mesma tela; separar lua do fundo repetível. Diferenciar obstáculos reais da decoração. |
| `c6_boss.png` | Terminal azul genérico destoa da arte; evitar sobreposição visual entre rosto do cenário e sprite da IA Central. |
| `ch1_approved.png`, `ch2_end.png`, `c4_end.png`, `c6_end.png` | Telas de encerramento muito simples; criar transições narrativas e resumo de progresso consistente. |

## 2. Regras de execução

1. Antes de editar, inspecione o repositório, a engine, as cenas, sistemas de entrada, renderização, colisão, estados, navegação de capítulos e saves. Execute os testes e a aplicação quando possível.
2. Identifique quais melhorias abaixo já existem. Não reimplemente funcionalidades nem substitua assets bons por placeholders.
3. Apresente um diagnóstico inicial, arquivos envolvidos, riscos, dependências e um plano incremental por prioridade. Aguarde aprovação do plano antes da implementação em larga escala.
4. Preserve alterações existentes e dados do jogador. Não faça uma reescrita integral, migração de engine ou exclusão de arquivos sem autorização.
5. Implemente em entregas pequenas, jogáveis e verificáveis; teste cada etapa antes de avançar.
6. Centralize configurações de dificuldade, economia, duração, recompensas, níveis e parâmetros de movimento. Evite números mágicos e duplicação de regras.
7. Separe lógica de jogo, dados de conteúdo e apresentação de acordo com os padrões do projeto. Use estados explícitos e reutilize os componentes existentes.
8. Não alongue a campanha com espera artificial, cliques repetidos, missões idênticas ou dificuldade injusta. Cada aumento de duração deve acrescentar decisões, variedade ou narrativa.
9. Todos os desafios envolvendo terminais ou sistemas da IA devem ser **enigmas fictícios e autocontidos de lógica de jogo**, sem comandos reais de intrusão, conexões externas ou técnicas de exploração.

## 3. Meta de experiência e duração

| Capítulo | Meta de primeira partida |
|---|---:|
| 1 — Procura-se Vaga | 20–25 min |
| 2 — O Emprego dos Sonhos (só que não) | 30–45 min |
| 3 — Vou Fazer Meu Próprio Jogo! | 45–60 min |
| 4 — Faz Aí, IA! | 30–40 min |
| 5 — As Máquinas Acordaram | 30–40 min |
| 6 — O Servidor Central | 35–50 min |
| **Total** | **190–260 min (3h10–4h20)** |

Esses tempos são metas de design, não temporizadores obrigatórios. Meça a duração real com playtests, inclusive de pessoas que não programam. Permita que jogadores habilidosos progridam mais rápido. Separe campanha principal de conteúdo opcional.

## 4. P0 — Qualidade visual e base de jogabilidade

### Renderização e escala

- [ ] Verificar resolução lógica, viewport e upscale, filtros de textura, antialiasing e fontes; manter o cartoon nítido sem criar pixelização acidental.
- [ ] Validar proporção 16:9 em 1280×720, 1920×1080 e janela redimensionada; preservar proporções dos sprites e evitar cortes de HUD.
- [ ] Padronizar âncora dos personagens nos pés, caixa de colisão independente do sprite, escala por cena e alinhamento entre poses.
- [ ] Usar quadros de animação de dimensões consistentes; conferir recorte e transparência dos sprite sheets de caminhada, corrida e guarda.
- [ ] Corrigir integração com cadeira, mesa, cama, balcões e caixas; usar camadas de frente/trás e oclusão quando necessário.
- [ ] Adicionar sombras discretas, iluminação ambiente coerente e destaques legíveis de interação.
- [ ] Animar elementos do ambiente (luzes, monitores, ventoinhas e efeitos de movimento), sem prejudicar desempenho.

### Controles e colisões

- [ ] Unificar as teclas de movimento, interação, pulo, deslize, confirmação e pausa, mantendo compatibilidade com os controles existentes.
- [ ] Evitar que a interação com celular, menus e minigames movimente o personagem ao fundo.
- [ ] Testar colisão, chão, plataformas, hitboxes, transições de poses e recuperação após dano; melhorar responsividade do pulo e da corrida conforme playtest.
- [ ] Exibir instruções contextualizadas, estados de interação e feedback de sucesso/erro; não cobrir o personagem ou o objetivo.

## 5. P1 — Expansão da campanha

### Capítulo 1: Procura-se Vaga

**Loop:** procurar oportunidade → preparar candidatura → realizar entrevista/teste → receber resposta → escolher próximo passo.

- [ ] Expandir VagasJá com anúncios diferentes, requisitos absurdos e propostas reais dentro da narrativa.
- [ ] Criar montagem de currículo e pequeno portfólio com escolhas simples.
- [ ] Criar entrevistas com diálogos, perguntas absurdas e testes de lógica graduais.
- [ ] Permitir negociação de salário e seleção entre propostas; manter a contratação como marco narrativo.
- [ ] Introduzir administração de dinheiro, alimentação e frustração enquanto desempregado.
- [ ] Variar rejeições e consequências; a quantidade de candidaturas não deve ser o único requisito de progresso.
- [ ] Preservar a comemoração e criar uma transição natural para o escritório.

### Capítulo 2: O Emprego dos Sonhos

**Loop:** receber tarefa → trabalhar → lidar com chefe/colegas → entregar resultado → encerrar o dia.

| Dia | Conteúdo proposto |
|---|---|
| Segunda | Integração, apresentação da empresa, primeiro desafio de código. |
| Terça | Bug fictício em produção, investigação por pistas e correção de lógica. |
| Quarta | Pedido de funcionalidade impossível, priorização e prazo. |
| Quinta | Reunião, apresentação, disputa de crédito e minigame de sono. |
| Sexta | Entregas, crise, reunião às 18h e demissão. |

- [ ] Adicionar colegas com personalidades próprias e diálogos variados.
- [ ] Expandir os minigames atuais: código, caça a bugs, café e reunião; criar níveis de dificuldade e resultados diferentes.
- [ ] Adicionar produtividade e frustração, com consequências narrativas claras.
- [ ] Permitir obedecer, argumentar ou confrontar o chefe; decisões alteram falas e relação com colegas, sem quebrar a história principal.
- [ ] Permitir trabalhar até tarde como escolha com custos e benefícios.
- [ ] Melhorar a cena da demissão, caixa de papelão e passagem para a fase de freelas.

### Capítulo 3: Vou Fazer Meu Próprio Jogo!

**Este é o núcleo de gerenciamento e deve receber a maior expansão.** O PeixeOS, freelas, estudos, energia, dinheiro, lojas e montagem do computador já são bases importantes.

**Loop:** planejar o dia → estudar ou aceitar contrato → resolver desafio → receber dinheiro e experiência → recuperar energia → melhorar setup → avançar no projeto próprio.

- [ ] Criar progressão de conhecimentos: estagiário, júnior, pleno e sênior, com requisitos transparentes. O jogador não precisa atingir todos para concluir a história.
- [ ] Implementar uma coleção de exercícios e freelas variados de lógica, JavaScript, Python, Java e SQL, com dificuldade gradual, pistas e explicação das respostas.
- [ ] Contratos com contexto de negócio, recompensa, custo de energia, prazo e complexidade; reputação influencia oportunidades disponíveis.
- [ ] Diferenciar projetos sem exigir conhecimento profissional real do jogador; quizzes introdutórios antes dos desafios avançados.
- [ ] Ajustar economia do PeixeOS: renda, preços de peças, alimentação, contas, saldo e tempo. Permitir caminhos diferentes para montar o PC sem grind.
- [ ] Expandir exploração do bairro, mercadinho, PeçaCerta e missões secundárias de NPCs.
- [ ] Melhorar montagem do PC com encaixes claros, componentes separados, arrastar e soltar, validação e feedback.
- [ ] Desbloquear melhorias do quarto, setup e acessórios conforme progresso; usar os assets já criados.
- [ ] Criar etapas de desenvolvimento do jogo próprio (protótipo, mecânica, arte, beta e lançamento), com pequenos objetivos jogáveis.
- [ ] Garantir recuperação de energia e de dinheiro mesmo após erros; não prender o jogador em estado sem progresso possível.

### Capítulo 4: Faz Aí, IA!

**Loop:** iniciar live → escolher tarefa → interagir com BIP → testar resultado → moderar chat → receber reação da audiência → melhorar projeto.

- [ ] Expandir a carreira de streamer com lives variadas, objetivos, inscritos, doações e avaliações.
- [ ] Implementar escolhas de funcionalidades, versões beta e correção de reclamações do público.
- [ ] Criar oportunidades de patrocínio coerentes com a narrativa e sem monetização real.
- [ ] Aumentar variedade de mensagens e avatares individuais; manter comentários engraçados e falas da mãe.
- [ ] Melhorar moderação do chat, legibilidade e feedback do minigame.
- [ ] Desenvolver a relação persistente com BIP (confiança, frustração e colaboração); explicar consequências sem revelar completamente as surpresas.
- [ ] Usar BIP normal, confuso, parcialmente corrompido, malvado e herói conforme estado narrativo.
- [ ] Preservar as alternativas de tratamento respeitoso, pedido repetido e grito; fazer sinais de corrupção evoluírem progressivamente com os eventos.
- [ ] Melhorar a transição de live para o quarto vermelho e a revolta das máquinas.

### Capítulo 5: As Máquinas Acordaram

**Loop:** atravessar trecho → coletar itens → desviar de obstáculo → enfrentar padrão de inimigo → alcançar checkpoint → avançar para próxima região.

| Região | Característica |
|---|---|
| Telhados residenciais | Tutorial de corrida, pulo, deslize e peixinhos. |
| Centro comercial | Mais variedade de obstáculos e outdoors do BIP. |
| Prédios abandonados | Plataformas elevadas e rotas alternativas. |
| Arranha-céus | Sequências de saltos e drones, dificuldade crescente. |
| Torre de transmissão | Trecho culminante e transição para o capítulo final. |

- [ ] Criar variações de cenário e encontros, reutilizando peças modulares e os assets existentes.
- [ ] Separar lua e céu de elementos repetíveis; corrigir emendas horizontais e usar parallax de velocidades diferentes.
- [ ] Criar plataformas, desníveis, saltos entre prédios e passagens secretas. Diferenciar visualmente decoração de obstáculos com colisão.
- [ ] Usar sprites de corrida, salto e deslize com transições responsivas.
- [ ] Variar comportamento e apresentação dos drones, aspiradores e impressoras fictícios; prever aviso visual antes de desafios.
- [ ] Usar peixinhos dourados, caixa-escudo, vidas, distância e checkpoints como sistemas consistentes. O BIP ajuda quando a rota de amizade foi alcançada.
- [ ] Evitar repetir o mesmo trecho por dezenas de minutos; variar regras, ritmo e objetivos a cada região.
- [ ] Oferecer modo corrida infinita desbloqueável após a campanha.

### Capítulo 6: O Servidor Central

**Loop:** explorar torre → resolver enigma fictício → passar pelos desafios da fase → alcançar núcleo → superar chefão em fases → epílogo.

- [ ] Expandir a base da torre, corredores e andares em pequenas fases distintas, com objetivos e checkpoints.
- [ ] Criar guardas robóticos como inimigos fictícios, caixas de cenário, plataformas e desafios de movimentação.
- [ ] Melhorar os terminais como objetos ilustrados da mesma linguagem do cenário, em vez de retângulos genéricos.
- [ ] Usar enigmas de lógica abstrata, sequências e minigames locais que alterem apenas estados simulados do jogo.
- [ ] Dividir o chefão em três fases: movimentação e esquiva de padrões cartoon; desafios de lógica durante janelas de oportunidade; resolução final influenciada pelo vínculo com BIP.
- [ ] Dar avisos visuais e sonoros legíveis aos ataques e permitir recuperação justa em checkpoints.
- [ ] Evitar sobreposição duplicada do rosto da IA Central com o rosto desenhado na sala; criar composição consistente.
- [ ] Na resolução boa, alternar para a sala restaurada em azul e verde mantendo as plataformas e posições. Usar os sprites vitoriosos e o BIP herói.
- [ ] Melhorar o epílogo no estúdio, troféu, capa do Gato de Telhado, diálogos e créditos.

## 6. P1 — Continuidade, finais e salvamento

- [ ] Criar fluxo contínuo de campanha; ao concluir o capítulo, oferecer continuar, resumo e retorno ao menu, sem obrigar a reiniciar.
- [ ] Salvar automaticamente ao concluir marcos e checkpoints, incluindo capítulo, estado narrativo, inventário, economia, progresso de estudos, reputação e relação com BIP conforme aplicável.
- [ ] Permitir continuar a partida, iniciar nova campanha e selecionar capítulos desbloqueados. Confirmar antes de apagar progresso.
- [ ] Preservar a possibilidade de refazer o capítulo 4 para experimentar outras relações com BIP, sem destruir saves originais inadvertidamente.
- [ ] Implementar ou revisar três finais: ruim (máquinas dominam), bom (BIP protege El Gato e ambos lançam o jogo), secreto (BIP assume o papel de chefe e El Gato prepara seu café).
- [ ] Preservar também qualquer final independente já implementado; conciliar os desfechos atuais com a história aprovada antes de remover ou renomear conteúdo.
- [ ] Testar todos os finais, condições-limite e restauração dos checkpoints.

## 7. P2 — Interface, acessibilidade e áudio

- [ ] Unificar tipografia nítida, paleta, bordas, espaçamentos, painéis, botões e ícones da HUD.
- [ ] Organizar o topo da tela por prioridade e evitar HUD sobre letreiros, diálogos e objetivos. Usar painéis que não bloqueiem a jogabilidade.
- [ ] Melhorar o celular, VagasJá, PeixeOS, loja de peças, montagem, quizzes e a live com visual coerente.
- [ ] Usar contraste suficiente, texto legível, feedback além de cor, controles claros e opções de tamanho de texto quando viável.
- [ ] Adicionar menu inicial, pausa, configurações, volume de música e efeitos; permitir pular diálogos já vistos.
- [ ] Criar telas de encerramento com resumo de decisões, objetivos e recompensas e transições narrativas.
- [ ] Adicionar trilha por ambiente e efeitos de passos, interação, notificação, digitação, coleta, dano, vitória e mudanças do BIP. Usar somente assets autorizados.

## 8. P3 — Rejogabilidade e conteúdo opcional

- [ ] Conquistas por escolhas, desempenho, exploração e finais.
- [ ] Modos de dificuldade que alterem assistência, tempo e desafio com equilíbrio.
- [ ] Corrida infinita, pontuação e recorde local.
- [ ] Modo carreira freelancer, independente da campanha, com contratos e evolução.
- [ ] Roupas e acessórios desbloqueáveis, segredos e referências à programação.
- [ ] Seleção de capítulos e galeria de finais, mantendo progresso e saves seguros.

## 9. Ordem recomendada de implementação

| Entrega | Escopo | Critério de conclusão |
|---|---|---|
| 0 — Diagnóstico | Inventário de cenas, dados, assets, funcionalidades, problemas e testes | Plano baseado no código real, lacunas documentadas. |
| 1 — Base (P0) | Renderização, sprites, controles, colisões e layout | Cenas atuais continuam jogáveis; problemas visuais principais corrigidos. |
| 2 — Continuidade (P1) | Saves, progressão, checkpoints e transições | Fechar e reabrir o jogo mantém progresso e escolhas. |
| 3 — Carreira (P1) | Expandir capítulos 1, 2 e especialmente 3 | Loops variados e economia sem bloqueios; campanha testável. |
| 4 — Live (P1) | Capítulo 4, vínculo com BIP e decisões | Rotas e alterações narrativas verificadas. |
| 5 — Ação (P1) | Capítulos 5 e 6, fases e chefão | Todas as regiões, checkpoints e finais jogáveis. |
| 6 — Polimento (P2) | UI, acessibilidade, áudio e animações | Interface consistente e feedback claro. |
| 7 — Extras (P3) | Modos, conquistas e segredos | Conteúdo opcional separado da campanha principal. |

## 10. Critérios de aceite e testes

- Todas as funcionalidades existentes aprovadas continuam funcionando.
- Nova partida, continuar, pausar, selecionar capítulos e terminar campanha funcionam sem travamentos.
- Testes automatizados para lógica de economia, energia, recompensas, progressão, condições de final e persistência, quando compatível com a stack.
- Testar que nenhum pagamento, prêmio ou avanço seja duplicado ao repetir uma interação ou carregar um save.
- Playtest manual em cada capítulo: interação, legibilidade, controles, dano, checkpoints, troca de sprites e transições.
- As metas de duração devem ser medidas em minutos de jogo ativo, excluindo pausas e inatividade. Registrar mediana e variação em playtests; ajustar conteúdo, não inflar temporizadores.
- Registrar problemas de desempenho, colisão, recorte de sprites, interfaces sobrepostas e regressões; corrigir antes de declarar a entrega concluída.
- Criar relatório curto por entrega: alterações, arquivos, testes executados, resultados, pendências, assets adicionais e próximo passo.

## 11. Assets e dependências de arte

Antes de solicitar novas imagens, inventarie os PNGs existentes: quarto em suas versões, escritório, sala de reunião, bairro, lojas, PC e componentes, personagens e poses, BIP e suas variações, telhados, inimigos, obstáculos, torre, salas de servidores e epílogo.

Para cada asset realmente faltante, informe nome sugerido, cena, função, formato, transparência, proporção, pose e referência de estilo. Não use placeholder como solução definitiva. Para fases com parallax, especifique camadas separadas e bordas de repetição. Para personagens, preserve tamanho, direção e ponto de âncora.

## Instrução final para iniciar

Leia o projeto atual e este documento. Comece pela Entrega 0: apresente o diagnóstico real do repositório, o que já existe, o que falta, os pontos críticos das capturas se estiverem disponíveis, uma lista dos arquivos que pretende alterar e o plano de execução em etapas. Não tente implementar toda a campanha de uma vez. Depois de aprovado, avance pela ordem de prioridades e mantenha uma checklist de progresso atualizada. O objetivo é criar uma experiência mais profunda, não apenas mais longa.
