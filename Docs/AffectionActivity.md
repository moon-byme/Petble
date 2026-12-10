# Carinho (Affection) — 08/12/2026

Terceira atividade do Petble, sobre a main `20e703b`. Reutiliza a entrada, permanência, comunicação, HUD e progressão existentes. Música e Bola permanecem desativadas. Sem aquisição de webcam/EEG ou dados de participantes.

## Fluxo e configuração

- Shibi solicita Carinho automaticamente após Dar patinha e o intervalo mínimo; a criança também pode solicitar pelo coração, permanecendo **1,75 s**, sem clicar.
- A solicitação apresenta o pictograma e um halo dourado pequeno e achatado no topo da cabeça, entre as orelhas. Durante Carinho, o cursor usa uma variação da mão humana de Dar patinha, com palma voltada para baixo, dorso visível e manga à direita; a patinha habitual retorna ao terminar. O anel do cursor progride durante a seleção do ícone e do halo; a camada de progresso do halo também acompanha a confirmação.
- Permanecer **2 s** na região confirma a interação. O valor usa o mesmo `DwellSelector` de Descanso e Dar patinha. Sair, perder entrada válida ou pausar zera o progresso; é necessário sair validamente e aproximar novamente.
- A resposta mantém Idle na camada corporal e ocupa o ciclo de atividade: outros ícones não iniciam ações corporais durante a reação. Ao terminar a mistura de saída, dois frames de Idle estável precedem `activity_ended` e o intervalo automático de 7 s.
- O ciclo automático passa por Descanso → Dar patinha → Carinho → Descanso, somente depois do encerramento efetivo da anterior. Um convite pendente bloqueia todos os ícones até ser atendido ou cancelado e o balão desaparecer. Pausa continua disponível. Os ícones continuam disponíveis no intervalo quando Shibi está livre.

| Parâmetro | Local | Inicial |
|---|---|---:|
| Solicitação por ícone | RestInterfaceView / Menu Dwell Seconds | 1,75 s |
| Confirmação dos halos | RestActivityController / DwellSelector / Dwell Seconds | 2 s |
| Raios fixos do alvo | AffectionActivity de runtime / Halo Radii | 90 × 66 unidades do Canvas |
| Raios visuais do halo | AffectionActivity de runtime / Halo Visual Radii | 34 × 14 unidades do Canvas |
| Deslocamento da cabeça | AffectionActivity de runtime / Halo Offset | (8; 28) |
| Ciclo do halo | AffectionActivity | 3,2 s |
| Escala visual do anel | AffectionActivity | 1,02–1,15 |
| Opacidade do anel | AffectionActivity | 0,88, sem flashes |
| Resposta antes de iniciar a saída | AffectionActivity / Reaction Seconds | 4 s |
| Ampliação da cauda no clipe | curva derivada de TailWag, com entrada gradual | até 1,35 |
| Momento da recompensa | AffectionActivity / Reward Moment Seconds | 1,25 s após confirmar |
| Mistura da expressão | AffectionActivity / Expression Blend Seconds | 0,75 s |
| Deslocamento da mão na reação | AffectionActivity / Reaction Hand Offset | (-5; 24) unidades do Canvas |

A contração é apenas visual: os raios reais não encolhem. A camada difusa tem opacidade 0,12. O centro acompanha a projeção da cabeça e respeita a área segura. A apresentação menor fica sobre a cabeça; a área de seleção continua ampla e independente do tamanho desenhado. Nenhum transform do cenário ou da câmera foi editado. Os parâmetros específicos da atividade estão na instância criada em runtime, como em Dar patinha; os tempos comuns ficam serializados na cena.

## Reação e recursos inspecionados

Inspeção real do Animator `Shibi`, seus clipes e do rig: três camadas, sete juntas na máscara da cauda, cabeça `head_jnt.40`, mandíbula `jaw_jnt.41`, olhos e pálpebras articulados, zero blend shapes. Clipes disponíveis incluem Idle, LookAround, RestSide, RestBelly, GivePaw e TailWag; nenhuma animação própria de receber carinho foi encontrada.

A resposta atual usa o clipe novo `Resources/Affection/Response.anim`, criado com 145 amostras em 4,75 s, 19 juntas e 76 curvas de rotação. Reaproveita Idle, a pose erguida da fonte aos 0,6 s e TailWag. A elevação usa 34% da pose anterior, com inclinação de 4° para a esquerda na apresentação. As duas bases e as duas pontas das orelhas articulam suavemente para fora e para trás. A autoria usa eixos relativos à cabeça para respeitar as orientações espelhadas do rig: bases 22° para fora e 12° para trás; pontas 18° para fora e 15° para trás, ponderadas pela curva gradual de recepção. As pálpebras aproveitam uma pose original fechada aos 1,416667 s, localizada pela menor distância entre as juntas das bordas dos olhos; a mistura é parcial, com uma fechadinha adicional breve. Não foram alterados olhos, orelhas, rig ou malha estruturalmente.

A cauda ganha amplitude gradualmente após a aproximação da cabeça. A sequência retorna suavemente ao movimento nativo. A atividade amostra somente as rotações do clipe após o Animator e restaura todas as 19 juntas antes da avaliação seguinte. A mistura com o movimento corporal preserva a entrada e o cancelamento suave. Pausa congela o relógio e a pose; o cancelamento congela a amostra atual e dissolve sua influência. Os clipes originais e o Animator continuam intactos.

`HandCursorVisual` compartilha a palma original e a geração da extremidade da manga entre Dar patinha e Carinho. Dar patinha conserva orientação, tamanho, pivô e posicionamento. Em Carinho, a variação dorsal mantém a vertical da textura, recebe espelhamento horizontal e inclinação de 18°; os dedos apontam para baixo e a manga fica à direita. O pivô (0,9; 0,5) aproxima as pontas dos dedos do contato. O gesto automático usa apenas deslocamento vertical, amplitude de 7 unidades e período de 1,4 s, relativo à cabeça, com entrada gradual após a aproximação de 0,45 s. A mão acompanha a entrada comum durante o convite e aproxima-se da cabeça durante a resposta, sem exigir movimento extra da criança. Foco e validade continuam controlando a apresentação. Nenhum clique inicia atividades.

## Recompensa e controle

O crédito ocorre após a mistura inicial da reação (aproximadamente 1,25 s após a seleção), quando a expressão e a cauda já estão visíveis. `ProgressionController.Complete` recebe o ID único da tentativa: +5 na primeira conclusão e +1 nas seguintes. O mesmo HUD remove a exclamação e anima as patinhas até o indicador. O saldo permanece crescente após 25; Música/Bola pendentes mantêm o nível 0. Abrir ou cancelar um convite não pontua. Cancelar durante a reação antes do crédito impede a conclusão; após um crédito válido, não há estorno nem novo recibo.

Eventos usam `activityId=affection`, `requestOrigin=automatic|child_initiated|operator` e a fonte técnica separada. `selection_completed`, `activity_completed`, `reward_granted` e `activity_ended` permanecem distintos. O catálogo é habilitado pelo Editor somente após o roteiro completo registrar PASS; a primeira validação habilita a definição exclusivamente numa cópia em memória, restaurada no finally.

## Sincronização e preservação

`git fetch origin` confirmou main `20e703b`, que integrou o incremento de dwell anterior. A branch `codex/affection-activity` foi aberta diretamente dessa main; o conteúdo versionado era idêntico ao da branch anterior. Permaneceram locais o fallback TMP e `Assets/_Recovery`, com cópia adicional em `C:/Users/camar/.codex/backups/Petble-20261208-affection`.

A cena inicialmente marcada como suja foi copiada como `EditorBefore.unity` nessa pasta e comparada byte a byte com a SampleScene em disco: nenhuma diferença. A gravação pelo Editor altera somente `dwellSeconds: 2.75 → 2.25`. Imagens e clipes de Descanso e Dar patinha foram preservados. Não houve alteração em Packages ou ProjectSettings.

## Validação histórica — anterior ao bloqueio de convites e à reação de cabeça erguida

Unity Editor 6000.6.3f1 e Unity CLI 1.3.0. Habilidades utilizadas: Unity `unity-cli`/`unity-pipeline`, Unity Essentials `unity-feature-implementation`, `unity-mcp-workflow`, `unity-build-validation`, ImageGen e Computer Use para tentativa de foco da janela. Referências locais consultadas: `scripts.md`, `scenes.md`, `capture.md`, `editor-lifecycle-and-observability.md` e `playmode-verification-loop.md`.

Carinho: **31 asserções aprovadas** com frames reais e entrada `SyntheticTest` pela interface comum. Medidos 1,786 s no ícone, 2,262 s no halo e 7,000 s entre o encerramento de Dar patinha e a solicitação automática de Carinho. A contração observada foi 1,020–1,150, alfa 0,88 e raios invariáveis.

| Critério | Evidência |
|---|---|
| Ícone sem clique, pictograma, substituição do convite e anel progressivo | [Atividade](Validation/AffectionActivity.json) |
| Alvo amplo, contração, confirmação em 2,25 s | [Atividade](Validation/AffectionActivity.json), capturas abaixo |
| Saída, entrada inválida, pausa/rearme e pausa da reação | [Atividade](Validation/AffectionActivity.json) |
| +5/+1, recibo único, exclamação, animação além de 25 e nível bloqueado | [Atividade](Validation/AffectionActivity.json) |
| Intervalo automático, pausa da contagem e iniciativa durante o intervalo | [Eventos](Validation/AffectionEvents.json) |
| HUD/halo dentro da área segura e sem sobreposição com o corpo do balão | [Quatro resoluções](Validation/AffectionLayout.json) |

Regressão de Descanso e Dar patinha: **38 asserções aprovadas**, incluindo oito Z, despertar natural, Enter/Hold/Exit do cumprimento, 2,25 s de confirmação e intervalo mínimo após Idle. Evidências: [verificações](Validation/AffectionRegressionActivities.json) e [eventos](Validation/AffectionRegressionEvents.json).

Progressão: **40 asserções aprovadas** em [AffectionProgression.json](Validation/AffectionProgression.json). Incluem recibos únicos, saldo crescente após 25, animações adicionais, reset e desbloqueio único condicionado às cinco obrigatórias. O portão de todas as cinco é exercitado com catálogo sintético em memória; não implementa Música/Bola. Total: **109 asserções** mais quatro resoluções.

Intercorrências: o rearme inicial do roteiro foi corrigido após a compilação em memória; uma falha real no agendamento após Dar patinha foi corrigida antes da rodada final. A primeira captura PNG atrasava frames e reiniciava o dwell; o gravador final usa leitura assíncrona da GPU e codificação JPEG fora da thread principal. Uma primeira execução da regressão de progressão expirou ao esperar a fila artificial; a repetição, sem mudança no código de produção, passou nas 40 verificações em 80,8 s. A causa daquela expiração não foi isolada. Chamadas durante recarga retornaram EDITOR_NOT_READY/timeout e foram retomadas quando o Editor voltou a ready. O Console não foi limpo.

Compilação concluída; [Console final](Validation/AffectionConsole.json) com **zero erros e zero avisos**, sem limpar o histórico. Play Mode encerrado, auto-tick desligado, execução em segundo plano restaurada e presets da Game View removidos/restaurados. [Preservação das alterações locais](Validation/AffectionPreservation.json) confirmada por SHA-256.

A validação usa entrada sintética; não comprova integração de rastreamento nem uso infantil. Não foi executado build Player ou teste de webcam/EEG. A adequação perceptiva da expressão e do halo permanece sujeita à avaliação da responsável e à validação com o público no contexto de pesquisa aprovado.

Roteiros (executar um de cada vez e aguardar a conclusão do job):

```powershell
unity command editor set_auto_tick --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble
unity command editor.playmode set_run_in_background --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble
unity command editor.playmode start --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateAffectionActivity.cs --entry ValidateAffectionActivity.Activities --timeout 240
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateAffectionLayout.cs --entry ValidateAffectionLayout.Run --timeout 180
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/RecordAffectionActivity.cs --entry RecordAffectionActivity.Run --timeout 180
```

Para regressão: `ValidateScopeInteraction.Activities` e `ValidateScopeInteraction.Progression` em `AgentScripts/ValidateScopeInteraction.cs`, com Play Mode recém-iniciado para Activities. Para configurar os novos assets, `BuildAffectionActivity.Configure` fora de Play Mode. `PublishValidatedCatalog` exige o relatório e status PASS em `Artifacts/Affection`; não deve ser executado para contornar uma falha.

## Capturas e gravação reais

![Solicitação e halo de carinho](Images/Affection/Invitation.png)

![Progresso de permanência](Images/Affection/DwellProgress.png)

[Cinco patinhas durante a reação](Images/Affection/FiveRewardPaws.png) · [Reação e recompensa](Images/Affection/ReactionAndRewards.png) · [800×600](Images/Affection/Layout-800x600.png) · [720×1280](Images/Affection/Layout-720x1280.png)

[Atividade completa, do coração ao retorno a Idle](Recordings/Affection/AffectionFull.mp4). Captura real do Game View, com entrada sintética, sem áudio, sem interpolação de movimentos e com os intervalos medidos entre frames. A inversão vertical da leitura GPU é corrigida na codificação. Metadados: [AffectionRecording.json](Validation/AffectionRecording.json). `AgentScripts/EncodeAffectionRecording.py` recebe o caminho de um FFmpeg já instalado por `--ffmpeg`; não adiciona dependências ao Unity.

## Origem do pictograma

Asset final: `Assets/Resources/Affection/Pictogram.png`. Gerado com a ferramenta ImageGen integrada, fundo transparente. Entradas: pictograma de Dar patinha do projeto como referência de identidade e imagem anexada pela usuária como referência do gesto. Nenhum modelo ou imagem do quarto foi usado na geração. O coração do HUD foi mantido.

[Prompt integral enviado ao ImageGen](Validation/AffectionPictogramPrompt.txt). Resumo: criar um único pictograma transparente para o balão infantil, com o Shiba dourado, contorno marrom suave e proporções do pictograma existente, sentado em três quartos, mão humana acariciando o topo da cabeça, expressão contente, margens transparentes, sem texto, moldura ou marca-d'água. Referência 1 define estilo; referência 2 define o gesto, sem cumprimento de pata.

## Ajuste visual solicitado após a primeira revisão

O halo passa a ficar centralizado na cabeça, com deslocamento (4; -10), em vez de aparecer ao lado. Os raios desenhados passam de 90 × 66 para 56 × 48. A região real de seleção permanece em 90 × 66, fixa durante a contração, para preservar a acessibilidade. Permanência de 2,25 s, reação e recompensas não mudam.

Nesta revisão foram repetidas as 31 verificações de Carinho e as quatro resoluções, com aprovação; capturas e vídeo foram atualizados. Os 38 testes de Descanso/Dar patinha e os 40 de progressão acima pertencem à validação inicial e não foram repetidos neste ajuste visual. O Editor foi devolvido ao Play Mode, que já estava ativo ao iniciar a revisão; execução em segundo plano e auto-tick temporários foram restaurados.

## Posicionamento pela marca vermelha da usuária

O alvo visual foi refinado para um oval pequeno entre as orelhas, no topo da cabeça, seguindo a posição e a proporção da marca vermelha fornecida. Raios visuais atuais: 34 × 14; deslocamento relativo à cabeça: (8; 28). Os raios reais continuam em 90 × 66 e a confirmação permanece em 2,25 s.

Compilação e enquadramento verificados em Play Mode nas quatro resoluções; a gravação do fluxo completo foi atualizada. As suítes de 31/38/40 verificações relatadas acima são das revisões anteriores e não foram repetidas nesta mudança restrita a dois parâmetros visuais.

## Revisão de convite, duração e reação — 08/12/2026

A solicitação mais recente da usuária substitui a regra anterior de troca de convite e o tempo de 2,25 s: os halos agora confirmam em **2 s**, os ícones continuam em **1,75 s** e não substituem nenhum pedido enquanto o balão estiver solicitado ou visível, inclusive durante fade. Os valores históricos acima permanecem vinculados às versões testadas.

O menu usa a comunicação compartilhada como bloqueio; nenhuma fila de solicitações é criada. Cancelar libera o menu depois da saída visual, mas manter o cursor sobre o ícone que abriu o pedido não o reabre: é necessária uma saída válida e nova permanência completa. A correção de disponibilidade após Descanso é preservada. Pausa e perda de entrada continuam exigindo rearme.

A reação atual corresponde à recomendação aprovada de cabeça erguida, cauda mais perceptível e retorno suave a Idle. Não usa Roll. O recurso é gerado por `BuildAffectionReactionPose.Run` em uma cena de preview isolada; o script salva o tempo comum somente após confirmar que uma cópia da cena em memória é idêntica à cena em disco. A comparação e o backup também preservam alterações locais não publicadas.

Validação desta revisão no Play Mode: **39 verificações de Descanso/Dar patinha**, **35 de Carinho** e **10 específicas de bloqueio/reação**, todas aprovadas. Permanência observada no halo de Carinho: **2,005 s**; solicitação no coração: **1,787 s**; solicitação automática de Carinho: **7,012 s** após encerramento. As quatro juntas chegam à pose extraída (erro angular observado 0° ao fim do frame); ganho de cauda medido 1,350. A avaliação da pose é feita após LateUpdate, quando a expressão está efetivamente renderizada.

[Carinho atual](Validation/AffectionRevisionActivity.json) · [Eventos](Validation/AffectionRevisionEvents.json) · [Bloqueio, cancelamento, ganho e pausa da expressão](Validation/AffectionRevisionInvitationLock.json) · [Regressão comum](Validation/AffectionRevisionRegression.json) · [Eventos da regressão](Validation/AffectionRevisionRegressionEvents.json) · [Preservação local por hash](Validation/AffectionRevisionPreservation.json).

Intercorrências: a primeira regressão expirou esperando progresso do ícone após perda de entrada; a repetição integral passou, sem mudança no código de produção. A causa da expiração não foi isolada. O primeiro teste de pose observava as juntas entre Update e LateUpdate; foi corrigido para observar o fim do frame e repetido integralmente. Não se alterou a pose para satisfazer a asserção.

A suíte isolada das cinco obrigatórias e as quatro resoluções não foram repetidas nesta revisão; os resultados anteriores permanecem históricos. A entrada continua sintética. Não houve teste de build Player, mouse físico, webcam ou EEG.

Repetidos também os **oito cenários de recuperação do menu após Descanso**, com aprovação: primeira conclusão/repetição em cada condição de aproximação, cursor mantido no ícone, perda de entrada e pausa. Roteiro: `ValidateRestMenuRecovery.All`. Evidências desta revisão: [aproximação](Validation/AffectionRevisionRest-approached.json), [cursor mantido](Validation/AffectionRevisionRest-held.json), [perda de entrada](Validation/AffectionRevisionRest-input-loss.json), [pausa](Validation/AffectionRevisionRest-pause.json).

Gravação atualizada: 99 quadros reais em 11,452 s, sem interpolação nem áudio. Conferidos quadros do convite, da reação/recompensa e do retorno a Idle. As capturas acima e `AffectionFull.mp4` mostram esta revisão.

[Console desta revisão](Validation/AffectionRevisionConsole.json): `groundTruth` com compilação concluída, zero erros e zero avisos. O histórico agregado do Pipeline conserva um erro anterior, sem crescimento nesta revisão; o Console não foi limpo. Configurações temporárias restauradas e Play Mode reaberto para avaliação. Modelos, rig, Animator, clipes, câmera e cenário preservados; a SampleScene altera apenas `dwellSeconds: 2.25 → 2`. TMP e recuperação de cena continuam fora do commit.

## Nova animação e mão contextual — 08/12/2026

A usuária solicitou uma animação própria com elevação mínima, inclinação leve à esquerda, orelhas relaxadas e a sequência de receber carinho, cauda e retorno a Idle; esclareceu que também desejava aproveitar uma fechadinha dos olhos se disponível. O trecho fonte contém movimento real de pálpebras, aproveitado sem mudanças estruturais. A mão de Dar patinha foi reutilizada invertida. Esta revisão substitui a pose estática e a limitação facial descritas nas validações históricas.

Autoria reproduzível: `BuildAffectionResponse.Run`, fora de Play Mode, em uma cena de preview isolada. O modelo e as animações derivadas mantêm a atribuição registrada em [AssetLicenses.md](AssetLicenses.md). `Response.anim` utiliza LFS como os demais clipes densos. O clipe pode ser inspecionado no Editor; a lógica de recompensa continua no sistema de atividades, sem Animation Events.

Validação desta revisão: **39 verificações de Descanso/Dar patinha**, **36 de Carinho** e **10 de bloqueio/cancelamento/pausa**, aprovadas. Validação adicional do movimento: cabeça com variação máxima de 10,22°, orelhas com 14,54°, inclinação para a esquerda confirmada, redução da abertura dos olhos durante a fechadinha, congelamento completo na pausa e erro angular de 0° em relação às curvas de Idle na fase correspondente após o retorno. A comparação com uma pose estática foi substituída pela comparação com o clipe original, pois as orelhas também se movem naturalmente no Idle.

[Autoria e trecho facial localizado](Validation/AffectionResponseBuild.json) · [Movimento e restauração](Validation/AffectionResponseMotion.json) · [Carinho e mão](Validation/AffectionResponseActivity.json) · [Eventos](Validation/AffectionResponseEvents.json) · [Controles](Validation/AffectionResponseControls.json) · [Regressão](Validation/AffectionResponseRegression.json) · [Eventos da regressão](Validation/AffectionResponseRegressionEvents.json).

A captura permanece real, sem interpolação e sem áudio, com entrada sintética pelo contrato comum. A apresentação da mão respeita o foco da aplicação; os metadados registram quantos quadros tiveram foco. Uma recarga do Unity descartou um job antes da execução; o roteiro completo foi retomado após o Editor estabilizar. Sem validação de webcam, EEG, uso infantil ou build Player. Os oito cenários específicos após Descanso e as quatro resoluções das revisões anteriores não foram repetidos neste incremento.

Gravação final inspecionada: **93 quadros reais em 11,588 s, todos com foco**, incluindo mão invertida durante a permanência, contato na cabeça, olhos/orelhas relaxados, cinco recompensas e retorno ao cursor de patinha no Idle. Capturas e vídeo acima atualizados. [Metadados](Validation/AffectionRecording.json), [Console](Validation/AffectionResponseConsole.json) com zero erros/avisos atuais e histórico preservado, [preservação das alterações locais](Validation/AffectionResponsePreservation.json).

Foram usados Unity (`unity-cli`, `unity-pipeline`, documentação `animation.md`/`scripts.md`) e Unity Essentials (`unity-feature-implementation`, especialização `animation.md` e fundamentos de ciclo de vida, testes, serialização e desempenho). Computer Use foi utilizado para tentar foco da janela; parou de enviar ações ao detectar entrada da usuária. A captura final teve foco real, registrado por quadro, sem alterar a regra de foco do produto. Auto-tick e execução em segundo plano restaurados; Play Mode mantido aberto para avaliação visual. Sem mudanças na SampleScene, câmera, modelo, rig, materiais, Animator ou clipes anteriores neste incremento.

## Revisão histórica: perspectiva e zigue-zague; anel após Descanso — 09/12/2026

A usuária observou que a palma continuava voltada para o espectador. A nova imagem `Assets/Resources/Affection/PettingHand.png` é uma variação da mão original, com dorso visível e palma direcionada para o contato na cabeça. A imagem de Dar patinha permanece preservada. A apresentação compartilha HandCursorVisual, conserva a manga à direita e mantém a proporção do novo sprite.

Após confirmar por 2 s, a mão faz um zigue-zague arredondado relativo à cabeça: raios visuais iniciais (12; 4) unidades do Canvas, ciclo de 1,25 s, entrada gradual após a aproximação de 0,45 s. O movimento é automático, limitado à reação e suavizado na entrada/saída. Pausa congela seu relógio; cancelar congela a fase do gesto e dissolve a apresentação. Não exige que a criança repita movimentos nem altera a área real do halo.

A imagem foi editada com ImageGen integrado, a partir de `GivePaw/OpenPalm.png`, preservando tom de pele, manga azul e estilo. Fundo transparente. [Prompt integral](Validation/PettingHandPrompt.txt). A fonte gerada foi copiada de `.codex/generated_images` para o projeto; `ConfigurePettingHand.Run` aplica o importador Sprite, alfa, ausência de mipmaps e compressão desativada. Não há dependência da pasta de geração em runtime.

Correção do anel preenchido após Descanso: [reprodução antes/depois e causa](RestCursorProgress.md). O reset ocorre no seletor compartilhado ao consumir a confirmação, preservando duração do evento, recibo único e rearme.

Sobre as orelhas: o rig possui bases e pontas articuladas. O clipe atual movimenta apenas as bases, em cerca de 13°; as pontas permanecem com o movimento nativo. Isso explica o efeito discreto observado. Uma dobra adicional das pontas precisaria de avaliação visual própria.

Validação atual: **85 verificações aprovadas** (39 Descanso/Dar patinha, 36 Carinho, 10 bloqueio/cancelamento/pausa), mais os oito cenários após Descanso e a reprodução antes/depois do anel. A gravação final contém 103 quadros reais em 11,431 s, todos com foco. A análise de 23 amostras do gesto mediu 23,72 unidades de deslocamento horizontal, 7,98 vertical e quatro mudanças de direção; são medidas gráficas relativas à cabeça, não métricas motoras da criança. Capturas e vídeo acima atualizados e inspecionados.

[Movimento capturado](Validation/PettingMotion.json) · [Atividade](Validation/PettingPolishActivity.json) · [Eventos](Validation/PettingPolishEvents.json) · [Regressão comum](Validation/PettingPolishRegression.json) · [Eventos da regressão](Validation/PettingPolishRegressionEvents.json) · [Controles](Validation/PettingPolishControls.json) · [Preservação da mão original e alterações locais](Validation/PettingPolishPreservation.json) · [Console](Validation/PettingPolishConsole.json).

Nesta revisão não foram repetidas as quatro resoluções nem a suíte isolada do portão das cinco obrigatórias. Não houve build Player, teste de mouse físico, webcam, EEG ou participantes. O clipe de reação e as orelhas não foram modificados nesta revisão de mão/progresso. Auto-tick e execução em segundo plano restaurados; Play Mode mantido aberto para avaliação.

## Orientação, gesto vertical e orelhas — 09/12/2026

A solicitação posterior substitui o zigue-zague e a orientação invertida descritos acima. A mesma imagem dorsal agora conserva a vertical da textura, espelhada horizontalmente e inclinada 18°, com os dedos voltados para o contato e manga à direita. O pivô fica junto aos dedos. Após a aproximação, a mão oscila somente para cima e para baixo, amplitude de 7 unidades do Canvas e ciclo de 1,4 s. O deslocamento acompanha a cabeça depois da aplicação da pose. A entrada continua sendo permanência de 2 s, sem trajetória adicional exigida da criança.

O clipe próprio inclui as duas pontas das orelhas além das bases: 19 juntas e 76 curvas. As rotações usam eixos relativos à cabeça, considerando os lados espelhados do esqueleto. A sequência preserva elevação discreta, inclinação, fechadinha dos olhos, cauda e retorno suave. Não cria articulações, modifica malha ou altera clipes originais. [Prévia isolada em quatro instantes](Images/Affection/EarArticulationPreview.png), sem mudanças na cena ativa.

Validação atual no Play Mode: **37 verificações de Carinho** e **10 de bloqueio/pausa/cancelamento**, aprovadas. Incluem primeira conclusão, repetição, recibo único, saldo/recompensas após 25, saída/perda de entrada, pausa/rearme, solicitação automática, escolha durante intervalo e orientação original da mão de Dar patinha. Medidos 1,775 s no ícone e 7,012 s do encerramento até o convite automático. O roteiro considera até um frame de resolução nos timestamps do intervalo; o temporizador de produção não foi alterado.

A medição da reação registrou 10,24° na cabeça, 25,03° nas bases e 24,25° nas pontas das orelhas. Congelamento na pausa e retorno às curvas nativas de Idle tiveram erro angular de 0°. A abertura dos olhos foi reduzida pelo trecho facial original. Valores gráficos do rig, sem interpretação clínica.

[Atividade](Validation/AffectionEarsAndHandActivity.json) · [Eventos](Validation/AffectionEarsAndHandEvents.json) · [Movimento e restauração](Validation/AffectionEarsAndHandMotion.json) · [Controles](Validation/AffectionEarsAndHandControls.json) · [Autoria](Validation/AffectionEarsAndHandBuild.json) · [Prévia](Validation/AffectionEarsPreview.json) · [Preservação local](Validation/AffectionEarsAndHandPreservation.json).

Gravação e capturas acima atualizadas e inspecionadas. São **101 quadros reais em 11,479 s**, com 72 quadros focados; a reação apresenta a mão visível. A análise de 23 amostras durante o carinho mediu deslocamento lateral zero, vertical 13,87 unidades e três inversões verticais: [movimento capturado](Validation/PettingVerticalMotion.json). Sem interpolação nem áudio. A primeira gravação desta revisão foi descartada por não mostrar a mão, devido à perda de foco real; a regra de foco do produto foi preservada.

O roteiro precisou recompor uma saída válida na preparação da repetição após um frame longo, sem alterar os testes explícitos de perda de entrada/pausa. Uma execução falhou em 6,999 s na comparação estrita de eventos; a tolerância de um frame documentada foi aplicada e o fluxo completo repetido com aprovação. O aviso de autoria por nome interno divergente foi corrigido de AffectionResponse para Response pelo Editor, preservando byte a byte todas as demais informações do clipe. O prompt histórico da imagem continua registrando a rotação solicitada naquela geração; o render atual aplica a orientação descrita nesta seção.

[Console final](Validation/AffectionEarsAndHandConsole.json): compilação concluída, zero erros e zero avisos atuais; o histórico inclui avisos do pacote Unity AI sobre renovação de token, sem relação com a atividade. O histórico foi preservado, incluindo os avisos de autoria anteriores. Auto-tick e execução em segundo plano temporários restaurados; Play Mode aberto para avaliação. Font TMP e recuperação local permanecem fora do commit. Não foram repetidas nesta revisão as suítes amplas de Descanso, as quatro resoluções ou o teste isolado das cinco obrigatórias; os relatórios anteriores continuam históricos. Sem build Player, mouse físico de ponta a ponta, webcam, EEG ou participantes.

Utilizados os plugins Unity (CLI/Pipeline, referências scripts.md, animation.md e ciclo de vida do Editor) e Unity Essentials (implementação de recurso, especialização de animação e investigação por evidências). Computer Use foi utilizado apenas para foco da Game View durante a captura.

### Deslocamento final da mão

Por solicitação posterior, a mão durante a reação foi deslocada 8 unidades do Canvas para a esquerda. `Reaction Hand Offset` passa de (12; 24) para (4; 24), relativo à cabeça; o cursor durante o convite conserva sua posição de entrada. O movimento vertical e a orientação são preservados.

### Captura e regressão finais com o quarto reduzido

Depois do deslocamento da mão e da remoção dos demais cômodos, Carinho passou novamente nas 37 verificações e Descanso/Dar patinha nas 39 verificações comuns. A última gravação substitui a anterior: **93 quadros reais em 11,435 s, todos com foco**, mão visível, cinco recompensas e retorno a Idle. Em 21 amostras durante a reação, deslocamento lateral zero, vertical 13,79 unidades e três inversões verticais. O contato horizontal capturado fica em 4 unidades relativas à cabeça, oito unidades à esquerda da revisão anterior. Capturas acima atualizadas. [Limpeza da cena e preservação do quarto](BedroomOnlyScene.md). Os 10 testes de bloqueio/cancelamento e a medição de orelhas desta revisão precederam a limpeza da cena e não foram repetidos depois dela.

### Mais oito unidades à esquerda — 09/12/2026

Atendendo à última sugestão da usuária, a mão durante o carinho recebe mais 8 unidades à esquerda: `Reaction Hand Offset` passa de (4; 24) para (-4; 24). Altura, gesto vertical, orientação, halo e demais atividades são preservados. Os resultados de 37/39 verificações acima pertencem à revisão anterior; este ajuste restrito de posição usa compilação, leitura do componente real e nova captura do fluxo completo.

Ajuste fino seguinte: mais **1 unidade à esquerda**, resultando em `Reaction Hand Offset = (-5; 24)`. O valor foi confirmado no componente real em Play Mode, após compilação sem erros. A gravação geral anterior foi mantida: as novas tentativas completaram o fluxo, mas perderam o foco e não forneceram evidência visual suficiente da posição final.

[Posição final lida no componente em Play Mode](Validation/AffectionHandPosition.json) · [Console do ajuste](Validation/AffectionHandPositionConsole.json). O gravador agora realiza saída/reentrada válidas se perder o rearme durante frames longos; não altera a validade de entrada nem o seletor de produção.
