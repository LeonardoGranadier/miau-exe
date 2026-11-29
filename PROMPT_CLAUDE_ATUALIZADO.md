# MIAU.EXE — Integração de identidade, NPCs e etapas 3b/3c

Claude, continue as alterações em andamento no projeto existente. O nome oficial do jogo é **MIAU.EXE — A Vida de um Dev**. Este pacote complementa o plano mestre anterior; não substitua nem reinicie o trabalho já realizado.

## 1. Identidade visual

- Atualize o nome nas interfaces e metadados do jogo, preservando o apelido do protagonista e o jogo fictício Gato de Telhado.
- Use `identidade/logo.png`, `identidade/menu_principal.png` e `identidade/icone.png`. Posicione o logo e os botões do menu na área livre à esquerda.
- Reserve `divulgacao/capa_horizontal.png` e `divulgacao/capa_vertical.png` para divulgação.

## 2. NPCs e missões

Leia integralmente `MIAU_EXE_NPCS_E_MISSOES.md`, incluído neste pacote. Integre as 13 missões secundárias e os diálogos definidos, usando o sistema de progressão e salvamento existente. Reutilize os personagens abaixo; não crie duplicatas de Renata ou Nestor.

| Personagem | Arquivo |
|---|---|
| Nestor, coruja dev sênior | `npcs/nestor_dev_senior.png` |
| Pip, sapo estagiário | `npcs/pip_estagiario.png` |
| Renata, raposa do RH | `npcs/renata_rh.png` |
| Rafa, guaxinim gerente | `npcs/rafa_gerente.png` |
| Dona Marta, mãe | `npcs/dona_marta_mae.png` |
| Polvo da TI | `npcs/polvo_ti.png` |
| Capivara, colega | `npcs/capivara_colega.png` |
| Rato, colega | `npcs/rato_colega.png` |

## 3. Etapa 3b — Capítulo 1: entrevista

| Asset | Arquivo |
|---|---|
| Sala de entrevista | `cenarios/sala_entrevista.png` |
| Renata, RH | `npcs/renata_rh.png` |
| Polvo, TI | `npcs/polvo_ti.png` |
| El Gato sentado de camisa e gravata | `personagens/el_gato_entrevista_sentado.png` |

Integre a sala à sequência de candidatura e entrevista do Capítulo 1. Posicione os entrevistadores de modo coerente com a mesa e o protagonista na cadeira, respeitando âncoras, escala, ordem de desenho e transparência. Use as perguntas de entrevista e os testes de lógica da etapa planejada; preserve o progresso e a aprovação já implementados.

## 4. Etapa 3c — Capítulo 2: escritório

| Asset | Arquivo |
|---|---|
| Nestor, coruja | `npcs/nestor_dev_senior.png` |
| Capivara | `npcs/capivara_colega.png` |
| Rato | `npcs/rato_colega.png` |
| Sala do chefe | `cenarios/sala_chefe.png` |
| Escritório à noite | `cenarios/escritorio_noite.png` |
| El Gato discutindo | `personagens/el_gato_discutindo.png` |

Integre os colegas ao escritório e os diálogos às tarefas do capítulo. Use a sala do chefe nas conversas privadas e a versão noturna nas horas extras. O cenário noturno mantém o posicionamento do escritório original; reutilize as interações e colisões existentes. Use a pose de discussão nos momentos de confronto verbal.

## 5. Regras e validação

- Inspecione a estrutura real do projeto e adapte os caminhos à convenção existente.
- Preserve alterações em andamento, funcionalidades e saves. Não substitua arquivos sem necessidade.
- Mantenha cenas 16:9, sprites proporcionais, transparência e pontos de ancoragem consistentes.
- Implemente as etapas separadamente, testando antes de avançar. Confira a navegação, diálogos, objetivos, recompensas e persistência.
- Ao terminar, informe os arquivos alterados, os assets integrados, os testes realizados e eventuais pendências.
