# MIAU.EXE: artes para os modos extras (mais tempo de jogo)

Cole a **seção 1** uma vez no começo da conversa com o GPT. Depois peça **uma imagem por vez**, colando o bloco de cada uma.
Quando o bloco disser "anexe", anexe o arquivo indicado (eles estão em `Assets/_Game/Art/`, `Assets/_Game/Art/MenuIcons/` ou `Assets/_Game/Resources/`).
Salve cada imagem com o **nome de arquivo exato** do bloco, todas numa pasta só, e me mande o caminho.

**O que já dá para fazer sem arte nova:** desafio diário, arena do chefão, modo live sem fim, missões de NPC pós-jogo, modo difícil "Sênior" e placar de recordes. Eles reaproveitam os cenários que já existem.
As artes abaixo deixam os modos novos com cara própria.

---

## 1. Instruções gerais (cole primeiro)

```
Você vai criar artes para MIAU.EXE — A Vida de um Dev, um jogo 2D cartoon de PC e celular, protagonista El Gato (um gato
cinza de moletom verde-oliva) e o robozinho BIP. Estilo obrigatório: cartoon 2D com contornos escuros e grossos, cores
chapadas com sombras suaves, paleta noturna roxa/azul-marinho com luzes quentes (laranja, amarelo) e luzes de tela
(ciano), igual às imagens de referência que eu anexar.
Regras de TODAS as imagens:
- SEM textos, letras, números, logos ou marcas reais. Placas e telas só com ícones ou rabiscos ilegíveis.
- Siga o tamanho, o fundo (transparente ou não) e as posições que cada pedido indicar.
Vou pedir uma imagem por vez. Confirme que entendeu e espere o primeiro pedido.
```

---

## 2. Lista completa (21 imagens)

| # | Arquivo | Para quê | Prioridade |
|---|---|---|---|
| 1–7 | `Icon_*.png` | Ícones novos do menu | alta |
| 8–10 | `Room_Tower_A/B/C.png` | Andares novos da Torre infinita | alta |
| 11 | `Collect_GoldFish.png` | Peixinho dourado escondido em cada capítulo | alta |
| 12 | `Secret_Bug.png` | Bug secreto que abre os contratos secretos | média |
| 13–15 | `Open_Daily.png`, `Open_Tower.png`, `Open_Arena.png` | Telas de abertura dos modos | média |
| 16–21 | `Acc_*.png` | Mais 6 acessórios para o guarda-roupa | baixa |

---

## 3. Pedidos

### Ícones do menu (1 a 7)
Anexe `Icon_Play.png` e `Icon_Trophy.png` (de `Art/MenuIcons/`) como referência. Acrescente em cada um:
*"Mesmo estilo dos ícones anexos: só a linha branca, traço grosso e uniforme, sem cor, sem sombra, fundo TRANSPARENTE, 512x512, centralizado com margem."*

1. **`Icon_Calendar.png`**: `Ícone de calendário de folha com uma estrela no lugar do dia.`
2. **`Icon_Tower.png`**: `Ícone de torre alta com antena no topo e três janelas empilhadas.`
3. **`Icon_Boss.png`**: `Ícone de rosto de robô bravo dentro de uma tela, com sobrancelhas em V.`
4. **`Icon_Live.png`**: `Ícone de câmera de vídeo com um ponto de "gravando" ao lado.`
5. **`Icon_Shirt.png`**: `Ícone de cabide com um moletom pendurado.`
6. **`Icon_Fish.png`**: `Ícone de peixinho de perfil com um brilho de estrela.`
7. **`Icon_Ranking.png`**: `Ícone de pódio com três degraus e uma coroa em cima do mais alto.`

### Torre infinita (8 a 10)
Anexe `Room_ServerHall.png` como referência de layout. Acrescente em cada um:
*"Mesmo enquadramento e mesmo estilo da imagem anexa, visão lateral, 1672x941, sem personagens e sem robôs. O piso reto com o topo exatamente em y=645 px. O chão entre x=250 e x=1400 totalmente livre (sem caixas, móveis ou objetos no chão: o jogo coloca esconderijos e robôs por cima). Uma porta de segurança fechada na parede direita em x≈1489. Nada de terminal na parede (o jogo coloca)."*

8. **`Room_Tower_A.png`**: `Andar "Arquivo de dados": prateleiras altas com fitas de dados e discos rígidos nas paredes, luz amarela fraca, poeira no ar, cabos pendurados no teto.`
9. **`Room_Tower_B.png`**: `Andar "Refrigeração": paredes de metal azul-claro com gelo nos cantos, ventiladores gigantes girando na parede do fundo, vapor frio, luzes ciano.`
10. **`Room_Tower_C.png`**: `Andar "Laboratório da IA": tubos de vidro com luz verde nas paredes do fundo, telas mostrando ondas e gráficos (sem texto), cabos verdes brilhando no teto, clima de ficção científica.`

### Coleção (11 e 12)
Anexe `Run_Fish.png` (o peixinho comum da corrida) como referência de estilo.

11. **`Collect_GoldFish.png`**
```
Peixinho dourado especial, maior e mais brilhante que o da imagem anexa, com uma coroinha minúscula e brilhos em volta,
visto de lado, nadando para a direita. Só o peixe, fundo TRANSPARENTE, 512x512, centralizado.
```

12. **`Secret_Bug.png`**
```
Um "bug" de computador fofo: um besourinho redondo de pixels roxos e ciano, com olhos grandes e uma pequena falha de
glitch saindo dele. Só o bug, fundo TRANSPARENTE, 512x512, centralizado.
```

### Telas de abertura dos modos (13 a 15)
Anexe `Open_3.png` (de `Resources/Chapters/`) como referência de estilo e de enquadramento. Acrescente em cada um:
*"Mesmo estilo e enquadramento da imagem anexa: 1672x941, a cena ocupando o lado DIREITO, o terço esquerdo escuro e liso (o jogo escreve o título ali). Pode ter personagens. Sem texto."*

13. **`Open_Daily.png`**: `El Gato sentado no computador de manhã, com caneca de café, olhando um calendário na tela com uma estrela marcada; o BIP do lado segurando um relógio.`
14. **`Open_Tower.png`**: `El Gato olhando para cima, na base de uma torre de servidores sem fim que some nas nuvens, luzes vermelhas subindo.`
15. **`Open_Arena.png`**: `El Gato e o BIP em posição de luta, de costas para a câmera, encarando o rosto gigante da IA numa parede de telas vermelhas.`

### Mais acessórios (16 a 21)
**Importante:** desta vez peça os acessórios **de perfil, virados para a DIREITA**, porque o El Gato é desenhado de lado.
Anexe `ElGato_Idle.png` e diga: *"Desenhe só o acessório, sem o gato, visto DE PERFIL virado para a direita, no ângulo da cabeça do gato da imagem anexa. Fundo TRANSPARENTE, 1024x1024, centralizado, ocupando no máximo 80%. Sem texto."*

16. **`Acc_Head_Bandana.png`**: `Bandana vermelha amarrada na testa com as pontas do nó voando para trás.`
17. **`Acc_Head_Halo.png`**: `Auréola de luz ciano flutuando, um anel brilhante visto de lado (elipse fina).`
18. **`Acc_Head_Antenna.png`**: `Tiara com duas anteninhas de robô com bolinhas azuis na ponta, iguais à do BIP.`
19. **`Acc_Face_Monocle.png`**: `Monóculo dourado redondo com corrente fina pendurada.`
20. **`Acc_Face_Mask.png`**: `Máscara de herói preta que cobre só os olhos, com amarração atrás.`
21. **`Acc_Neck_Chain.png`**: `Cordão grosso de ouro com um pingente em forma de pata de gato.`

---

## 4. Antes de me mandar, confira

- Os que pedem fundo transparente aparecem com **xadrez** no visualizador, não com branco. Se vier branco, peça: *"refaça com fundo transparente"*.
- Os andares da torre (8 a 10) têm o **chão livre** no meio e a **porta à direita**. Se vier com caixas ou móveis no chão, peça: *"tire tudo que está no chão do meio"*.
- **Sem texto** em nenhuma imagem.
- Se faltar alguma, mande assim mesmo: eu uso a arte que já existe no lugar e te aviso qual faltou.
