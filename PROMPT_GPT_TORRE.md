# MIAU.EXE: artes próprias da Torre infinita e da Arena

Hoje a Torre e a Arena usam algumas peças emprestadas:
- a caixa de papelão da corrida (Cap. 5) para se esconder;
- um terminal desenhado por código, só com formas simples;
- os 2 primeiros andares iguais aos da história;
- telas de "ANDAR N" e de fim sem imagem, só texto.

Este pedido troca tudo isso por artes próprias.

Cole a **seção 1** uma vez no começo da conversa com o GPT. Depois peça **uma imagem por vez**.
Quando o bloco disser "anexe", anexe o arquivo indicado. Eles estão em `Assets/_Game/Art/` ou `Assets/_Game/Resources/Modes/`.
Salve com o **nome exato** de cada bloco, tudo numa pasta só, e me mande o caminho.

---

## 1. Instruções gerais (cole primeiro)

```
Você vai criar artes para MIAU.EXE — A Vida de um Dev, um jogo 2D cartoon de PC e celular. Protagonista: El Gato
(gato cinza de moletom verde-oliva) e o robozinho BIP. Estilo obrigatório: cartoon 2D com contornos escuros e grossos,
cores chapadas com sombras suaves, paleta noturna roxa/azul-marinho com luzes quentes e luzes de tela ciano, igual às
imagens de referência que eu anexar. Visão LATERAL (como jogo de plataforma), câmera reta.
Regras de TODAS as imagens:
- SEM textos, letras, números, logos ou marcas reais (telas só com rabiscos ilegíveis e ícones).
- Siga o tamanho, o fundo (transparente ou não) e as posições de cada pedido.
Vou pedir uma imagem por vez. Confirme que entendeu e espere o primeiro pedido.
```

---

## 2. Lista (14 imagens)

| # | Arquivo | Para quê |
|---|---|---|
| 1–3 | `Prop_Crate_Server.png`, `Prop_Crate_Ice.png`, `Prop_Crate_Lab.png` | Caixas para se esconder, uma por tipo de andar |
| 4–5 | `Prop_Terminal.png`, `Prop_Terminal_On.png` | O terminal de hackear (normal e já hackeado) |
| 6–8 | `Room_Tower_D.png`, `Room_Tower_E.png`, `Room_Tower_F.png` | Mais 3 andares, para a torre repetir menos |
| 9–11 | `Prop_Robot_Ice.png`, `Prop_Robot_Lab.png`, `Prop_Robot_Gold.png` | Robô guarda com visual de cada andar (veja a observação) |
| 12 | `Card_Elevator.png` | Tela de "ANDAR N" entre um andar e outro |
| 13–14 | `End_Tower.png`, `End_Arena.png` | Telas de fim da Torre e da Arena |

---

## 3. Pedidos

### Caixas para se esconder (1 a 3)
Anexe `Room_ServerHall.png` como referência de estilo. Acrescente em cada um:
*"Só o objeto, visto de lado, fundo TRANSPARENTE, 1024x1024, encostado na parte de baixo da imagem (a base reta na borda de baixo), centralizado. Tamanho de uma caixa onde um gato de pé consegue se agachar atrás: mais larga que alta. Sem personagens, sem texto."*

1. **`Prop_Crate_Server.png`**: `Caixote de metal escuro de transporte de servidores, com cantos reforçados, alças laterais, faixas de aviso amarelas e pretas e uma luzinha azul.`
2. **`Prop_Crate_Ice.png`**: `O mesmo caixote de metal, mas congelado: gelo no topo, pingentes de gelo nas bordas, metal azul-claro.`
3. **`Prop_Crate_Lab.png`**: `Contêiner de laboratório branco e roxo com uma janelinha de vidro mostrando um líquido verde brilhante dentro.`

### Terminal (4 e 5)
Anexe `Room_ServerHall.png`. Acrescente em cada um:
*"Só o objeto, visto de lado (levemente de 3/4), fundo TRANSPARENTE, 1024x1024, base na borda de baixo, centralizado. Altura de um terminal de pé, um pouco mais baixo que um gato em pé. Sem texto."*

4. **`Prop_Terminal.png`**: `Terminal de computador em pé, com coluna fina de metal e uma tela inclinada no topo mostrando linhas de código em ciano (rabiscos), luz vermelha piscando de "bloqueado" e um teclado pequeno.`
5. **`Prop_Terminal_On.png`**: `O MESMO terminal da imagem anterior (anexe-a), igual em formato e posição, mas hackeado: tela verde com um cadeado aberto, luz verde.`

### Mais andares (6 a 8)
Anexe `Room_Tower_A.png` (de `Resources/Modes/`) como referência de layout. Acrescente em cada um:
*"Mesmo enquadramento, mesmo piso e mesma estrutura da imagem anexa: visão lateral, 1672x941, o piso com o topo exatamente em y=645 px, o chão entre x=250 e x=1400 totalmente livre, uma porta de segurança fechada na parede direita em x≈1489. Sem personagens, sem robôs, sem terminal, sem caixas no chão."*

6. **`Room_Tower_D.png`**: `Andar "Fábrica de robôs": esteiras paradas na parede do fundo, braços mecânicos, peças de robô penduradas, luz laranja de solda.`
7. **`Room_Tower_E.png`**: `Andar "Cofre de senhas": parede do fundo coberta de cofres redondos e gavetas de metal, feixes de laser vermelho na parede (só decoração), luz dourada.`
8. **`Room_Tower_F.png`**: `Andar "Jardim suspenso da IA": plantas crescendo entre servidores, cipós com fios, luz verde e rosa, uma janela grande no fundo mostrando a cidade lá embaixo, à noite.`

### Robôs guarda de cada andar (9 a 11)
Anexe `Guard_0.png` (o robô guarda atual).
*"O MESMO robô da imagem anexa, mesma pose, mesmo tamanho, mesmo enquadramento e mesma posição, só mudando as cores e os detalhes. Fundo TRANSPARENTE, mesmo tamanho da imagem anexa (362x497)."*

9. **`Prop_Robot_Ice.png`**: `Versão de gelo: metal azul-claro, gelo nos ombros, olho ciano.`
10. **`Prop_Robot_Lab.png`**: `Versão de laboratório: branco e roxo, olho verde, antena com bolinha verde.`
11. **`Prop_Robot_Gold.png`**: `Versão de elite: dourado e preto, olho vermelho forte, pequenas listras de aviso.`

**Observação:** o robô atual anda com 6 desenhos (Guard_0 a Guard_5). Como a pose desses 3 novos é a de `Guard_0`, eu aplico as cores e detalhes novos por cima da animação que já existe. Se o resultado não ficar bom, uso só a cor de cada andar no robô atual.

### Telas (12 a 14)
Anexe `Open_Tower.png` (de `Resources/Modes/`) como referência de estilo. Acrescente em cada um:
*"1672x941, cena ocupando o lado DIREITO e o terço esquerdo escuro e liso (o jogo escreve ali). Pode ter personagens. Sem texto."*

12. **`Card_Elevator.png`**: `El Gato e o BIP dentro de um elevador de metal subindo, com o painel de botões aceso (sem números), luz piscando, El Gato ajeitando o moletom.`
13. **`End_Tower.png`**: `Fim engraçado: El Gato sentado no chão de um andar da torre, cercado por três robôs guarda com as lanternas apontadas para ele, El Gato sorrindo sem graça; o BIP escondido atrás de uma caixa.`
14. **`End_Arena.png`**: `Vitória: El Gato com o punho para cima e o BIP comemorando, na frente da parede de telas da IA, que agora está azul e calma.`

---

## 4. Antes de me mandar, confira

- Os de fundo transparente (1 a 5 e 9 a 11) aparecem com **xadrez** no visualizador, não com fundo branco.
- Os andares (6 a 8) têm o **chão do meio livre** e a **porta à direita**.
- **Sem texto** em nenhuma imagem.
- Se faltar alguma, mande assim mesmo e me diga qual. Enquanto isso, eu uso a arte atual no lugar.
