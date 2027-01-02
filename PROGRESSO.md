# MIAU.EXE — A Vida de um Dev: progresso do plano de evolução

Plano completo: [EL_GATO_PROMPT_CLAUDE.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-evoluir-jogo/references/EL_GATO_PROMPT_CLAUDE.md), complementado por [PROMPT_CLAUDE_ATUALIZADO.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-evoluir-jogo/references/PROMPT_CLAUDE_ATUALIZADO.md) e [MIAU_EXE_NPCS_E_MISSOES.md](MIAU_EXE_NPCS_E_MISSOES.md), e pela reformulação de interface [PROMPT_CLAUDE_UI.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-interface/references/PROMPT_CLAUDE_UI.md). Cada entrega termina com relatório e commit.

## Checklist das entregas

- [x] **Entrega 0: Diagnóstico** (inventário de código, cenas, assets, saves e capturas)
- [x] **Entrega 1: Base visual e controles (P0)**
- [x] **Entrega 2: Continuidade** (checkpoints salvos, confirmações, final do Cap. 4 preservado, telas de fim com resumo, testes automatizados)
- [ ] **Entrega 3: Carreira** (Caps. 1, 2 e 3 expandidos)
  - [x] 3a: Cap. 3 (carreira freelancer, bairro, setup de streamer)
  - [x] Identidade MIAU.EXE (nome, logo, menu, ícone)
  - [x] Sistema de missões e caixa de diálogo (13 missões cadastradas)
  - [x] 3b: Cap. 1 (entrevista com Renata e Polvo, ligação da mãe)
  - [x] 3c: Cap. 2 (colegas, sala do chefe, horas extras, missões do Nestor, Pip, Rafa e Renata)
- [ ] **Interface MIAU.EXE** (plano de UI)
  - [x] Telas de abertura e encerramento dos 6 capítulos
  - [x] PeixeCode (editor legível)
  - [x] Desktop PeixeOS e PeixeJobs
  - [x] Celular e entrevista no estilo novo
  - [x] Novos tipos de desafio
  - [x] Playtest automático (falta o cronometrado por uma pessoa)
- [x] **Entrega 4: Live** (Cap. 4, vínculo com o BIP, final secreto)
- [x] **Entrega 5: Ação** (Caps. 5 e 6: regiões, chefão em 3 fases)
- [x] **Entrega 6: Polimento** (UI, acessibilidade, áudio)
- [x] **Entrega 7: Extras** (corrida infinita, conquistas, galeria de finais)

## Decisões em aberto

- Nomes dos capítulos: mantidos os atuais por enquanto (o plano sugere outros).
- Final secreto: rota "neutra" (5+ "Pedir de novo" e nenhum grito no Cap. 4). Implementado na Entrega 4.

---

## Relatório: 3c (Cap. 2: o escritório ganha gente)

| Item | Agora |
|---|---|
| Colegas | Nestor (coruja, perto do café), Capivara, Rato e Pip no escritório, com "Falar com..." e falas que mudam a cada dia. Se você foi sincero na entrevista do Cap. 1, o Nestor comenta |
| Pip: "O commit de sexta" (Dia 1) | Depois da primeira tarefa. Ordenar os 4 passos de uma entrega (entender, fazer, testar, revisar), com dica ao errar. Ajudar custa um pouco do dia e vale a amizade do Pip |
| Rafa: "Sprint infinita" (Dia 2) | Antes da reunião. Escolher as 3 tarefas de mais valor (login, carrinho, pagamento) e decidir entre avisar que não fecha (menos frustração) ou prometer tudo (mais) |
| Horas extras (Dia 2, à noite) | Cena nova no **escritório noturno**. Nestor: "O bug que ninguém viu", com regra de negócio, resultado esperado, entrada que mostra o bug e a correção, e uma dica a cada erro |
| Demissão (Dia 3) | Agora na **sala do chefe**. Depois do chefe, a Renata entra pela porta do diretor: "A reestruturação", com a escolha de como encerrar. A demissão não muda |
| Despedidas | Na saída, os colegas de quem você ficou amigo (Pip, Nestor, Rafa) se despedem |
| Pose de discussão | El Gato discute de braço aberto no "MAS FOI EU QUE FIZ TUDO ISSO!" |
| Consequências no Cap. 3 | Rafa: +0,5 de reputação no começo ("passei teu contato pra uns clientes"). Nestor: a dica dos freelas aponta a linha exata |

Todas as missões são opcionais ("Agora não" segue a história), salvas e com recompensa única.
O Rafa e a Renata (na demissão) aparecem por retrato no diálogo, porque não há lugar para eles no cenário.
Testes: as 4 missões jogadas no Play com respostas automáticas (todas concluídas, com a escolha salva), capturas do escritório, da noite e da sala do chefe; 0 erros; 22 testes automáticos passando; save restaurado.

---

## Artes exclusivas por fase (13 imagens do GPT)

| Onde | Arte |
|---|---|
| Cap. 5, regiões 1 a 5 | Fundo de cidade e camada de telhados próprios em cada região (bairro residencial, centro comercial em neon, prédios abandonados com janelas tapadas, arranha-céus de vidro, torre vermelha). O fundo troca com um escurecer rápido; os telhados novos entram pela direita |
| Cap. 6, Andar 2 | "Segurança máxima": sala vermelha com lasers e câmeras, mesmas posições de esconderijos, terminal e porta |
| Cap. 6, chefão | Fase 2: IA danificada (telas rachadas, fumaça). Fase 3 na rota amiga: sala metade restaurada em azul e verde, com o brilho do rosto ciano. Na rota difícil, a fase 3 mantém a sala danificada |

Conferido antes de importar: tamanho 1672×941, telhados transparentes, chão em y=648 (Cap. 5) e 645 (Andar 2), rosto da IA no mesmo lugar.
Conferido no Play: cada região, o Andar 2 e as 3 fases do chefão; 0 erros; 25 testes passando.
Arquivos em `Assets/_Game/Resources/Regions/` (se alguma faltar, o jogo usa a arte antiga).

---

## Relatório: Entrega 7 (extras)

| Item | Agora |
|---|---|
| **Corrida infinita** | Em Extras, liberada depois de terminar o Cap. 5. As 5 regiões do Cap. 5 se repetem sem fim, a velocidade sobe aos poucos (até um limite), pontuação = metros + 10 por peixinho, **recorde local** e melhor pontuação salvos; tela de "NOVO RECORDE!". Não mexe na campanha (nem no "Continuar", nem em checkpoints) |
| Segredo | No menu principal, o código clássico ↑↑↓↓←→←→ B A: "$ sudo miau --modo-dev" e uma fala do BIP |
| Conquistas | +2: "Corredor infinito" (1000 m) e "sudo miau" (o segredo). 21 no total |
| Já existiam (menu 2.0) | Conquistas, galeria das artes, lista de finais com dicas, escolher capítulo, dificuldades |

Testes: corrida infinita aberta pelo menu, 1558 m no piloto automático (regiões repetindo, velocidade 14,9 aos 1400 m), derrota com novo recorde; campanha intacta (Cap. 6, sem checkpoint novo); segredo digitado por teclado simulado; 0 erros; 25 testes automáticos. Recorde e segredo de teste apagados depois; save restaurado.

Fora desta entrega (podem virar próximos passos): modo carreira freelancer avulso; roupas e acessórios desbloqueáveis (precisam de artes novas).

---

## Relatório: Entrega 6 (polimento)

Grande parte do P2 já tinha entrado nas etapas de interface (menu, pausa, volumes, telas de fim, PeixeOS, celular, entrevista, música por ambiente).
Esta entrega cobre o que faltava:

| Item | Agora |
|---|---|
| Tamanho do texto | Opção **Texto: Normal / Grande / Enorme** (pausa e menu). Aumenta balões de fala (todos os capítulos) e a caixa de diálogo |
| Efeitos de tela | Opção **Tremer/piscar: Normal / Reduzido**: desliga tremores de tela, glitches do BIP e piscadas de luz |
| Pular cenas já vistas | **Segure TAB** (ou o gatilho direito do controle) para acelerar 3× cenas e diálogos, com aviso "▶▶ acelerando 3×" no canto. Não funciona na corrida, nos andares furtivos, no chefão, em minigames e terminais |
| Ambiente animado | Monitores, luminária, LED do PC (Caps. 1 e 3), monitores e luzes do escritório (Cap. 2), neon da rua e da loja (Cap. 3), monitores, placa AO VIVO, ring light, ventoinhas e fita de LED (Cap. 4) pulsam; alguns piscam de leve (desligado com efeitos reduzidos) |
| Som do BIP | Muda quando o rosto do BIP muda (alegre, confuso, glitch, mau) |

Testes: acelerar testado no Cap. 2 (3× com aviso, volta a 1× ao soltar) e bloqueado no Cap. 5; pausa com as opções novas; texto Enorme no balão do Cap. 1 e no diálogo da entrevista; luzes do Cap. 4 por captura; 0 erros; 24 testes automáticos (novo: opções de texto e efeitos).
As opções voltam ao padrão depois dos testes; seu save foi restaurado.

---

## Relatório: Entrega 5 (Caps. 5 e 6: ação)

### Cap. 5: a fuga em 5 regiões

| Região | Cor | O que muda |
|---|---|---|
| 1. Telhados residenciais | original | Tutorial: chaminés, antenas, muitos peixinhos, um varal de vez em quando |
| 2. Centro comercial | neon rosado | Aspiradores-robô das lojas, caixas-escudo, outdoors do BIP (mais no final ruim) |
| 3. Prédios abandonados | cinza | Impressoras atirando papel e varais; "rota alta" com peixinhos para quem pula cedo |
| 4. Arranha-céus | azul frio | Esquadrões de drones (dois seguidos, ou drone + obstáculo no chão) |
| 5. A torre de transmissão | vermelho | Tudo junto, mais rápido, menos peixinhos |

- Checkpoint salvo no início de cada região (antes eram 3 fases); a barra de progresso mostra as 4 marcas.
- Aviso antes de perigos que chegam rápido: um "!" vermelho piscando na borda direita, na altura do drone ou do aspirador.
- Rota amiga: o BIP explica cada região e, a partir da região 3, joga uma caixa-escudo para você. Rota ruim: provocações do BIP a cada região.
- Saves antigos continuam valendo (o checkpoint guarda a distância).

### Cap. 6: chefão em 3 fases

| Fase | Como é |
|---|---|
| 1/3: Desvie | 7 ataques (cabos e lasers), avisos cada vez mais curtos; sem terminal |
| 2/3: Janelas de código | Ataques e, entre eles, um terminal; 2 códigos (errar tira um coração e repete o código) |
| 3/3: A nova regra | Rota amiga: o BIP vira **herói** e bloqueia todo ataque enquanto você chega ao último terminal. Rota ruim: sem escudo, 5 ataques e o último código sob pressão |

- Perder agora recomeça **só a fase atual**, e o início das fases 2 e 3 é checkpoint salvo ("Chefão · fase 2").
- Barra da IA Central dividida em 4 partes (1 + 2 + 1).

Testes: Cap. 5 inteiro no piloto automático (5 regiões até o fim, aviso "!" aparecendo, cores por captura); chefão completo com respostas automáticas,
incluindo derrota forçada na fase 2 (recomeça a fase 2, depois vence); 0 erros; 23 testes automáticos passando; save restaurado.

---

## Relatório: Entrega 4 (Cap. 4: a live e o BIP)

| Item | Agora |
|---|---|
| Cada live | Escolha do que mostrar primeiro (3 opções por live: mais espectadores, inscritos ou qualidade); no fim, uma reclamação do chat para corrigir (resposta certa = qualidade e inscritos) |
| Números da live | Inscritos, doações (de mentira) e nota da live em estrelas no resumo de cada live; inscritos também no fim do capítulo |
| Patrocínio | Live 2: "Ração Turbo Gamer™" (fictício). Aceitar = espectadores e piada da mãe; recusar = inscritos pela integridade |
| Mãe: "Primeira inscrita" | Live 1: a mãe é a primeira inscrita e doa R$ 5 "pra comprar um casaco"; 3 respostas, ela apoia em todas |
| Pip: "Beta ao vivo" | Live 2: o Pip (no chat) acha um bug; pedir ajuda ao BIP com educação (melhora a relação e a qualidade), ignorar, ou gritar (conta como grito) |
| Vínculo com o BIP | Rosto feliz quando você explica bem; tom avermelhado que cresce com a raiva; sinais de corrupção no chat em 3 níveis ("módulo de paciência em 12%") com glitch crescente |
| Transição para a revolta | Antes do apagão: o chat é inundado por "IA_xx conectada", a tela pisca cada vez mais vermelha e treme |
| **Final secreto** | Pedir de novo 5+ vezes sem nenhum grito: o BIP conclui que ele faz o trabalho e vira o chefe (gentil); El Gato prepara o café. A campanha segue com o BIP do seu lado, e no epílogo do Cap. 6 o BIP comanda o estúdio. Marca o final "O café do chefe" |
| Extras e conquistas | Final secreto na lista de finais (com dica); 3 conquistas novas (19 no total) |

Testes: as 3 rotas jogadas do início ao fim por script em velocidade 6× (explicar → final bom; gritar → final ruim; só repetir → final secreto); missões concluídas com a escolha salva; 0 erros. 23 testes automáticos (novo: regras da rota secreta e da contagem de conquistas). Save restaurado depois.
Não verificado por captura: o resumo de cada live com as estrelas.

---

## Correção: "Montar o PC" (Cap. 3) não encaixava as peças

Causa: ao gerar a versão para navegador, o projeto passou a usar a plataforma WebGL, em que as imagens são importadas menores (1024 px).
Os encaixes eram calculados em pixels da imagem original (1672 px), então ficaram deslocados (alguns fora do gabinete).
O mesmo afetava o recorte da mesa na entrevista do Cap. 1.

- Encaixes e recorte da mesa agora são calculados na escala da pintura original, funcionando em qualquer tamanho de imagem (inclusive na versão web).
- O projeto voltou para a plataforma de PC (imagens em qualidade cheia no Editor); o script da versão web (`Tools/build_webgl.cs`) volta sozinho para PC no fim.
- Testado no Play em 1920×1080 e 1280×720: peça errada é recusada; as 5 peças encaixam e o LIGAR libera.

---

## Relatório: menu principal 2.0

| Item | Agora |
|---|---|
| Botões | Painéis inclinados escuros e semitransparentes com borda neon, ícone próprio e marcas roxas no canto. "Continuar" maior, com brilho ciano e o progresso real do save ("Cap. 6 • Topo da torre"). Subtítulos com "x/6 liberados" e "x/16 conquistas" |
| Novas opções | **Conquistas** (16, calculadas do que o save já registra, inclusive saves antigos) e **Extras** (finais vistos com dica, galeria das artes dos capítulos liberados com visualização ampliada, créditos) |
| Animações | Botões entram deslizando em sequência, acendem ao passar o mouse, glitch curto ao escolher, sons de seleção e confirmação; BIP recortado da arte flutua, balança e pisca; LEDs, monitores e luminária pulsam |
| Cenário dinâmico | Caps. 1–2: quarto original. Caps. 3–4: fitas de LED roxas. Caps. 5–6: luz vermelha de alarme, BIP vermelho com glitch. Final bom visto: estúdio |
| Controles | Mouse, teclado (setas/WASD, Enter/E/Espaço, Esc) e controle (direcional/analógico, A, B). Na confirmação de "Novo jogo", o foco começa em Cancelar (◂ ▸ escolhe, B/Esc cancela) |
| Rodapé | Versão real do jogo (`Application.version`, hoje v1.0) |
| Opções | Dificuldade, efeitos e música ajustáveis com ◂ ▸ direto na lista |

Testes: as 4 versões do cenário, Conquistas, Extras, Galeria e Opções capturadas; 1920×1080, 2400×1080, 1440×1080 e 750×410;
teclado e controle simulados pelo Input System (navegação, voltar, confirmação de novo jogo sem apagar o save); 22 testes automáticos passando.

Observação: depois do reinício do Unity, o Editor passou a guardar o save numa pasta nova (pelo nome MIAU.EXE). O save antigo foi copiado de volta, sem apagar o original.

---

## Correção: 2º andar do Cap. 6 (dois robôs)

Relato do jogador: "essa fase dos dois robôs não tem como passar". Simulando as rondas, havia três armadilhas:
não existia esconderijo entre os robôs; o robô da esquerda dava meia-volta colado à 1ª caixa (sair dela = ser visto);
e o robô da direita, mais rápido, patrulhava em cima do terminal.

- Caixa nova no meio (esconderijo), fora do alcance das lanternas dos dois robôs nas pontas da ronda.
- Robô da esquerda: ronda 380–760 (vira longe da 1ª caixa e não vê o início nem no Difícil).
- Robô da direita: ronda 1230–1440 (fica à direita do terminal), velocidade 1,9.
- Hackear o terminal desliga os robôs por 5 segundos (nos dois andares) para dar tempo de chegar à porta.
- Uma simulação com as regras dos robôs confirma uma rota segura nas três dificuldades (~14 s para quem já sabe o caminho).
- Bug relatado depois: ser pego DEPOIS de hackear fazia o terminal sumir (a porta ficava aberta, mas sem os 5 s de robôs desligados).
  Agora o terminal sempre volta; já hackeado, ele vira "Desligar os robôs (5 s)" e funciona na hora, sem pergunta. Conferido no Play.

---

## Relatório: playtest automático (UI, etapa 6)

O que foi verificado, sem ninguém jogando:

| Verificação | Resultado |
|---|---|
| Referências de arte nas 7 cenas (menu e Caps. 1 a 6) | 169 campos, nenhum vazio ou quebrado |
| Cada cena aberta no Play por ~25 s, com os diálogos avançando sozinhos | 0 erros e 0 avisos no console em todas |
| Textos cortados ou vazando da caixa (varredura em 3 momentos de cada cena) | 1 encontrado: legenda "Tela compartilhada: Gato de Telhado (protótipo)" no Cap. 4. Corrigido (diminui um pouco em vez de cortar) |
| Testes automáticos | 22 passando |
| Telas novas (aberturas, encerramentos, PeixeOS, PeixeCode, PeixeJobs, celular, entrevista) | Conferidas por captura em 1920×1080 e 750×410 nas etapas anteriores |

### O que ainda precisa de uma pessoa

- **Duração**: não dá para medir sem alguém jogando. Sugestão: cronometrar uma partida do início ao fim e anotar o tempo de cada capítulo (meta do plano: 60–90 min no caminho principal).
- **Sensação de dificuldade**: em especial o 2º andar do Cap. 6 (dois guardas) e a corrida do Cap. 5.
- **Finais**: os dois finais (BIP gentil e BIP mau) só foram vistos por partes; vale jogar um de cada até o fim.
- **Celular de verdade**: as capturas simulam 750×410; testar num Android confirma tamanho de toque e leitura.

---

## Relatório: novos tipos de desafio (UI, etapa 5)

| Tipo | Como joga | Desafios novos |
|---|---|---|
| Corrigir bug (já existia) | Achar a linha e escolher a correção | 23 freelas e 2 missões continuam iguais |
| **Ordenar linhas** | As linhas vêm embaralhadas; clicar na ordem certa (cada linha no lugar fica verde com o número) | Pet Shop Bigode (Python, Estagiário), Escola Pé de Moleque (SQL, Júnior) |
| **Completar a linha** | A linha `____` já está marcada; escolher o que vai nela | Brechó da Vó Lurdes (JavaScript, Estagiário), Campeonato de Videogame (Java, Pleno) |
| **Passar nos testes** | Os testes do cliente aparecem na TAREFA com "?"; achar a linha e escolher a correção que deixa todos ✓ | Loja Sete Vidas (frete "100 ou mais", Python, Júnior), Gráfica Carimbo Feliz (iniciais, C#, Pleno), Clube do Livro (palíndromo, Python, Sênior) |
| **Refatorar** | O código já funciona; escolher a versão mais limpa que dá o MESMO resultado (as erradas mudam o resultado) | Cinema Gato Preto (JavaScript, Júnior), Bingo da Paróquia (Python, Sênior) |

- Agora são **32 freelas**: 7 de Estagiário, 12 de Júnior, 9 de Pleno e 4 de Sênior (o teste garante pelo menos 4 por nível).
- Todos os desafios são lógica local com respostas definidas e explicação no terminal; nada é executado.
- Erro dá dica e permite tentar de novo; recompensa continua única (salva por id).
- Dica por tipo: no ordenar, mostra qual é a próxima linha.

Testes: novo teste automático confere cada tipo (sem linhas vazias ou repetidas no ordenar, `____` no completar, testes no passar, versão menor no refatorar, ao menos 4 freelas por nível); 22 testes passando.
Cada tipo jogado no Play (acerto e erro) e conferido por captura; 0 erros.

---

## Relatório: celular e entrevista (UI, etapa 4)

| Item | Antes | Agora |
|---|---|---|
| Celular (VagasJá) | Moldura preta, tela clara, contador simples | Moldura roxa estilo cartoon, barra com hora e bateria, abas com contadores (Vagas, Enviadas, Recusadas), cards escuros com ícone da empresa, cargo, empresa, requisitos e salário; a vaga final fica verde |
| Telas pequenas | Mesmo tamanho fixo | Letras maiores e 2 cards por vez; os cards sempre cabem acima do botão "Largar o celular" |
| Entrevista | Caixa de diálogo com opções | Etapas no topo (Perfil, Portfólio, Sinceridade, Lógica) com ✓ nas concluídas; respostas em cards com foco visível; escolha com mouse, setas ↑ ↓ + Enter, ou teclas 1 a 9 (vale para todos os diálogos do jogo) |

Regras do Cap. 1 iguais (rejeições, vaga final, entrevista e ligação da mãe).
Testes: celular capturado em 1920×1080 e 750×410 (com resposta de empresa); entrevista jogada por script com as etapas; 0 erros; 21 testes automáticos passando; save restaurado.

---

## Relatório: desktop PeixeOS e PeixeJobs (UI, etapa 3)

| Item | Antes | Agora |
|---|---|---|
| Computador | Tela clara com 5 botões grandes | **PeixeOS**: papel de parede novo, barra escura com dia, dinheiro, energia, cargo e reputação; ícones de verdade (PeixeJobs, Estudo, Meu Jogo, Montar PC, Dormir) com contador de freelas e aviso de urgente; quadro "META" com peças e quanto falta juntar |
| Freelas | Lista de até 4 freelas | **PeixeJobs**: cards com cliente, objetivo, linguagem, nível (estrelas + nome do cargo), pagamento, energia e estado (disponível, urgente, concluído, bloqueado com o cargo exigido); filtros "Disponíveis / Todos" e por linguagem; grade com rolagem (3 colunas, 2 em telas pequenas) |
| Estudo e Meu Jogo | Na tela clara | Abrem numa janela clara sobre o papel de parede (sem mudança de conteúdo) |
| Telas pequenas | | Textos do desktop e da barra nunca abaixo de ~13 px reais |

Regras, pagamento, urgente e reputação continuam iguais.
Testes: desktop, PeixeJobs (com filtros) e Estudo capturados em 1920×1080 e 750×410; 0 erros; 21 testes automáticos passando; save restaurado depois.

---

## Relatório: PeixeCode (UI, etapa 2)

| Item | Antes | Agora |
|---|---|---|
| Tela de código dos freelas e missões | Caixa clara pequena, letras miúdas, uma única caixa de código | App **PeixeCode** em tela cheia dentro do monitor: barra com dia, dinheiro, energia, cargo e reputação; cabeçalho com cliente, linguagem e objetivo; editor com aba (`app.js`, `main.py`, `Program.cs`...); painel TAREFA; terminal com os resultados |
| Fonte do código | Fonte comum com espaçamento forçado | **DejaVu Sans Mono** (livre, com acentos), também usada como reserva para símbolos (✓ ► ▸) no jogo todo |
| Legibilidade | Tamanho fixo | Tamanho adaptado à tela: código com no mínimo ~15 px reais (inclusive em 750×410); **zoom 80–160%** (A−/A+ ou teclas − e +), salvo nas configurações; rolagem vertical e horizontal em vez de encolher; painel TAREFA recolhível |
| Cores | Tudo ciano | Cores por linguagem (Python, JavaScript, Java, C#, SQL): palavras-chave em **negrito**, comentários em *itálico*, textos verdes, números, chamadas de função; nunca só a cor indica algo |
| Linhas | Clique só no texto | Linha inteira clicável (número + código), passar o mouse mostra o foco, setas ↑ ↓ e Enter também funcionam; linha marcada com borda e ícone (► bug, ✓ corrigida) |
| Correções | Botões claros | Lista com teclas 1, 2, 3; erro risca a opção; o terminal diz "× Teste do cliente: falhou" ou "✓ aprovado" e explica o porquê |
| Dica | Não existia | Opcional: mostra o trecho do bug ou risca uma alternativa errada |
| Desistir | Sem confirmação | Pede confirmação |

Regras e pagamento continuam os mesmos (erros reduzem pouco o pagamento; recompensa única).
Testes: PeixeCode aberto e jogado em 1920×1080, 1280×720 e 750×410; 0 erros; 21 testes automáticos passando.

---

## Relatório: telas de capítulo (UI, etapa 1)

| Item | Antes | Agora |
|---|---|---|
| Abertura | Texto centralizado em fundo liso, cada capítulo com o seu código | Componente único (`Core/ChapterCard.cs`) com a arte de abertura; número, título e frase à esquerda, personagem livre à direita; arte aparece em 0,3 s; no máximo 3 s; qualquer tecla ou clique pula |
| Encerramento | Texto centralizado | Arte de encerramento ao fundo; coluna à esquerda com título, frase, resumo, dica e botões (Continuar em ciano); números contam rapidamente; campos sem dado ficam escondidos (sem zeros falsos) |
| Cap. 4 | Caixa de escolha de final no centro | A mesma caixa, dentro da coluna |
| Cap. 6 | Tela "FIM" em texto | Pôr do sol como fundo do resumo, depois das cenas de cada final (os finais diferentes continuam iguais) |
| Proporções | | A arte nunca estica nem corta: faixas escuras nas bordas em 20:9 e 4:3 |

Testes: as 12 telas capturadas em 1920×1080; algumas em 2400×1080, 1440×1080 e 750×410; 0 erros; 21 testes automáticos passando.
Ajustes depois das capturas: arte que não aparecia com o jogo pausado; espaço grande entre título e frase.

Incidente: um teste meu rodou por cima de uma partida do Cap. 6 em andamento e apagou o checkpoint "Andar 2"; ele foi restaurado.
Agora o save é copiado antes dos testes e restaurado depois, e nada é testado com o jogo aberto.

---

## Relatório: 3b (Cap. 1) e sistema de missões

### O que mudou

| Item | Antes | Agora |
|---|---|---|
| Missões secundárias | Só as 2 do bairro, presas ao Cap. 3 | Sistema único (`Core/Missions.cs`) com as **13 missões** do documento: estados bloqueada, disponível, ativa, concluída e dispensada; escolhas e amizade com NPCs salvas; recompensa nunca dada duas vezes; "Novo jogo" zera tudo |
| Diálogos | Balões soltos em cada capítulo | Caixa de diálogo reutilizável (`Core/Dialogue.cs`): retrato, nome, texto letra por letra, escolhas (também pelas teclas 1 a 9), escolha múltipla, cartão de oferta de missão (objetivo e recompensa antes de aceitar) e aviso "Nova missão / Missão concluída" |
| Aprovação no Cap. 1 | Mensagem de "aprovado" e fim | Convite para **entrevista** na Latido S.A.: sala de entrevista com a Renata (RH) atrás da mesa e o Polvo (TI) ao lado do arquivo; El Gato de camisa e gravata na cadeira |
| Missão "Currículo impossível" | | 3 habilidades, o projeto que abre o portfólio, ser sincero ou exagerar (exagerar = pergunta extra), 3 perguntas de lógica do Polvo com dica e nova tentativa ao errar. Sempre termina contratado; depois volta para a comemoração original no quarto |
| Missão "Antes de desistir" | | Depois de 2 currículos, ao fechar o celular, a mãe liga (pode recusar). Pausa para comer baixa a frustração; falar do medo também ajuda; encerrar não pune |
| Tela de fim do Cap. 1 | | Mostra como foi a entrevista (sincero ou exagerou) e acertos de lógica de primeira |

### Testes

- 21 testes automáticos passando (3 novos: catálogo das 13 missões; estados só andam para frente e recompensa só uma vez; dispensa, escolhas e amizade sobrevivem ao recarregar e "Novo jogo" zera).
- Entrevista e ligação da mãe jogadas no Play com respostas automáticas (só no Editor), conferidas por captura: 0 erros.
- Ajustes feitos depois das capturas: caixa de diálogo mais baixa (cobria os personagens), escolhas em ordem de cima para baixo, aviso de missão no topo, dica "[E]" do quarto escondida na entrevista.

### Pendências

- Sem playtest manual (as telas foram jogadas por script).
- As recompensas que valem em outros capítulos (conversa diferente no escritório, dicas nos freelas) entram junto com 3c e 3d.
- As 2 missões do bairro do Cap. 3 continuam no sistema antigo do Cap. 3.

---

## Relatório: Identidade MIAU.EXE

| Item | Antes | Agora |
|---|---|---|
| Nome do jogo | El Gato: Game Over | **MIAU.EXE — A Vida de um Dev** (nome do projeto, janela, créditos). El Gato segue como apelido do protagonista e Gato de Telhado como o jogo dele |
| Menu | Quarto escurecido, título em texto, gato e BIP soltos, capa à direita | Arte oficial do menu, logo e botões na área livre à esquerda. O menu escala pela altura: cabe em 16:9, 20:9 e 4:3 |
| Ícone | Padrão da Unity | Ícone do El Gato com fone |
| Divulgação | | Capas horizontal e vertical em `Divulgacao/` (fora do jogo) |
| Assets novos importados | | 8 NPCs, El Gato discutindo, El Gato de camisa sentado, sala de entrevista, sala do chefe, escritório à noite (`Assets/_Game/Art`), prontos para 3b e 3c |

**Atenção:** com o nome novo, no PC (Linux e Windows) o save começa do zero nas builds (decisão confirmada). No Android não muda.

Testes: menu capturado em 1920×1080, 2400×1080 e 1440×1080, 0 erros.

---

## Relatório: Entrega 3a (Cap. 3: carreira)

### O que mudou

| Item | Antes | Agora |
|---|---|---|
| Níveis | Estagiário, Júnior, Pleno | + **Sênior** (7 aulas). Duas aulas novas: Java (objetos e comparação) e SQL (consultas) |
| Freelas | Poucos, só Python/JS | **8 freelas novos** em Java e SQL, espalhados pelos níveis |
| Reputação | Não existia | 0 a 5. Freela sem erro: +0,5. Freela com 3+ erros: -0,25. Cada ponto aumenta o pagamento |
| Contrato urgente | Não existia | Um por dia, no topo da lista, paga **+50%**, some se não for feito no dia |
| Meu Jogo | Não existia | App novo no PC: 4 etapas do "Gato de Telhado" (protótipo, mecânica, arte, beta), cada uma com uma pergunta |
| Missões do bairro | Vendedores só vendiam | **Dona Tartaruga** (bug em Python, recompensa: café de graça) e **Papagaio** (SQL com AND/OR, recompensa: 10% de desconto nas peças). Pedem ao entrar na loja; dá para recusar e aceitar outro dia |
| Setup de streamer | Prateleira só decorativa | Loja opcional na PeçaCerta: ring light, microfone, webcam e LED. Com as 4 peças, **o quarto vira o estúdio de streamer** |
| Ligação com o Cap. 4 | Nenhuma | Cada peça do setup: +15 espectadores na primeira live (o chat comenta). Etapas do jogo: + qualidade |
| Desconto | | O checklist "PC NOVO" e o "falta juntar" já mostram os preços com desconto |

### Testes automatizados

18 testes, todos passando (3 novos): dados de setup, etapas e missões bem formados; urgente nunca paga menos;
reputação fica entre 0 e 5; desconto sempre menor e redondo; o urgente não muda no mesmo dia e some depois de feito;
**save antigo sem os campos novos carrega normalmente**. O teste de níveis foi atualizado para o Sênior.

### Testes feitos

- Play no Cap. 3: pedido do Papagaio, missão, desconto aplicado na loja, compra das 4 peças do setup e quarto trocado: tudo conferido por captura, 0 erros.
- Play no Cap. 4 com o setup completo: começa com 69 espectadores (3 + 60 do setup + 6 da cena), 0 erros.
- Ajustes feitos depois das capturas: título do pedido quebrava por cima do texto; "Reputação" quebrava a linha do HUD (agora "Rep.").

### Pendências

- (resolvido) as imagens de 3b e 3c chegaram no pacote MIAU.EXE.
- Sem playtest manual completo do Cap. 3 (as telas novas foram abertas por script).
- 3b e 3c precisam das imagens pedidas: sala de entrevista, entrevistadores (raposa do RH, polvo da TI), El Gato de camisa e gravata;
  colegas (Coruja, Capivara, Rato), sala do chefe, escritório à noite, El Gato discutindo.

### Arquivos

- Alterados: `Chapter3/{GameData,Progress,ComputerUI,Chapter3Director}.cs`, `Chapter4/Chapter4Director.cs`, `Core/GameTuning.cs`,
  `Tests/EditMode/GameLogicTests.cs`, cena `Chapter3` (arte do quarto de streamer ligada)

---

## Relatório: Entrega 2 (continuidade)

### O que mudou

| Item | Antes | Agora |
|---|---|---|
| Checkpoints | Só valiam com o jogo aberto | Salvos de verdade: Cap. 2 (início de cada dia), Cap. 4 (início de cada live), Cap. 5 (cada fase da fuga), Cap. 6 (andar 1, andar 2, topo). "Continuar" retoma de onde parou, com dinheiro, gritos, peixinhos etc. |
| Menu "Continuar" | Mostrava só o capítulo | Mostra o ponto: "Cap. 2 · Dia 2", "Cap. 5 · 680 m" |
| "Novo jogo" | Apagava direto | Pede confirmação e explica o que será apagado (capítulos desbloqueados continuam) |
| Refazer o Cap. 4 | Sobrescrevia o final da campanha | Se o novo final for diferente, o jogo pergunta qual seguir nos Caps. 5 e 6 |
| Telas de fim de capítulo | Texto simples | Tela padrão para todos: capítulo, resultado, painel com resumo das escolhas e números, teaser do próximo, botões Continuar / Jogar de novo / Menu |
| Terminar um capítulo | Só desbloqueava ao entrar no próximo | Desbloqueia o próximo na hora e faz o "Continuar" apontar para ele |
| Jogar de novo o Cap. 3 | Apagava o progresso direto | Pede confirmação |
| Finais vistos | Não eram registrados | Registrados (base para a galeria de finais da Entrega 7) |
| **Bug de economia** | Pagamento mínimo dos freelas era 40%: errando muito, o dinheiro não dava para as peças (travava o Cap. 3) | Mínimo 70% e penalidade de 10% por erro: no pior caso sobra dinheiro para todas as peças. Garantido por teste |

### Testes automatizados (novos)

15 testes de EditMode em `Assets/_Game/Tests/EditMode/GameLogicTests.cs`, todos passando:
conteúdo (freelas, aulas, terminais, vagas), economia (pior caso compra todas as peças, pagamento nunca abaixo do mínimo,
mais erros nunca pagam mais), energia e dinheiro, recompensa nunca contada duas vezes, save e load,
desbloqueio de capítulos, checkpoint (ida e volta, apagado ao terminar, ignorado em outro capítulo), finais e dificuldade.
Os testes fazem backup do seu save antes e restauram depois.

Para rodar: Unity > Window > General > Test Runner > EditMode > Run All.

### Arquivos

- Novos: `Core/ChapterEnd.cs` (tela de fim + confirmação), `Scripts/ElGato.asmdef`, `Tests/EditMode/*`
- Alterados: `Core/{GameSave,GameTuning,MainMenuDirector}.cs`, `Chapter3/ComputerUI.cs`, diretores dos Caps. 1 a 6

### Testes feitos

- Os 15 testes automatizados: todos passaram.
- "Continuar" testado nos Caps. 2, 4, 5 e 6 a partir de um checkpoint salvo: todos retomam no ponto certo, sem erros.
- Confirmação do "Novo jogo", escolha de final ao refazer o Cap. 4 e telas de fim (Caps. 1 e 4) conferidas por captura.
- As cenas abertas no Play: 0 erros.

### Pendências

- Sem playtest manual.
- Caps. 1 e 3 não têm checkpoint no meio (o 1 é curto; o 3 já salva tudo a cada ação).

---

## Relatório: Entrega 1 (base visual e controles)

### O que mudou

| Item | Antes | Agora |
|---|---|---|
| Duas luas no Cap. 5 | A lua fazia parte do céu repetido e aparecia duas vezes | Lua apagada do céu e recortada como peça única, fixa no céu (`Run_Moon.png`) |
| Rosto duplicado no chefão | O sprite da IA Central ficava por cima do rosto pintado na sala | O rosto pintado é o chefão: luz vermelha pulsando, pisca ao levar dano, apaga no final ruim, vira a sala restaurada no final bom |
| Terminal do chefão | Retângulo azul genérico | Console desenhado no estilo da sala: base de metal, faixa de aviso, tela inclinada com código, LED piscando |
| HUD da loja (Cap. 3) | Painel "PC NOVO" cobria o letreiro da PeçaCerta | Checklist completo só em casa; na rua e nas lojas vira uma linha no painel de status |
| Vendedor escondido | O gato parava na frente do papagaio | O ponto do balcão fica à esquerda do vendedor |
| Live (Cap. 4) | Chat cobria 1/3 da tela e a placa AO VIVO | Chat menor no canto inferior direito, tela compartilhada menor, BIP sobre a mesa |
| Balão do chefão | Ficava em cima do objetivo no topo | Fala ao lado do rosto |
| Sombras | Personagens pareciam adesivos no fundo | Sombra suave nos pés (gato, chefe, guardas, corrida); some quando ele senta ou deita |
| Dicas de interação | Em telas largas (20:9) subiam por cima do HUD | Ficam sempre abaixo da faixa do HUD e dentro da tela |
| Controles | Cada capítulo lia o teclado do seu jeito; E funcionava com o jogo pausado | Tudo passa por `Controls`; nada responde com a pausa aberta |
| Números do jogo | Espalhados em cada capítulo | Centralizados em `GameTuning` (dificuldade, corrida, chefão, guardas, BIP) |

### Arquivos

- Novos: `Core/GameTuning.cs`, `Core/Controls.cs`, `Art/Run_Moon.png`
- Alterados: `Core/{UIKit,Fx,SpeechBubble}.cs`, `Chapter1/{CatController,Chapter1Director}.cs`,
  `Chapter2/{Chapter2Director,Minigame,...}.cs`, `Chapter3/Chapter3Director.cs`, `Chapter4/{Chapter4Director,ChatFeed}.cs`,
  `Chapter5/Chapter5Director.cs`, `Chapter6/{Chapter6Director,Guard,TerminalQuiz}.cs`, `Art/Run_City.png` (lua removida), cena `Chapter5`

### Testes feitos

- As 7 cenas abertas no Play: 0 erros, 0 avisos.
- Capturas em 1920×1080, 20:9 (2400×1080) e 4:3 (1440×1080): menu, Cap. 1, 3, 4 e 5.
- Chefão: rosto único, terminal novo e ataques conferidos por captura.

### Pendências e limitações

- Sem playtest manual nesta entrega (os testes foram automáticos).
- Em telas 20:9 a câmera mostra menos altura do cenário (o topo do quarto fica cortado). Aceitável, mas dá para revisar.
- "Fontes pixeladas" das capturas antigas: em 1080p o texto está nítido; a impressão vinha de prints reduzidos para 1280×720.
- Animar elementos do ambiente (monitores, ventoinhas) ficou para a Entrega 6 (polimento).

### Próximo passo

Entrega 2: continuidade (checkpoints salvos, confirmações, resumo de fim de capítulo e primeiros testes automatizados).

---

## Modo extra: Carreira Freelancer

Em **Extras → Carreira freelancer**, liberada depois de ver qualquer final do Cap. 6. Usa o quarto, a rua, a PeçaCerta, o mercadinho e o PeixeOS do Cap. 3, sem história e sem fim.

| Sistema | Como funciona |
|---|---|
| Save próprio | Fica separado da campanha: não mexe no "Continuar", nos checkpoints nem no Cap. 3 da história |
| Clientes | Os freelas voltam todo dia (os feitos hoje reaparecem amanhã); o urgente do dia continua pagando +50% |
| Cargo | Júnior → Pleno (R$ 1.500 ganhos) → Sênior (R$ 5.000) → Lenda (R$ 12.000). Cada cargo paga mais: x1,0 / x1,3 / x1,7 / x2,2. Subir de cargo dá aviso com fanfarra |
| Upgrades do PC | As 5 peças da PeçaCerta viram upgrades: cada uma dá +10% no pagamento, para sempre |
| Aluguel | A cada 3 dias: R$ 40 + R$ 30 por cargo |
| Estudo | Continua liberando freelas de nível maior |
| Recordes | Maior cargo, maior total ganho e mais dias ficam salvos à parte |
| Conquistas novas | "Carreira solo" (Pleno), "Lenda dos freelas" (Lenda), "Boleto em dia" (30 dias). Agora são 24 |
| Menu | "Carreira freelancer" continua a carreira (mostra dia, cargo e dinheiro); "Nova carreira" recomeça, com confirmação |

Testes: carreira aberta pelo menu, abertura e HUD capturados, subida para Pleno (pagamento x1,43 com 1 peça), PeixeOS e PeixeJobs mostrando o cargo, dormir até o dia 3 (aluguel de R$ 70 cobrado, freelas de volta), menu com a carreira salva e a grade de 24 conquistas; 0 erros; 28 testes automáticos. A carreira de teste foi apagada e o seu save conferido igual ao de antes.

---

## Guarda-roupa do El Gato

As 16 imagens do GPT chegaram completas: 15 acessórios e o fundo do guarda-roupa. Estão em `Assets/_Game/Resources/Outfit/`, com as sobras cortadas.

| Parte | Como ficou |
|---|---|
| Tela | **Extras → Guarda-roupa**: fundo próprio (`Room_Closet`), El Gato no tapete vestindo a roupa, três lugares à esquerda (Cabeça, Rosto, Pescoço) e as peças do lugar à direita. Clique numa peça para vestir; com teclado ou controle, ◀ ▶ troca a peça; "Trocar pose" mostra a roupa em 6 poses |
| Em todo o jogo | A roupa aparece no El Gato em todos os capítulos, em todas as poses: 25 poses do El Gato e 6 quadros da corrida. Os acessórios seguem o gato quando ele vira, pisca ou some |
| Encaixe | Medi em cada pose o topo da cabeça, o olho e o pescoço; os olhos foram conferidos por medição automática. O GPT desenhou as peças de frente e o gato é de perfil, então óculos e gravatas são estreitados. O capacete e o chapéu de festa perderam a alça do queixo. Na pose de streamer, o fone novo não aparece (ele já usa um) |
| Desbloqueio | Peça ganha fica para sempre (um novo jogo não tira). Ao ganhar, aparece o aviso "Novo acessório" com a dica de onde vestir |

Como ganhar cada peça:
- Boné de dev: já vem com você.
- Gorro de lã: termine o Cap. 1.
- Crachá: termine o Cap. 2.
- Óculos de nerd: termine o Cap. 3.
- Fone gamer RGB: termine o Cap. 4.
- Gravata: missão da entrevista.
- Cachecol: despedida da Renata.
- Gravata-borboleta: final bom.
- Visor hacker: final secreto.
- Chapéu de festa: 1000 m na corrida infinita.
- Chapéu de mago: código secreto do menu.
- Óculos escuros: R$ 3.000 ganhos na Carreira Freelancer.
- Capacete de obra: chegar a Sênior na carreira.
- Coroa de papelão: chegar a Lenda na carreira.
- Medalha de ouro: todas as outras conquistas.

Testes: guarda-roupa capturado no menu (3 lugares, poses Feliz, Vitória e Digitando), roupa conferida no Cap. 3 (Carreira) e na corrida do Cap. 5; 0 erros; 29 testes automáticos (novo: peças ganhas ficam, só veste o que tem, uma peça por lugar). A carreira e o recorde de teste foram apagados e o seu save conferido igual.

---

## Modos extras: Torre infinita e Arena do chefão (+ artes do GPT)

As 21 imagens de [PROMPT_GPT_EXTRAS.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-artes-gpt/references/PROMPT_GPT_EXTRAS.md) chegaram completas e estão em `Resources/Icons`, `Resources/Modes` e `Resources/Outfit`.

| Parte | Como ficou |
|---|---|
| Menu | **Extras** agora tem: Guarda-roupa, **Modos extras**, **Recordes**, Finais, Galeria e Créditos. Em **Modos extras** ficam a Corrida infinita, a Carreira freelancer, a Torre infinita e a Arena do chefão. Usa os ícones novos do GPT |
| Torre infinita | Liberada depois de ver qualquer final. Um andar de furtividade atrás do outro, com os dois layouts do Cap. 6 (os mesmos testados na história, então dá para passar). A partir do andar 3, o andar pode vir espelhado e usa uma das 5 artes: as 2 salas de servidores mais os 3 andares novos (arquivo, refrigeração e laboratório). Os robôs ficam 2,5% mais rápidos por andar, até no máximo +15%. São 12 terminais novos com código (Python, JS, C#, Java). Você tem 3 vidas e ser pego recomeça o andar. Guarda o recorde de andares. Tem tela de abertura própria |
| Arena do chefão | Só a luta final contra a IA, com cronômetro (o tempo só corre durante a luta e para nos diálogos e terminais). Perder recomeça a fase. Guarda o melhor tempo e o número de vitórias. Tem tela de abertura própria |
| Recordes | Uma tela só com: corrida, carreira, torre, arena, guarda-roupa e conquistas |
| Guarda-roupa | 6 peças novas, desenhadas de perfil (encaixam melhor) |
| Conquistas | "Alpinista" (10 andares) e "Rei da arena". Agora são 26 |

Como ganhar as peças novas:
- **Bandana:** 5 andares na Torre.
- **Máscara de herói:** 10 andares.
- **Antenas do BIP:** 15 andares.
- **Auréola:** vencer a Arena.
- **Monóculo:** vencer a Arena em menos de 4 minutos.
- **Cordão de ouro:** R$ 10.000 na Carreira.

Nada disso mexe na campanha: sem checkpoint e sem mudar o "Continuar".

Testes: menu de modos e recordes, abertura da Torre, andares 1, 3 (espelhado), 4 (refrigeração, espelhado) e 5 (laboratório), abertura e luta da Arena com o cronômetro, tela de fim; 0 erros; 30 testes automáticos (novo: modos fora da campanha, terminais da torre bem formados, bandana aos 5 andares). Save conferido igual.

Prontas, mas ainda sem modo: `Open_Daily` (Desafio diário), `Collect_GoldFish` (peixinhos escondidos) e `Secret_Bug` (contratos secretos), para a próxima etapa.

Builds: o APK foi gerado de novo depois da queda do PC (263 MB, 11:25), com a Carreira e o guarda-roupa. Ainda não tem a Torre nem a Arena.

---

## Desafio diário, peixinhos dourados e contratos secretos

| Parte | Como ficou |
|---|---|
| Desafio diário | Primeiro item de **Extras ▸ Modos extras**, liberado depois do final. Todo dia (pela data) sorteia um desafio, igual para todo mundo: correr X m (300 a 1000), subir X andares da torre (3 a 7) ou vencer a arena abaixo de um tempo (4:00 a 6:00). O painel mostra a arte do GPT, o desafio de hoje e a sequência. Cumprir conta uma vez por dia; fazer dias seguidos aumenta a **sequência**, e pular um dia zera. "Jogar de novo" continua valendo como desafio |
| Peixinhos dourados | São **18** no total: 15 escondidos nos cenários (quarto, entrevista, escritório de dia e de noite, sala do chefe, reunião, rua, PeçaCerta, mercadinho, quarto de live, quarto dominado, torre, servidores) e 3 na corrida do Cap. 5 (aos 250, 600 e 950 m, maiores, com coroa e brilho branco pulsando). Pega-se encostando ou clicando |
| Contratos secretos | São **6 bugs** escondidos: quarto, escritório à noite, PeçaCerta, quarto dominado, torre e estúdio do epílogo. Encostar abre um terminal com uma pergunta de código mais difícil; acertar esmaga o bug. Errar deixa o bug lá para tentar de novo |
| Funciona em tudo | Os itens são colocados pela **arte do cenário**, então aparecem em qualquer cena que mostre aquela sala (campanha, Cap. 3 da carreira etc.). Achado fica para sempre, mesmo num jogo novo |
| Avisos | Aviso no alto da tela: "Peixinho dourado 3/18", "Bug esmagado 1/6", "Desafio diário cumprido" e "Novo acessório" |
| Recordes | Ganham as linhas **Desafio diário** (melhor sequência e total) e **Coleção** (peixinhos e contratos) |
| Conquistas | "Rotina de dev" (7 dias seguidos), "Pescador" (todos os peixinhos) e "Caça-bugs" (todos os contratos). Agora são 29 |

Testes: painel do desafio no menu, recordes, peixinhos e bug no quarto (Carreira), pegar o peixe (aviso 1/18), contrato secreto aberto, peixe da corrida; 0 erros; 32 testes automáticos (novo: coleção bem posicionada e lembrada; mesmo desafio no mesmo dia, sequência de dias seguidos que zera ao pular). Dados de teste apagados e save conferido igual.

Esperando o GPT ([PROMPT_GPT_TORRE.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-artes-gpt/references/PROMPT_GPT_TORRE.md)): caixas, terminal, robôs e andares próprios da torre, tela do elevador e telas de fim.

---

## Artes próprias da Torre e da Arena

As 14 imagens de [PROMPT_GPT_TORRE.md](https://github.com/LeonardoGranadier/miau-exe-skills/blob/main/skills/miau-artes-gpt/references/PROMPT_GPT_TORRE.md) chegaram completas e estão em `Resources/Modes`.

| Parte | Antes | Agora |
|---|---|---|
| Andares | 5 artes | **8 artes**: servidores, segurança máxima, arquivo, refrigeração, laboratório, **fábrica de robôs**, **cofre de senhas** e **jardim suspenso** (linha do chão conferida) |
| Caixas para se esconder | Caixa de papelão da corrida | Caixote de servidor, caixote congelado ou contêiner de laboratório, conforme o andar. O caixote de servidor também entrou no Andar 2 da campanha |
| Terminal | Desenhado por código | O terminal pintado, que fica **verde com cadeado aberto** depois de hackeado. Vale na torre e nas janelas de código do chefão (campanha e arena) |
| Robôs | Iguais em todo andar | Clássico nos servidores e no arquivo; **gelo** na refrigeração; **laboratório** no laboratório e no jardim; **elite dourado** na segurança máxima, na fábrica e no cofre. Como o GPT desenhou uma pose só, os robôs novos andam gingando em vez de trocar de quadro |
| Entre andares | Texto "ANDAR N" | Tela do **elevador** subindo ("SUBINDO... ANDAR N", nome do andar) |
| Fim da Torre e da Arena | Texto no escuro | Telas pintadas: o gato cercado pelos robôs, e a vitória na frente da IA calma. O texto fica num painel escuro à esquerda |

Ajuste feito depois das capturas: os robôs novos estavam afundados no chão (ponto de apoio no meio); agora usam o mesmo apoio nos pés do robô antigo.

Testes: tela do elevador, andares de gelo, laboratório, fábrica, cofre e jardim (com espelhamento), terminal hackeado, as duas telas de fim; 0 erros; 32 testes automáticos. Save conferido igual.

---

## Live sem fim e dificuldade Sênior

| Parte | Como ficou |
|---|---|
| Live sem fim | Em **Modos extras**, liberada depois do final. As lives se seguem com os mesmos pedidos ao BIP (embaralhados), escolhas do que mostrar, reclamações do chat, moderação a cada 3 lives, patrocínio e doações. A cada live o público inicial cresce com os inscritos e a qualidade. **A raiva do BIP continua de uma live para a outra** (esfria um pouco entre elas): gritar traz audiência, mas se o BIP surtar a maratona acaba. Depois de cada live dá para fazer outra ou encerrar. O recorde é de inscritos e de lives seguidas. Nesse modo os inscritos crescem o dobro |
| Dificuldade Sênior | Quarta opção, liberada depois de ver um final (em Opções e no Pausa, depois do Difícil). Usa os valores do Difícil e piora: robôs 27% mais rápidos e com lanterna mais longa, corrida 22% mais rápida com obstáculos mais próximos, avisos do chefão mais curtos, minijogos mais apertados, e **todos os terminais com 25 s** (barra de tempo; acabar o tempo conta como erro). Um Sênior salvo sem estar liberado vale como Difícil |
| Opções | A linha de dificuldade explica cada nível e mostra "Sênior: termine o jogo" enquanto estiver trancado |
| Desafio diário | Agora também pode sortear a Live sem fim: juntar 40 a 100 inscritos |
| Conquistas | "Influencer" (150 inscritos na Live sem fim) e "Sênior de verdade" (terminar o jogo no Sênior). Agora são 31 |

Testes: Live sem fim com escolhas automáticas (explicando: lives seguem e inscritos sobem; gritando: o BIP surta na 1ª live e aparece a tela de fim com a dica), Sênior nas opções, terminal com barra de tempo; 0 erros; 34 testes automáticos (novo: Sênior só depois do final e mais difícil que o Difícil, terminar no Sênior conta; live sem fim é modo extra e entra no desafio diário). A sua dificuldade (Fácil) e o save foram conferidos iguais.
