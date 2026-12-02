# Torre de Gambiarra

Variante Altura Livre de Torre de Gambiarra. Comece na laje e empilhe até o céu e o espaço. Ao sustentar 12 metros, ganhe uma vida, até o limite de quatro, e desbloqueie **Salvar e encerrar**. A torre pode continuar crescendo. A partida termina ao escolher salvar ou ao perder as vidas.

## Testar agora

Abra `Build/Torre-de-Gambiarra-teste.html` no navegador. O arquivo é autossuficiente e roda offline. Ele usa Matter.js e as mesmas dimensões de peças, imagens e regras da versão Unity. A física roda em motores diferentes, então a mesma jogada pode produzir resultados diferentes entre as duas versões.

A prévia ocupa toda a área da aba do navegador. A trilha tenta tocar ao abrir o menu. Quando o navegador exige interação, clique no menu ou use **Ativar som**. Uma trilha instrumental de 40 segundos toca em loop durante a partida. O botão de som controla a música e os efeitos.

- Arraste na área da torre para mover a peça na horizontal. A guia mostra o eixo da queda.
- A faixa de pouso estima quanto da parte inferior da peça encontra apoio no primeiro contato. Os trechos coloridos têm apoio e os cinza ficam livres. **Bom apoio** indica que a faixa cobre boa parte da peça e alcança os dois lados do centro de massa. A física ainda decide se a torre se sustenta.
- O travesseiro amortece o impacto da peça que pousa sobre ele. Gire o ventilador para transformá-lo em uma peça com dois apoios, na grade e na base.
- Use **Girar 90°** antes da queda. O pneu é circular e só precisa ser posicionado.
- Solte o arrasto para largar a peça. Também é possível usar as setas para mover, **R** para girar e **Espaço** para soltar.
- Use **Base** ou **Home** para voltar à plataforma, **Topo** ou **End** para acompanhar o ponto mais alto, e **↑ / ↓** ou a roda do mouse para ajustar a câmera. Na visão manual, posicione a peça em um espaço livre ao lado da pilha e solte perto da base para reforçar a estrutura.
- Use **Guardar** para colocar a peça atual na reserva e puxar a próxima. Quando a reserva estiver ocupada, **Trocar** alterna as duas peças sem avançar a fila. Guardar e trocar consomem um dos três usos da partida. O atalho é **G**.
- Encontre dois apoios para o banquinho. Cada pé toca a torre separadamente e o vão entre eles permite encaixes diferentes.
- Use a face plana do barril, os dois níveis do degrau e a inclinação da cunha para planejar encaixes. A base inicial é mais larga e as peças são soltas de mais perto da torre para facilitar o início.
- A fila tem 19 objetos empilháveis. A terceira peça é um monitor ou um travesseiro. A fila também inclui perfume e ventilador, com peso, formato e apoios próprios. A base mede 4,35 m de largura.
- A partir da terceira jogada, estabilize uma geladeira deitada ou faça uma ponte com uma prancha apoiada em duas peças diferentes. Cada desafio pode devolver um uso da reserva por partida, até o limite de três.
- A barra acima da pilha enche durante um segundo e meio de estabilidade e volta ao início se a torre balançar. Uma jogada sem quedas atualiza o recorde se superar a altura estável anterior.
- Madeira, metal, tecido e borracha têm sons diferentes, com volume proporcional à batida. O botão **Som ligado** alterna o áudio.
- A tela final mostra a torre no momento do recorde. Use **Repetir sequência** para tentar outra estratégia com a mesma fila de peças, ou **Nova sequência** para sortear uma fila diferente.

Para reempacotar a prévia a partir dos arquivos em `Preview`, rode `node Preview/build.cjs` na raiz deste projeto. Os áudios originais acompanham os assets do Unity e podem ser recriados com `node Preview/make-impact-audio.cjs` e `node Preview/make-menu-music.cjs`. Use `node Preview/make-menu-music.cjs --partida` para recriar a trilha da partida. A licença MIT do Matter.js e a licença SIL OFL da família Barlow acompanham o código. [Barlow e licença](https://github.com/jpt/barlow)

## Unity e ranking global

1. Instale **Unity 6000.6.11f1** com **Web Build Support**. No Unity Hub, abra esta pasta, a que contém `Assets`, `Packages` e `ProjectSettings`. [Download do Unity](https://unity.com/releases/editor/whats-new/6000.6.11f1)
2. Abra `Assets/Scenes/Torre.unity` e clique em **Play**. Os scripts montam a interface e a área de jogo quando a cena é iniciada.
3. Execute `Backend/ranking.sql` no **SQL Editor** do Supabase. Ao usar o banco já conectado, reaplique o arquivo completo para aceitar alturas acima de 15 m e ativar a pontuação por peças. A migração preserva os registros antigos e utiliza a altura registrada para pontuá-los. Em outro projeto, preencha a URL e a chave **Publishable** (`sb_publishable_…`) em `Assets/Resources/Ranking.json`. [Documentação das chaves do Supabase](https://supabase.com/docs/guides/getting-started/api-keys)
4. Jogue duas partidas com apelidos diferentes. Ao fim da partida, o cliente envia a altura e o número de peças da melhor configuração estável. A pontuação soma 1 ponto por centímetro e 25 pontos por peça. O banco guarda os resultados e devolve as dez melhores alturas, com uma entrada por apelido. Sem conexão, os resultados ficam na fila local e uma nova tentativa reutiliza o identificador da partida.

A pontuação é gerada pelo cliente. O banco valida o formato e o intervalo, e as funções de ranking são os únicos pontos de acesso público à tabela. A versão acadêmica não autentica a simulação física.

## WebGL e entrega

No menu do editor, escolha **Torre de Gambiarra → Gerar WebGL**. A saída fica em `Build/WebGL`. Compacte o conteúdo dessa pasta com o `index.html` na raiz do ZIP e envie como projeto **HTML** para o itch.io, com a opção **This file will be played in the browser**. Use a proporção de 3:2 no embed. Depois, abra a página publicada em um segundo navegador e confirme que ela mostra o mesmo ranking global. Entregue o link publicado e o ZIP do código-fonte. [Guia HTML5 do itch.io](https://itch.io/docs/creators/html5)

