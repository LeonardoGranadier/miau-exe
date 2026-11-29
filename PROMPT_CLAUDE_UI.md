# MIAU.EXE — Reformulação das interfaces e minigames

Você é responsável por implementar a atualização visual e funcional no projeto existente. Analise primeiro a engine, a resolução virtual, os componentes de interface, os seis capítulos, a lógica de missões e o sistema de save. Preserve o conteúdo, os controles, os finais, os recursos e os saves existentes. Não reescreva o jogo inteiro. Faça alterações incrementais e teste cada etapa.

## 1. Telas cinematográficas

Use `Assets/Capitulos/Aberturas/capitulo_N_abertura.png` e `Assets/Capitulos/Encerramentos/capitulo_N_encerramento.png`, N de 1 a 6. O personagem está à direita; reserve a esquerda para a UI. Escale mantendo aspecto 16:9, sem deformar. Em telas estreitas, use letterbox ou ajuste a UI sem cortar texto. Não coloque texto sobre o rosto.

| Capítulo | Abertura | Encerramento |
|---|---|---|
| 1 | Busca de emprego | Aprovação |
| 2 | Primeiro dia no escritório | Demissão |
| 3 | Reconstrução do PC | PC concluído |
| 4 | Live e BIP | BIP misterioso |
| 5 | Fuga nos telhados | Chegada à torre |
| 6 | Torre | Resolução ao amanhecer |

Use os títulos e a numeração reais já existentes no projeto. Renderize título, subtítulo, resultados, conquistas e botões por código; nenhuma estatística deve ser parte da imagem. Preserve os finais alternativos e utilize a arte final neutra apenas como transição de resumo, não como substituição de uma cena de derrota ou de vitória específica.

- Aberturas: identificação do capítulo, título grande, frase curta, indicação de avançar/pular. Fade de 250–400 ms, surgimento suave do título; duração máxima de 3 segundos se automática.
- Encerramentos: título, mensagem narrativa, 3–5 estatísticas relevantes vindas da partida, conquistas ou consequência das decisões, botões Continuar, Jogar de novo e Menu. Em nenhuma hipótese substituir dados ausentes por zeros enganosos; ocultar os campos não registrados.
- Cards com superfície escura semitransparente; texto claro; botão primário ciano. Animação de contagem curta, ignorável. Glitch discreto apenas em cenas BIP com opção de efeitos reduzidos. Não bloquear a navegação durante animações.

## 2. PeixeOS — identidade do computador

Substitua o modal claro genérico por uma janela de sistema operacional próprio, quase em tela cheia, com moldura de monitor e barra de título. Use o wallpaper em `Assets/PeixeOS/desktop_wallpaper.png`. As imagens em `Referencias_UI/` são mockups de direção visual, não telas prontas para interação: recrie controles, textos, ícones, botões e código como elementos reais na engine. Não rasterize o conteúdo dinâmico e não dependa do texto presente nos mockups.

Aplicativos (nomes ficcionais):

| App | Função |
|---|---|
| PeixeCode | Editor e desafios de programação |
| PeixeMail | Mensagens e notificações de clientes |
| PeixeJobs | Vagas e freelances, recompensas e dificuldade |
| PeixeBank | Saldo, pagamentos e histórico fictício |
| PeixeChat | Colegas, clientes e mensagens do BIP |
| PeixeTerminal | Saída dos testes e mensagens simuladas |
| PeixeGit | Histórico e progresso de entregas fictício |

Comece por PeixeCode e PeixeJobs, conectando as missões atuais. Demais aplicativos podem reaproveitar dados existentes; não invente transações reais nem execute comandos de sistema ou código arbitrário fornecido pelo jogador. Use conteúdo local, testes simulados ou validação de respostas predefinidas.

## 3. PeixeCode — prioridade máxima: legibilidade

A captura atual tem letras minúsculas, contraste irregular, espaço desperdiçado e uma única caixa de código. Recrie o layout com barra superior (dia, dinheiro, energia, cargo e reputação), cabeçalho da missão (cliente, linguagem, objetivo), editor central, painel de instrução e terminal/resultados abaixo. Use tamanho adaptativo conforme janela e resolução real. Em 1280×720, referências: corpo 18–20 px, código 20 px, cabeçalho 26 px; em 750×410, mantenha código efetivamente com pelo menos 14 px na tela, preferencialmente 15–16. Controle de zoom independente 80–160%, tamanho configurável e persistente. Se não couber, scroll vertical e horizontal e painel de instruções recolhível; nunca comprima a fonte para caber.

- Fonte monoespaçada JetBrains Mono se já disponível/licenciada, senão fonte mono local legível; preserve acentos. Texto comum com fonte sans-serif limpa.
- Fundo editor #111827, painel #1E293B, texto #F1F5F9, comentário #A8B5C8, ciano #56E2EA, verde #6EE7A3, erro #FF747C; contraste mínimo 4.5:1 para texto normal.
- Destaque de sintaxe por linguagem (Python/JS/etc.), sem usar cor como único indicador; linhas numeradas, espaço de 1.45–1.6 entre linhas, indentação preservada. Área de clique de linha inclui número e código completo. Linha selecionada com borda e ícone.
- Abas com nomes como main.py, app.js; botão Executar/Testar, botão Entregar, dica opcional e desistência com confirmação. Resultados explícitos com rótulos e símbolos (✓ aprovado, × erro), texto legível e explicação curta.
- Suporte mouse, teclado, foco visível, rolagem, navegação de linhas e seleção de alternativas. Não capturar teclas do personagem enquanto modal está aberto. O som deve ser auxiliar, não necessário para compreender feedback.

## 4. Variedade dos minigames e progressão

Implemente modelos reutilizáveis e conteúdo em dados, compatíveis com a máquina de estados existente: identificar bug, escolher correção, completar função, ordenar linhas, revisar lógica, passar testes e refatorar uma solução. Para cada desafio: id, linguagem, dificuldade, enunciado, linhas, respostas válidas, explicação, dicas, recompensa e energia. Use desafios pequenos, reais e revisados, sem respostas ambíguas. Valide a lógica por respostas predefinidas, não execute código de terceiros. Registre tentativa, conclusão e recompensa única para evitar duplicação após replay, save/load ou clique repetido.

Exemplo de missão: média de pesos com lista vazia em Python. Enunciado: a turma não tem alunos e a média divide por zero. Selecione a linha da divisão; escolha tratamento explícito para lista vazia; mostre teste de lista vazia e lista com valores. Defina no enunciado qual retorno o cliente espera. Após erro, explique e permita tentar novamente, sem punir excessivamente iniciantes.

Crie trilhas iniciante/intermediário e desafios opcionais, com dificuldade crescente. Sugestão inicial: 5–8 freelances por faixa, 4–6 desafios de escritório, 3–5 missões opcionais de estudo; não obrigue a fazer todos. Reutilize NPCs e consequências narrativas existentes. Meta de duração, não promessa: 60–90 minutos no caminho principal e 90–150 minutos explorando conteúdo opcional e finais. Ajuste com playtest cronometrado; evite esperas, grinding e bloqueios artificiais.

## 5. Demais interfaces digitais

- Celular: moldura cartoon, hora, notificações, mensagens, vagas em cards grandes, botão de candidatura, feedback de resposta. Use o mockup `celular.png` como inspiração.
- Freelances: cards com cliente, recompensa, energia, dificuldade, objetivo, estado e requisitos; filtros por disponibilidade e linguagem. Use `freelances.png`.
- Entrevistas: retratos de NPCs existentes, balão grande, opções de resposta com espaçamento e foco, feedback narrativo. Use `entrevista.png`.
- Minigames restantes: objetivo visível, instrução curta com exemplo e opção de repetir, progresso/tempo legível, feedback e recompensa claros. Preserve as regras atuais.
- Estenda os componentes compartilhados para pause, configurações, conquistas, chat da live e resumo de missões. Não redesenhe os cenários de gameplay nem altere coordenadas de colisão sem necessidade.

## 6. Sistema visual e áudio

Padronize componentes reutilizáveis: janela, barra de título, card, botão primário/secundário, badge, medidor, tooltip, diálogo, lista e terminal. Fundo navy/roxo, bordas discretas, ciano interativo, verde sucesso e coral erro. Estados normal/hover/foco/pressionado/desabilitado. Use áudio já fornecido (tap, talk, open, close, buzz, chime, fanfare, send, step) com fallback existente; não dependa de novos arquivos de áudio. Controle volume e reduza efeitos visuais em configurações.

## 7. Ordem de entrega e aceitação

1. Inspecionar e documentar componentes atuais, mapear assets e confirmar capítulos reais.
2. Implementar componente de capítulos e validar as 12 artes em todas as resoluções.
3. Corrigir PeixeCode e testar a leitura em 750×410, 1280×720 e 1920×1080; verificar fonte, scroll, acentos, seleção e teclado.
4. Implementar desktop, PeixeJobs, celular e entrevistas a partir dos mockups, mantendo fluxos atuais.
5. Ampliar desafios e integrar progressão/recompensas/saves; testar falha, acerto, desistência, replay e carregamento.
6. Rodar playtest completo dos seis capítulos e finais disponíveis, medir duração, corrigir textos cortados, links de assets faltando, cliques e contraste. Entregar resumo das mudanças, arquivos modificados, testes executados e pendências reais.

Não declare implementação concluída sem verificar o projeto em execução. Não altere finais, equilíbrio econômico ou saves de forma incompatível sem justificar e tratar migração. Priorize legibilidade e funcionamento antes de efeitos decorativos.
