# Carinho (Affection) — 08/12/2026

Terceira atividade do Petble, sobre a main `20e703b`. Reutiliza a entrada, permanência, comunicação, HUD e progressão existentes. Música e Bola permanecem desativadas. Sem aquisição de webcam/EEG ou dados de participantes.

## Fluxo e configuração

- Shibi solicita Carinho automaticamente após Dar patinha e o intervalo mínimo; a criança também pode solicitar pelo coração, permanecendo **1,75 s**, sem clicar.
- A solicitação apresenta o pictograma e um halo dourado pequeno e achatado no topo da cabeça, entre as orelhas. O cursor continua sendo a patinha habitual. O anel do cursor progride durante a seleção do ícone e do halo; a camada de progresso do halo também acompanha a confirmação.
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
| Ganho de movimento da cauda | AffectionActivity / Tail Motion Gain | 1,35 |
| Mistura da expressão | AffectionActivity / Expression Blend Seconds | 0,75 s |

A contração é apenas visual: os raios reais não encolhem. A camada difusa tem opacidade 0,12. O centro acompanha a projeção da cabeça e respeita a área segura. A apresentação menor fica sobre a cabeça; a área de seleção continua ampla e independente do tamanho desenhado. Nenhum transform do cenário ou da câmera foi editado. Os parâmetros específicos da atividade estão na instância criada em runtime, como em Dar patinha; os tempos comuns ficam serializados na cena.

## Reação e recursos inspecionados

Inspeção real do Animator `Shibi`, seus clipes e do rig: três camadas, sete juntas na máscara da cauda, cabeça `head_jnt.40`, mandíbula `jaw_jnt.41`, olhos e pálpebras articulados, zero blend shapes. Clipes disponíveis incluem Idle, LookAround, RestSide, RestBelly, GivePaw e TailWag; nenhuma animação própria de receber carinho foi encontrada.

A resposta usa uma pose nativa de cabeça erguida extraída aos 0,6 s de `PixCap Animation`, no modelo original `baby.glb`. O recurso separado `Resources/Affection/ReactionPose.asset` armazena apenas as rotações locais de duas juntas do pescoço, cabeça e mandíbula, sem modificar o clipe. A mistura dura 0,75 s; o corpo permanece em Idle e conserva seus movimentos naturais.

`TailWag` tem as mesmas curvas de cauda de Idle. Para tornar a resposta perceptível, a camada Tail usa temporariamente peso 1 e as sete rotações animadas são ampliadas em torno da pose média nativa, com ganho configurável de 1,35 (limite 1–1,5), sem acelerar o ciclo. Ao sair, a expressão e o ganho misturam de volta ao movimento original; os valores e o estado da camada adquiridos pela atividade são restaurados. Pausa congela a expressão e a cauda. Os offsets são restaurados antes da próxima avaliação do Animator e reaplicados no LateUpdate.

**Limitação deliberada:** existem juntas de pálpebras, mas não uma pose específica de olhos fechados para carinho validada visualmente. Os olhos mantêm os movimentos naturais dos clipes existentes. Não foram alterados rig, geometria, clipes, máscaras, materiais nem Animator. Uma animação facial adicional precisa de avaliação própria; esta etapa não promete um sorriso ou fechamento de olhos novo.

## Recompensa e controle

O crédito ocorre após a mistura inicial da reação (aproximadamente 0,75 s após a seleção), quando a expressão e a cauda já estão visíveis. `ProgressionController.Complete` recebe o ID único da tentativa: +5 na primeira conclusão e +1 nas seguintes. O mesmo HUD remove a exclamação e anima as patinhas até o indicador. O saldo permanece crescente após 25; Música/Bola pendentes mantêm o nível 0. Abrir ou cancelar um convite não pontua. Cancelar durante a reação antes do crédito impede a conclusão; após um crédito válido, não há estorno nem novo recibo.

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
