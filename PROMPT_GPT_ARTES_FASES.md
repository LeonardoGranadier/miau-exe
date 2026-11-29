# MIAU.EXE: pedido de artes exclusivas por fase e andar

Cole a **seção 1** uma vez no começo da conversa com o GPT. Depois peça **uma imagem por vez**, colando o bloco de cada uma (seção 3).
Quando o bloco disser "anexe a imagem de referência", anexe o arquivo indicado (eles estão em `Assets/_Game/Art/`).
Salve cada imagem com o **nome de arquivo exato** do bloco, numa pasta só, e me diga o caminho da pasta.

---

## 1. Instruções gerais (cole primeiro)

```
Você vai criar cenários para MIAU.EXE — A Vida de um Dev, um jogo 2D cartoon de PC e celular.
Estilo obrigatório em TODAS as imagens: cartoon 2D com contornos escuros e grossos, cores chapadas com sombras suaves,
paleta noturna roxa/azul-marinho com luzes quentes (laranja, amarelo) e luzes de tela (ciano), igual às imagens de referência
que eu anexar. Visão lateral (como um jogo de plataforma), câmera reta, sem perspectiva de cima.

Regras técnicas de TODAS as imagens:
- Tamanho exato 1672 x 941 pixels (16:9), formato PNG.
- SEM personagens, SEM pessoas, SEM animais, SEM robôs andando: só o cenário. Os personagens são colocados pelo jogo.
- SEM textos, letreiros legíveis, logos ou marcas reais. Placas podem ter só ícones ou rabiscos ilegíveis.
- SEM interface (barras, botões, números).
- Nada importante colado nas bordas laterais.
- Mantenha a linha do chão exatamente na altura que eu indicar em cada pedido, reta e horizontal.
Vou pedir uma imagem por vez. Confirme que entendeu e espere o primeiro pedido.
```

---

## 2. Mapa completo: todas as fases e andares do jogo

| Cap. | Fase / andar / setor | Arte hoje | Pedido |
|---|---|---|---|
| Menu | Menu principal (quarto, gato e BIP) | exclusiva | — |
| 1 | Quarto do El Gato | exclusiva | — |
| 1 | Sala de entrevista (Latido S.A.) | exclusiva | — |
| 2 | Escritório (dia) | exclusiva | — |
| 2 | Escritório à noite (horas extras) | exclusiva | — |
| 2 | Sala de reunião | exclusiva | — |
| 2 | Sala do chefe | exclusiva | — |
| 3 | Quarto (freelancer) | mesma do Cap. 1 | — |
| 3 | Rua do bairro | exclusiva | — |
| 3 | Loja PeçaCerta | exclusiva | — |
| 3 | Mercadinho da Dona Tartaruga | exclusiva | — |
| 3 | Quarto de streamer (setup completo) | exclusiva | — |
| 4 | Quarto de streamer (a live) | exclusiva | — |
| 4 | Quarto dominado (revolta das máquinas) | exclusiva | — |
| **5** | **Região 1: Telhados residenciais** | **compartilhada pelas 5 regiões (só muda a cor)** | **A1, A2** |
| **5** | **Região 2: Centro comercial** | compartilhada | **B1, B2** |
| **5** | **Região 3: Prédios abandonados** | compartilhada | **C1, C2** |
| **5** | **Região 4: Arranha-céus** | compartilhada | **D1, D2** |
| **5** | **Região 5: Torre de transmissão** | compartilhada | **E1, E2** |
| 6 | Base da torre (painel da porta) | exclusiva | — |
| 6 | Andar 1: Sala dos servidores | exclusiva | — |
| **6** | **Andar 2: Segurança máxima** | **mesma do Andar 1** | **F** |
| 6 | Topo: núcleo, chefão fase 1 (desvie) | exclusiva | — |
| **6** | **Topo: chefão fase 2 (janelas de código)** | **mesma da fase 1** | **G** |
| **6** | **Topo: chefão fase 3 (a nova regra)** | **mesma da fase 1** | **H** |
| 6 | Núcleo restaurado (final bom) | exclusiva | — |
| 6 | Estúdio (epílogo, 6 meses depois) | exclusiva | — |

**Total de imagens novas: 13** (10 do Cap. 5 e 3 do Cap. 6).

---

## 3. Pedidos (um por vez)

### Capítulo 5: a fuga pelos telhados (5 regiões × 2 camadas)

Cada região tem **duas imagens**:
- **Camada de fundo (cidade):** céu e cidade distante, opaca, **sem lua** (a lua é separada). O jogo repete a imagem lado a lado, espelhando uma sim e uma não, então as bordas esquerda e direita devem ter a mesma altura de prédios.
- **Camada de telhados (primeiro plano):** PNG com **fundo transparente acima dos telhados**. O topo do chão onde o gato corre fica **exatamente em y = 648 px** (contando de cima). Os telhados e enfeites podem subir até y ≈ 290. Abaixo de 648 vem a fachada do prédio até a borda de baixo. **Sem obstáculos no caminho de corrida** (chaminés, antenas, varais e caixas são objetos do jogo e entram por cima).

Para todas: anexe `Run_City.png` e `Run_Roof.png` como referência de estilo e de posição.

**A1: Região 1, fundo (`Run_City_R1.png`)**
```
Camada de fundo, região "Telhados residenciais": céu noturno roxo com nuvens, bairro residencial distante com prédios baixos,
casinhas, caixas d'água e janelas acesas amarelas. Calmo e acolhedor. Sem lua. Opaca, 1672x941. As bordas laterais com
prédios da mesma altura (a imagem é repetida lado a lado).
```

**A2: Região 1, telhados (`Run_Roof_R1.png`)**
```
Camada de telhados, região "Telhados residenciais": telhados de prédios residenciais de 3-4 andares, com plantas em vasos,
varais com roupas no fundo, caixa d'água, escadas, ar-condicionado. Fundo TRANSPARENTE acima dos telhados.
O piso onde o personagem corre é uma faixa reta e contínua com o topo exatamente em y=648 px, atravessando a imagem inteira.
Abaixo: fachada de tijolos com janelas acesas até a borda inferior. Nada saindo do piso no caminho de corrida.
```

**B1: Região 2, fundo (`Run_City_R2.png`)**
```
Camada de fundo, região "Centro comercial": centro da cidade à noite com lojas, letreiros de neon rosa e ciano (sem texto legível),
outdoors iluminados com ícones de robô (sem texto), luz forte. Sem lua. Opaca, 1672x941, bordas laterais compatíveis.
```

**B2: Região 2, telhados (`Run_Roof_R2.png`)**
```
Camada de telhados, região "Centro comercial": telhados de lojas e galerias, com letreiros de neon apagados nas costas,
dutos de ventilação, claraboias, cabos e caixas de entrega. Fundo TRANSPARENTE acima. Piso de corrida reto e contínuo
com o topo exatamente em y=648 px. Abaixo: fachada de loja com vitrines acesas. Nada no caminho de corrida.
```

**C1: Região 3, fundo (`Run_City_R3.png`)**
```
Camada de fundo, região "Prédios abandonados": bairro esquecido, prédios cinzentos com janelas quebradas e apagadas,
guindastes parados, névoa baixa, poucas luzes. Céu nublado azul-acinzentado. Sem lua. Opaca, 1672x941, bordas compatíveis.
```

**C2: Região 3, telhados (`Run_Roof_R3.png`)**
```
Camada de telhados, região "Prédios abandonados": lajes rachadas com mato crescendo, tábuas, tijolos soltos, grades enferrujadas,
uma impressora velha jogada no canto (só decoração, fora do caminho). Fundo TRANSPARENTE acima. Piso de corrida reto e
contínuo com o topo exatamente em y=648 px. Abaixo: fachada com janelas tapadas por tábuas. Nada no caminho de corrida.
```

**D1: Região 4, fundo (`Run_City_R4.png`)**
```
Camada de fundo, região "Arranha-céus": arranha-céus de vidro altíssimos e frios, azuis, com luzes de aviso vermelhas no topo
e drones pequenos e distantes (pontinhos de luz) no céu. Sem lua. Opaca, 1672x941, bordas compatíveis.
```

**D2: Região 4, telhados (`Run_Roof_R4.png`)**
```
Camada de telhados, região "Arranha-céus": cobertura de arranha-céu com heliponto pintado (sem texto), antenas finas no fundo,
guarda-corpo de vidro, luzes azuis no chão. Fundo TRANSPARENTE acima. Piso de corrida reto e contínuo com o topo exatamente
em y=648 px. Abaixo: fachada de vidro espelhado com reflexo da cidade. Nada no caminho de corrida.
```

**E1: Região 5, fundo (`Run_City_R5.png`)**
```
Camada de fundo, região "Torre de transmissão": a enorme torre de transmissão vista ao longe, no centro-direita, com luzes vermelhas
pulsando, céu avermelhado e ameaçador, cabos e antenas, a cidade escura em volta. Sem lua. Opaca, 1672x941, bordas compatíveis
(a torre não pode tocar as bordas).
```

**E2: Região 5, telhados (`Run_Roof_R5.png`)**
```
Camada de telhados, região "Torre de transmissão": telhados industriais perto da torre, com parabólicas, caixas de energia,
cabos grossos com luz vermelha, grades de segurança. Fundo TRANSPARENTE acima. Piso de corrida reto e contínuo com o topo
exatamente em y=648 px. Abaixo: parede industrial com luzes vermelhas. Nada no caminho de corrida.
```

### Capítulo 6: a torre

**F: Andar 2, segurança máxima (`Room_ServerHall2.png`)**
Anexe `Room_ServerHall.png` (o Andar 1) como referência de layout.
```
Mesma sala da imagem anexa, mesmo enquadramento e mesmas posições, mas no ANDAR 2 "Segurança máxima": mais escura, luz vermelha
de alerta, grades e lasers de segurança nas paredes (só decoração), câmeras no teto, racks de servidores maiores.
Manter EXATAMENTE: o piso com o topo em y=645 px; espaço livre no chão em x≈450, x≈860 e x≈1230 (onde ficam caixas para se esconder);
um terminal de parede na posição x≈1071; uma porta de segurança na direita em x≈1489. 1672x941, sem personagens nem robôs.
```

**G: Núcleo, chefão fase 2 (`Room_Core_F2.png`)**
Anexe `Room_Core.png` como referência de layout.
```
Mesma sala da imagem anexa, mesmo enquadramento, mesmo rosto da IA no centro e mesmas plataformas, mas na FASE 2 da luta:
a IA está danificada e em alerta. Rachaduras nas telas, fumaça saindo dos cabos, faíscas, luzes de alarme laranja e vermelhas
piscando, algumas telas com estática. O rosto da IA continua no mesmo lugar e do mesmo tamanho. 1672x941, sem personagens.
```

**H: Núcleo, chefão fase 3 (`Room_Core_F3.png`)**
Anexe `Room_Core.png` e `Room_CoreRestored.png` como referência.
```
Mesma sala da imagem anexa, mesmo enquadramento, mesmo rosto da IA no centro e mesmas plataformas, na FASE 3 (a reta final):
metade da sala ainda vermelha e ameaçadora, a outra metade começando a ficar azul e verde como na sala restaurada, como se a
nova regra estivesse sendo escrita. Linhas de código ciano subindo pelos cabos. O rosto da IA no mesmo lugar e tamanho, com
expressão mais cansada. 1672x941, sem personagens.
```

---

## 4. Depois de gerar

Mande a pasta com os 13 arquivos. Eu:
- coloco cada região do Cap. 5 com o seu fundo e telhado próprios (sem precisar mais tingir a mesma imagem);
- uso o Andar 2 próprio e o núcleo diferente em cada fase do chefão;
- confiro por captura se a linha do chão, os esconderijos, o terminal e a porta continuam no lugar certo.

Se alguma imagem vier com personagem, texto ou chão em outra altura, peça ao GPT para refazer só aquele detalhe.
