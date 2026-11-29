# MIAU.EXE — A Vida de um Dev
## Expansão narrativa: NPCs, diálogos e missões secundárias

Documento complementar ao plano mestre de evolução. Integre após consultar a implementação atual; preserve a campanha, os saves e as mecânicas existentes. Os nomes abaixo são sugestões de personagem, e as recompensas devem ser balanceadas com a economia real do jogo.

## 1. Elenco

| NPC | Espécie | Personalidade | Papel na história |
|---|---|---|---|
| Prof. Nestor | Coruja | Experiente, sarcástico, paciente, viciado em café | Dev sênior e mentor |
| Pip | Sapo | Entusiasmado, inocente, atrapalhado | Estagiário e amigo |
| Renata | Raposa | Educada, objetiva, presa à burocracia | Recrutadora do RH |
| Rafa | Guaxinim | Ansioso, organizado, sempre atrasado | Gerente de projetos |
| Dona Marta | Gata cinza | Carinhosa, sincera, orgulhosa do filho | Mãe do protagonista |

O nome comercial do jogo é MIAU.EXE — A Vida de um Dev. El Gato continua sendo o nome interno ou apelido do protagonista até o criador decidir substituí-lo. Gato de Telhado continua sendo o jogo fictício desenvolvido dentro da campanha.

## 2. Missões e diálogos

### Capítulo 1 — Renata: Currículo impossível

ID: `rh_curriculo` | 4–7 min | VagasJá / entrevista

Renata: “Sua experiência é interessante. Só faltam oito anos de experiência para nossa vaga júnior.”

El Gato: “Mas… júnior?”

Renata: “É o que está escrito na planilha.”

Objetivo: selecionar três habilidades reais, organizar um portfólio e responder a três questões de lógica básica. Escolher entre exagerar as qualificações ou apresentar honestamente o que sabe. A honestidade desbloqueia uma conversa de apoio e melhora a reputação; exagerar gera uma pergunta extra de recuperação, sem impedir a contratação.

Recompensa: experiência inicial, entrada na entrevista seguinte e diálogo alternativo no escritório.

### Capítulo 1 — Dona Marta: Antes de desistir

ID: `mae_primeira_ligacao` | 2–4 min | Quarto / celular

Mãe: “Filho, você já almoçou?”

El Gato: “Tô ocupado procurando emprego.”

Mãe: “Então procura depois de comer. Nenhum código compila de barriga vazia.”

Escolha: aceitar uma pausa, conversar sobre o medo de não conseguir emprego ou encerrar a ligação. Cada escolha recebe resposta diferente; nenhuma bloqueia a história. Aceitar a pausa recupera uma pequena parte da energia ou frustração.

### Capítulo 2 — Nestor: O bug que ninguém viu

ID: `mentor_primeiro_bug` | 5–8 min | Baia do escritório

Nestor: “O chefe pediu para corrigir o bug. Ele nem sabe qual é o bug.”

El Gato: “E como descubro?”

Nestor: “Primeiro entende o problema. Depois escreve código.”

Objetivo: ler uma descrição de negócio fictícia, identificar o resultado esperado, comparar três entradas e escolher uma correção simples de lógica. Exibir explicação ao final. Se errar, Nestor dá uma pista; tentar novamente não custa dinheiro.

Recompensa: experiência e desbloqueio de dicas em freelas do capítulo 3.

### Capítulo 2 — Pip: O commit de sexta

ID: `pip_commit` | 4–7 min | Escritório

Pip: “Eu terminei minha primeira tarefa!”

El Gato: “Boa! Você testou?”

Pip: “…Teste é aquele botão de executar?”

Objetivo: ajudar Pip a ordenar quatro etapas de entrega: entender requisito, implementar, verificar casos e revisar. Escolher ajudar ou priorizar a própria tarefa. Ajudar consome tempo do dia, mas melhora relação; recusar permite continuar e Pip tenta solucionar sozinho.

Recompensa: amizade, experiência e mensagem de apoio após a demissão.

### Capítulo 2 — Rafa: Sprint infinita

ID: `rafa_sprint` | 5–8 min | Sala de reunião

Rafa: “Temos dez tarefas, dois dias e uma reunião de três horas.”

El Gato: “Isso não fecha.”

Rafa: “Fecha se você chamar de planejamento ágil.”

Objetivo: organizar tarefas em uma lista limitada por tempo, priorizando valor para o cliente e dependências simples. O jogador decide informar o risco ao gerente ou prometer tudo. A comunicação honesta gera menos frustração no encerramento.

Recompensa: reputação e contatos para contratos posteriores.

### Capítulo 2 — Renata: A reestruturação

ID: `rh_despedida` | 3–5 min | Diretoria

Renata: “Lamento. A empresa decidiu reduzir custos.”

El Gato: “Mas o projeto foi entregue.”

Renata: “Eu sei. E você pode usar isso no portfólio.”

Objetivo: escolher como encerrar o vínculo; recolher a caixa e conversar opcionalmente com os colegas. Não alterar a demissão que encerra o capítulo. As relações mudam as mensagens de despedida e a disponibilidade de contatos no capítulo seguinte.

### Capítulo 3 — Nestor: Mentoria de madrugada

ID: `mentor_freela` | 5–9 min | PeixeOS

Nestor: “Você não precisa saber tudo. Precisa saber como aprender.”

Objetivo: resolver dois exercícios de lógica de dificuldade crescente, consultar uma dica opcional e explicar o resultado selecionando uma alternativa. Desbloquear um contrato adequado ao nível atual.

Recompensa: XP de estudo e ajuda opcional em próximos exercícios; sem exigir que o jogador seja programador.

### Capítulo 3 — Pip: Meu primeiro jogo

ID: `pip_primeiro_jogo` | 6–10 min | Mensagens / PeixeOS

Pip: “Fiz um jogo de pular. Só tem um detalhe: não pula.”

Objetivo: testar uma pequena demonstração fictícia, identificar o comportamento desejado e escolher uma alteração de lógica. Depois, escolher um nome ou uma cor para o personagem do jogo de Pip.

Recompensa: pagamento modesto e um comentário positivo do Pip durante a live.

### Capítulo 3 — Rafa: Cliente indeciso

ID: `rafa_cliente` | 5–9 min | Freelas

Rafa: “O cliente quer a tela simples. E também quer trinta gráficos.”

Objetivo: escolher três requisitos, definir uma entrega mínima e resolver um desafio de priorização. Permitir esclarecer o pedido antes de executar. Recompensar a entrega correta, não apenas a velocidade.

Recompensa: dinheiro e reputação, conforme a economia existente.

### Capítulo 3 — Dona Marta: Dia de descanso

ID: `mae_descanso` | 3–5 min | Quarto / celular

Mãe: “Eu sei que você quer vencer. Mas descansar também faz parte.”

Objetivo: escolher uma pausa ou conversar sobre o projeto. Caso aceite, recuperar energia com a mecânica de descanso existente; caso recuse, a mãe oferece incentivo sem punição moral.

### Capítulo 4 — Pip: Beta ao vivo

ID: `pip_beta` | 4–7 min | Live

Pip no chat: “EU TESTEI! O gato atravessou o telhado, mas eu acredito no projeto!”

Objetivo: testar uma versão beta, receber um relato de bug e decidir entre pedir ajuda educadamente ao BIP ou ignorar o relato. Respeitar as regras de relação com BIP já implementadas.

Recompensa: feedback de qualidade do jogo e reação do chat.

### Capítulo 4 — Dona Marta: Primeira inscrita

ID: `mae_live` | 2–4 min | Chat

Mãe: “Lindo, filho! Só abaixa um pouco o volume.”

Objetivo: responder à mãe e ao chat. Criar pequena cena de humor após a primeira doação fictícia. Manter a mãe como apoio emocional independente da escolha do jogador.

### Capítulo 6 — Epílogo: A vaga dos sonhos

ID: `epilogo_reencontro` | 3–6 min | Estúdio

Chefe buldogue: “Soube que vocês estão contratando. Trouxe meu currículo.”

El Gato: “Experiência com trabalho em equipe?”

Chefe buldogue: “…Estou aprendendo.”

Escolhas: oferecer uma entrevista justa, recomendar outra oportunidade ou agradecer e recusar respeitosamente. Usar o sprite humilde; alterar a fala final conforme a escolha, sem contradizer os diferentes finais da campanha.

Se houver amizade com Pip e Nestor, mostrar mensagens deles comemorando a conquista. Se a rota do BIP impedir o estúdio, apresentar somente os diálogos compatíveis com o desfecho.

## 3. Implementação e integração

- Criar um sistema de missões reutilizável com estados bloqueada, disponível, ativa, concluída e dispensada. Usar IDs estáveis e requisitos de desbloqueio por capítulo.
- Separar conteúdo textual, objetivos e recompensas da lógica de renderização. Reutilizar o sistema de diálogos existente.
- Preservar escolhas e relações no save. Impedir recompensas duplicadas ao recarregar, repetir o diálogo ou voltar ao capítulo.
- Missões secundárias são opcionais: nenhuma deve bloquear a campanha ou exigir grind. Mostrar objetivo atual e recompensa antes de aceitar.
- Não criar telas de programação reais, conexões externas ou comandos de intrusão; todos os desafios são lógica fictícia local.
- Testar cada missão individualmente, a opção de desistir, a conclusão repetida, o carregamento de save e as consequências narrativas.
- Integrar os cinco sprites novos conforme os NPCs se tornarem disponíveis. Quando não houver espaço lógico para uma presença física, usar conversa por celular, chat ou retrato.

## 4. Duração adicional estimada

As 13 missões oferecem aproximadamente 50–90 minutos de conteúdo opcional, dependendo do ritmo do jogador e do balanceamento. Esses valores são estimativas, a validar em playtest, não uma garantia. Elas devem aprofundar o relacionamento com os personagens, além de dar ao jogador objetivos diferentes da campanha principal.
