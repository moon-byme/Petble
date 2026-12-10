# Interação por permanência e progressão — 07/12/2026

Implementação do contrato de [Scope.md](Scope.md), a partir da main `36c5d5c`. Não adiciona atividades: Descanso e Dar patinha permanecem habilitados; Carinho, Música e Bola conservam seus ícones e pendências. A bola existente continua desativada e preservada.

## Sincronização e preservação

Antes de editar, foram comparados branch, diffs, arquivos não rastreados e hashes com a main atualizada. A implementação local de `GivePawActivity.cs` tinha refinamentos posteriores à versão publicada: contração do halo, opacidade mínima, manga procedural e desvanecimento no punho. Esses refinamentos foram reaplicados sobre a main. As imagens OpenPalm e Pictogram tinham hashes idênticos aos publicados e não foram modificadas.

O estado original está preservado no stash `Petble local refinements before main sync 2026-12-07` e na cópia local `C:/Users/camar/.codex/backups/Petble-20261207-scope`. Scripts temporários antes localizados em `Assets/GivePawValidationTemp` foram guardados nessa cópia, fora da compilação do projeto. A cena de recuperação e a alteração local do fallback de fonte permanecem locais, fora do commit desta implementação.

Não foram alterados modelos, rig, Animator, clipes, materiais, câmera, quarto ou transformações do cenário. A gravação da SampleScene pelo Editor altera apenas os parâmetros de permanência e a cor da barra concluída.

## Configuração e contrato de entrada

| Configuração | Local | Inicial |
|---|---|---:|
| Permanência no ícone | RestInterfaceView / Menu Dwell Seconds | 1,75 s |
| Permanência nos halos ativos | DwellSelector do RestActivityController / Dwell Seconds | 2,75 s |
| Intervalo automático | RestActivityController / Free Interval Seconds | mínimo 7 s |
| Cor da barra ao completar a meta visual | RestInterfaceView / Completed Bar Color | verde suave RGBA (0,58; 0,80; 0,65; 1) |
| Deslocamento vertical do halo de Dar patinha | GivePawActivity / Halo Vertical Offset, instância de runtime | 12 pixels de referência |

`PetHud` cria alvos de ícone e reutiliza `DwellSelector` e `PointerInputRouter`, o mesmo contrato utilizado pelos halos. O mouse fornece posição; nenhum botão é necessário para solicitar ou confirmar. As durações são independentes. O progresso radial existente acompanha o seletor do ícone ou do halo, sem adicionar contornos aos botões aprovados.

Sair do alvo zera a permanência. Entrada inválida/antiga, pausa, troca de configuração, reset ou desativação zeram e desarmam a seleção; é preciso sair validamente e aproximar novamente. Manter o cursor parado depois da confirmação não gera uma nova seleção. Ícones pendentes sem atividade implementada não iniciam ações nem concedem pontos.

O menu só aceita solicitações quando o Animator está em Idle estável e não há pausa ou ação corporal em andamento. Um convite pendente pode ser trocado. A permanência manual funciona durante o intervalo automático, desde que Shibi esteja disponível. A atividade seguinte reinicia o intervalo ao encerrar; o crédito de recompensa não inicia o temporizador.

## Dar patinha e apresentação

O centro do halo acompanha a projeção de `LF_toes_jnt.109`, com deslocamento vertical reduzido de 32 para 12 pixels de referência. A mesma projeção serve à apresentação e à seleção. A área elíptica mantém raios fixos enquanto o efeito visual contrai, com ciclo local de 2,6 s e opacidade entre 0,89 e 1. O efeito local aprovado foi preservado.

A palma aberta, a manga e a transição gradual de transparência no punho usam o código e as imagens preservados. O cumprimento continua usando os estados originais Enter/Hold/Exit, sem ajustes no Animator. O cursor nativo continua oculto somente enquanto o cursor personalizado está ativo, com restauração ao perder foco/desativar.

## Recompensa e nível

`ProgressionModel` concede 5 patinhas na primeira conclusão de cada atividade e 1 nas repetições. O recibo continua único em toda a sessão. O saldo não é limitado a 25. A interface amplia o conjunto de imagens de recompensa para cinco em runtime, copiando a imagem existente; mantém os quatro pontos de distribuição e acrescenta um quinto próximo ao Shibi, com a trajetória original até o indicador. A contagem visual avança na chegada de cada patinha.

Na chegada da patinha que completa a meta visual de 25, a barra fica cheia em verde suave e o número é ocultado. Uma cópia temporária em memória preserva a máscara alfa do sprite e neutraliza seu RGB dourado, evitando que a multiplicação de cores produza verde oliva. O asset/importer original não é modificado; reset restaura sprite/cor originais e a cópia é liberada ao destruir a interface. Recompensas seguintes continuam sendo creditadas e animadas, mantendo a barra em 100%. O selo de nível segue o estado de progressão e não volta a zero durante novas animações.

Nível 1 e o evento único de acessório continuam exigindo saldo mínimo de 25 e as cinco atividades obrigatórias implementadas e concluídas. A meta visual de pontos não libera o nível sozinha. Na cena atual, repetir Descanso e Dar patinha não libera nível 1. As exclamações das atividades pendentes continuam visíveis. Nenhum acessório foi criado ou equipado.

## Eventos

O esquema técnico passa à versão 3, adicionando `requestOrigin` (`automatic`, `child_initiated`, `operator`). `source` e `dataKind` continuam identificando a fonte técnica da entrada. A origem é mantida nos eventos da tentativa e do intervalo correspondente. `activity_completed` e `reward_granted` permanecem separados de `activity_ended`, emitido no retorno a Idle estável.

Sem aquisição Python, webcam, EEG ou dados de participantes nesta etapa. Os testes usam somente entrada sintética e catálogos temporários em memória.

## Validação reproduzível

Unity Editor 6000.6.3f1; Unity CLI atualizado com autorização de 1.0.1 para 1.3.0. Foram utilizadas as habilidades `unity-feature-implementation`, `unity-build-validation`, `unity-cli` e `unity-pipeline`; referências de comandos consultadas: `scripts.md`, `scenes.md`, `editor-lifecycle-and-observability.md`, `wait.md`, `capture.md` e `playmode-verification-loop.md`.

Roteiro atual: `AgentScripts/ValidateScopeInteraction.cs`, executado fora de Assets pelo Pipeline. Os roteiros anteriores permanecem históricos e não comprovam estes novos tempos/valores.

```powershell
unity command editor set_auto_tick --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble
unity command editor.playmode start --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateScopeInteraction.cs --entry ValidateScopeInteraction.Activities --timeout 240
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateScopeInteraction.cs --entry ValidateScopeInteraction.Progression --timeout 240
```

Executar uma etapa de cada vez e aguardar seu resultado. A etapa Progression usa primeiro o catálogo real, depois um catálogo sintético com as cinco definições habilitadas apenas em memória; isso testa a regra futura sem implementar nem simular atividades na sessão infantil. O catálogo original é restaurado no finally. Evidências brutas são gravadas em `Artifacts/ScopeInteraction` (ignorado no Git).

## Resultado de Play Mode — execução histórica de 07/12/2026

**Aprovado para este incremento.** 38 verificações do fluxo de atividades, 40 da progressão e 4 da apresentação/reativação: **82 asserções aprovadas**. Quatro resoluções aprovadas adicionalmente: 1920×1080, 1280×720, 800×600 e 720×1280. Compilação concluída e Console final com **zero erros e zero avisos**, sem limpar o histórico.

| Requisito | Resultado observado | Evidência |
|---|---|---|
| Ícone sem clique e tempos independentes | solicitação em 2,526 s; alteração de um tempo preserva o outro | [Interação](Validation/ScopeInteractionActivities.json) |
| Halo de 4 s | confirmação em 4,011 s | [Interação](Validation/ScopeInteractionActivities.json) |
| Saída, perda de entrada e pausa | progresso reiniciado e rearme obrigatório nos ícones/halos | [Interação](Validation/ScopeInteractionActivities.json) |
| Primeira conclusão +5 e repetição +1 | cinco tokens chegaram ao indicador; repetição gera um; recibo duplicado rejeitado | [Interação](Validation/ScopeInteractionActivities.json) |
| Preservação de sono e cumprimento | ícones não interrompem ação corporal; oito Z; despertar natural sem cancelamento | [Eventos](Validation/ScopeInteractionEvents.json) |
| Intervalo após Idle e iniciativa manual | próximo convite automático em 7,005 s; pausa congela o intervalo; menu solicita antes do fim quando disponível | [Eventos](Validation/ScopeInteractionEvents.json) |
| Halo baixado e efeito preservado | deslocamento de 12 pixels; escala visual observada 1,586–1,808 e alfa mínimo 0,890; área fixa | [Interação](Validation/ScopeInteractionActivities.json) |
| 25+ com obrigatórias pendentes | 26/27 pontos, barra cheia sem contador, nível 0; saldo e animação continuam | [Progressão](Validation/ScopeInteractionProgression.json), [apresentação](Validation/ScopeInteractionGoalPresentation.json) |
| Cinco obrigatórias e nível 1 | catálogo sintético: quatro primeiras = 20; 26 com Música pendente não libera; última libera em 31; cinco primeiras liberam exatamente em 25 em nova sessão | [Progressão](Validation/ScopeInteractionProgression.json) |
| Desbloqueio único e reset | recibo final repetido rejeitado; uma emissão por sessão; reset restaura barra vazia e contador; reativar view com 26 preserva estado e aceita nova animação | [Progressão](Validation/ScopeInteractionProgression.json), [apresentação](Validation/ScopeInteractionGoalPresentation.json) |
| Ícones ainda não implementados | sem ação/recompensa; pendências mantidas | [Interação](Validation/ScopeInteractionActivities.json) |
| HUD e halo em quatro resoluções | área segura, acabamento sem contorno adicional e alvo dentro da tela | [Layout](Validation/ScopeInteractionLayout.json) |
| Console e compilação | zero erros/avisos; compilação concluída | [Console](Validation/ScopeInteractionConsole.json) |

Capturas inspecionadas: [cinco patinhas e manga](Images/ScopeInteraction/FiveRewardPaws.png), [meta visual concluída e nível bloqueado](Images/ScopeInteraction/AboveGoalPendingActivities.png), [1920×1080](Images/ScopeInteraction/Layout-1920x1080.png), [1280×720](Images/ScopeInteraction/Layout-1280x720.png), [800×600](Images/ScopeInteraction/Layout-800x600.png), [720×1280](Images/ScopeInteraction/Layout-720x1280.png).

Para a checagem curta de reativação, executar `ValidateScopeInteraction.GoalPresentation` pelo mesmo comando de script. Para resoluções, executar `ValidateScopeLayout.Run` em `AgentScripts/ValidateScopeLayout.cs`; os presets temporários são removidos e a seleção original é restaurada no finally. A captura aguarda uma imagem nova para não reutilizar arquivo de uma execução anterior.

Os testes foram executados no Editor com entrada sintética pela interface comum. Não houve nova validação de build Player, mouse físico, webcam/tracking ou EEG. A Bola não foi reativada e não recebeu nova validação funcional neste incremento. O cenário de todas as cinco atividades usa somente definições em memória para provar a regra de progressão; não comprova implementação das três atividades pendentes.

Falhas intermediárias do exportador JSON, observação antes do LateUpdate e rearme sintético após captura foram corrigidas no roteiro antes dos resultados finais. A cor inicial renderizava verde oliva por multiplicação com o sprite dourado; o ajuste final foi recompilado, teve a progressão repetida e foi inspecionado visualmente. A conexão caiu durante uma recarga de scripts, recuperou-se após a compilação e os testes seguintes confirmaram avanço real dos frames.

Ao terminar: Play Mode encerrado, auto-tick desligado, preset da Game View restaurado, catálogo original restaurado, sem mudanças em ProjectSettings/Packages ou assets de animação. Evidências e ferramentas reproduzíveis acompanham a PR; artefatos intermediários permanecem locais.

## Ajuste de permanência — 08/12/2026

Por solicitação da usuária, o tempo do ícone passa de 2,5 para 1,75 s e o do halo passa de 4 para 2,75 s. Atualizados os padrões de código, a configuração da SampleScene e o roteiro reproduzível. Os resultados de 07/12 acima permanecem históricos e usam os tempos anteriores.

Validação de 08/12 no Play Mode: 38 asserções aprovadas, incluindo duração independente, saída, perda de entrada, pausa/rearme, conclusão única, recompensas e intervalo automático. Medidos 1,794 s entre entrada no ícone e solicitação e 2,758 s de permanência para confirmar o halo. Evidência: [ScopeInteractionTiming20261208.json](Validation/ScopeInteractionTiming20261208.json). A suíte de progressão e as quatro resoluções de 07/12 não foram repetidas neste ajuste restrito a durações.

## Carinho e novo tempo de halo — 08/12/2026

O incremento [AffectionActivity.md](AffectionActivity.md) implementa a terceira atividade usando a mesma entrada, permanência e progressão. Por orientação posterior da usuária, o tempo compartilhado dos halos passa a **2,25 s**; ícones permanecem em **1,75 s**. Os relatórios anteriores acima continuam históricos. O roteiro de regressão foi atualizado para os tempos atuais; Carinho deixa de integrar a lista de ícones sem implementação.

## Recuperação dos ícones após Descanso

Correção do rearme após retorno completo a Idle: [RestMenuRecovery.md](RestMenuRecovery.md). O menu conserva uma saída válida observada durante a ação corporal, sem acumular permanência enquanto indisponível. Pausa, perda de entrada e reset continuam exigindo rearme. Não há alteração dos tempos de 1,75/2,25 s nem do intervalo automático.

## Contrato vigente de convites e confirmação — 08/12/2026

A solicitação posterior da usuária substitui a troca de convites descrita historicamente acima: enquanto há pedido no balão, nenhum ícone solicita outra atividade. O bloqueio considera ActiveNeed, IsRequested e toda a saída visual do balão, além da ocupação corporal. Cancelamento e pausa continuam disponíveis. Sem balão e com Idle disponível, a criança pode escolher durante o intervalo automático de 7 s.

Confirmação compartilhada dos halos: **2 s**. Solicitação nos ícones: **1,75 s**. O valor de 2,25 s da revisão anterior permanece histórico. O rearme conservado durante indisponibilidade não conserva uma seleção consumida: segurar o ícone após cancelar exige saída válida antes de novo convite. Reação e evidências atuais em [AffectionActivity.md](AffectionActivity.md).

## Mão contextual em Carinho — 08/12/2026

A solicitação posterior da usuária estende a mão humana contextual para Carinho: reutilizar a palma de Dar patinha girada 180°, com extremidade da manga à direita. O cursor de patinha retorna ao terminar. A fonte de entrada, progresso e seleção continuam compartilhados; não há gesto adicional nem clique. Permanências de 1,75/2 s, bloqueio de convites, recibos e intervalo automático são preservados. [Nova animação e validação](AffectionActivity.md).

## Progresso consumido e mão voltada para baixo — 09/12/2026

O seletor comum zera o progresso ao consumir a confirmação e entrega a duração completa ao callback. O latch de conclusão continua impedindo duplicação. Isso corrige o anel cheio após Descanso sem mudar a disponibilidade dos ícones; [reprodução antes/depois](RestCursorProgress.md).

Carinho passa a usar uma variação da mão original com palma para baixo, dorso visível e manga à direita. O movimento de carinho em zigue-zague suave é automático após confirmar e congela na pausa. Mantidos 1,75 s no ícone, 2 s no halo e a região real fixa. [Asset, prompt e validação](AffectionActivity.md).

## Simplificação do carinho e articulação das orelhas — 09/12/2026

Por solicitação posterior da usuária, o gesto em zigue-zague acima é substituído por movimento suave somente para cima e para baixo, automático após confirmar. A mão mantém o dorso orientado, dedos inclinados para baixo e manga à direita. A reação articula bases e pontas das orelhas, sem editar o rig; toda a influência retorna ao Idle. Os tempos de 1,75/2 s e o sistema comum permanecem preservados. [Configuração e validação](AffectionActivity.md).
