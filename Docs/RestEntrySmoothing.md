# Entrada de descanso mais suave

O ajuste de menor complexidade foi aplicado somente ao subestado RestSide no Animator existente. O clipe RestSideEnter, a pose final, o rig e a trajetória espacial original permanecem intactos.

| Configuração | Antes | Atual |
|---|---:|---:|
| Velocidade de RestSide.Enter | 1 | 0,6489 |
| Blend Idle → RestSide | 0,16 s | 0,24 s |
| Blend Enter → Rest | 0,08 s | 0,28 s |
| Duração bruta do clipe | 1,458 s | 1,458 s |
| Ativação até repouso estável, gravação a 30 fps | 1,567 s | 2,533 s |
| Ativação até repouso estável, execução normal | — | 2,550 s |

A fonte inteira foi amostrada em 858 instantes a 24 fps. A análise focou também os quadros vizinhos 24–132. As 1.260 curvas da entrada têm duas chaves constantes ou 36 chaves de movimento. A descida mais rápida aparece no meio do trecho, seguida de desaceleração já existente. Reduzir a velocidade estende essa aproximação e os blends maiores suavizam as emendas. Não foram necessárias novas poses ou chaves.

Após a primeira prévia a 0,60, a velocidade foi aumentada em 5% para 0,63 e mais 3% para 0,6489, conforme solicitado; os blends permanecem iguais. A velocidade foi alterada no estado Enter, preservando a velocidade de Idle, do loop, da saída e dos outros comportamentos. A expressão de boca fechada continua sendo comandada pela camada facial independente desde a entrada.

## Gravações reais em Play Mode

- [Transição atual — detalhe, MP4](Recordings/RestEntry/RestEntryDetail.mp4)
- [Transição atual — Game View completo, MP4](Recordings/RestEntry/RestEntryFull.mp4)
- [Versão anterior para comparação, MP4](Recordings/RestEntry/RestEntryBefore.mp4)

São seis segundos, 180 quadros a 30 fps, com trecho sentado, entrada completa e permanência na pose final. A prévia técnica mantém o controlador da atividade desativado durante a gravação para deixar o movimento visível. O fluxo completo e as recompensas foram testados separadamente.

O detalhe é um recorte dos mesmos quadros; a câmera do projeto não foi movida. A captura usa os recursos nativos [MediaEncoder](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/media/mediaencoder) do Editor, com passo fixo de captura, restaurado ao terminar. Não é uma medição de desempenho em tempo real.

Prévia ampliada em loop, a partir dos quadros reais; o reinício do GIF é uma repetição da prévia:

![Prévia da entrada suavizada](Recordings/RestEntry/RestEntryPreview.gif)

## Contato e limitações

As trajetórias das patas e do corpo do clipe foram preservadas. A diferença entre as posições das patas no fim da entrada e na pose de repouso da fonte é de até 0,094 unidade Unity; a emenda mais longa acomoda essa diferença.

A sondagem da geometria original encontrou pequenas interseções com a superfície do tapete, inclusive na pose final já aprovada. Nas amostras da fonte, a menor altura chegou a -121,472, com superfície em aproximadamente -121,142; na gravação atual, a menor altura amostrada foi -121,534. A pose final da fonte apresenta interseção de aproximadamente 0,122 unidade Unity. A amostra mínima atual ficou 0,081 unidade abaixo da prévia a 0,60; os instantes amostrados e a mistura das poses variam com a velocidade, portanto não se conclui equivalência de contato entre as velocidades. As curvas e a pose final não foram alteradas. Não se afirma ausência absoluta de penetração geométrica.

Eliminar todo esse contato exigiria alterar poses/apoios ou geometria. Esta revisão preserva a pose final solicitada e o movimento lateral da fonte. A avaliação da naturalidade permanece visual, apoiada nas gravações. Não foi aplicado IK ou criado um novo gesto de deitar.

As medidas são coordenadas do ambiente virtual. O movimento amplo da pata traseira durante a acomodação ocorre também na fonte, com a pata elevada; sua excursão não foi tratada automaticamente como deslizamento no chão.

## Verificação e reprodução

- 36 verificações do fluxo em Play Mode e 10 do modelo de progressão aprovadas.
- Pausa durante a entrada congelou pose, tempo normalizado e expressão; a retomada chegou ao repouso e a saída voltou a Idle.
- Boca fechada, posição/rotação/escala da raiz preservadas e MP4s preparados pelo VideoPlayer do Unity.
- Os 243 transforms originais foram conferidos; sem mudança fixa nem scripts ausentes.
- Sem erro de compilação ou runtime do Petble. A leitura dos MP4s gerou avisos do Windows Media Foundation sobre primárias de cor não especificadas, com fallback. Os PNGs/GIF vêm diretamente da captura; materiais do projeto não foram alterados.
- Play Mode encerrado; Game View, execução em segundo plano, passo de captura e auto-tick restaurados.

O utilitário AgentScripts/RefineRestEntry.cs fica fora de Assets. ConfigureSlowEntry reaplica somente os três valores sobre o Controller existente, fora de Play Mode. Inspect examina curvas/fonte; Record grava a prévia; Validate confere duração, pausa e reprodução. Os dados detalhados e quadros intermediários ficam em Artifacts/RestEntry, ignorados pelo Git.

[Relatório resumido](Validation/RestEntrySmoothing.json). Build de Player e avaliação com participantes não foram executados.
