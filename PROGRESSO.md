# El Gato: progresso do plano de evolução

Plano completo: [EL_GATO_PROMPT_CLAUDE.md](EL_GATO_PROMPT_CLAUDE.md). Cada entrega termina com relatório e commit.

## Checklist das entregas

- [x] **Entrega 0: Diagnóstico** (inventário de código, cenas, assets, saves e capturas)
- [x] **Entrega 1: Base visual e controles (P0)**
- [x] **Entrega 2: Continuidade** (checkpoints salvos, confirmações, final do Cap. 4 preservado, telas de fim com resumo, testes automatizados)
- [ ] **Entrega 3: Carreira** (Caps. 1, 2 e 3 expandidos)
- [ ] **Entrega 4: Live** (Cap. 4, vínculo com o BIP, final secreto)
- [ ] **Entrega 5: Ação** (Caps. 5 e 6: regiões, chefão em 3 fases)
- [ ] **Entrega 6: Polimento** (UI, acessibilidade, áudio)
- [ ] **Entrega 7: Extras** (corrida infinita, conquistas, galeria de finais)

## Decisões em aberto

- Nomes dos capítulos: mantidos os atuais por enquanto (o plano sugere outros).
- Final secreto: proposta é a rota "neutra" (mais "Pedir de novo" no Cap. 4). Decidir até a Entrega 4.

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
