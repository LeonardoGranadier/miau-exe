# Áudio — El Gato

Pacote de trilhas instrumentais e efeitos sintetizados especialmente para o jogo. Não incorpora gravações, samples ou músicas baixadas de terceiros. Não há créditos de artistas externos a adicionar por estes arquivos.

## Integração

Copie `Music/` e `Sfx/` para o diretório de áudio esperado pelo projeto, preservando maiúsculas/minúsculas dos nomes. Todos os arquivos são Ogg Vorbis, 44,1 kHz; as músicas são estéreo e os efeitos são mono.

As faixas foram compostas em compassos completos e preparadas para reprodução contínua em loop. Ative o loop no player da engine e teste a transição no ambiente real. Efeitos devem tocar uma vez por evento, sem loop. Ajuste os volumes relativos ao diálogo e à interface.

| Música | Estilo | Duração aproximada |
|---|---|---:|
| menu | Lo-fi calmo | 1:41 |
| quarto | Lo-fi melancólico | 1:47 |
| escritorio | Música de elevador, bossa eletrônica | 1:14 |
| bairro | Cordas dedilhadas e ritmo tranquilo | 1:25 |
| live | Synth eletrônico animado | 1:06 |
| fuga | Chiptune acelerado | 1:07 |
| torre | Ambient de tensão | 1:25 |
| final | Tema alegre | 1:20 |

Efeitos: tap, talk, open, close, buzz, chime, fanfare, send, step. Todos inferiores a um segundo.
