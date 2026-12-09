# Progresso do cursor após Descanso — 09/12/2026

A usuária relatou que o anel continuava cheio ao terminar Descanso, embora a seleção dos ícones já estivesse funcionando. Reprodução em Play Mode, na SampleScene, com entrada SyntheticTest pela interface comum.

## Causa confirmada

Ao atingir a permanência, DwellSelector desativava a seleção e mantinha o recibo consumido, mas conservava elapsed no tempo completo. RestInterfaceView combina o progresso do seletor da atividade com o dos ícones usando o maior valor. Descanso mantém o mesmo alvo ao dormir/acordar, de modo que o 100% antigo continuava dominando até durante a próxima escolha. Nas outras atividades, a troca de alvo acabava limpando esse valor.

## Correção

O seletor comum agora copia a duração confirmada para o callback e zera elapsed no consumo da seleção. O latch completed continua ativo: limpar a apresentação não permite confirmar de novo nem dispensa rearme. Nenhuma alteração na lógica de recuperação dos ícones, no sono ou no despertar.

| Observação | Antes | Depois |
|---|---:|---:|
| Progresso ao repousar | 1 | 0 |
| Progresso após Idle | 1 | 0 |
| Anel habilitado após Idle | sim | não |
| Anel durante a próxima escolha parcial | 1 | 0,166 |
| Próxima solicitação aceita | sim | sim |
| Duração da confirmação registrada | 2,020 s | 2,006 s |

[Antes](Validation/RestCursorProgress-before.json) · [Depois](Validation/RestCursorProgress-after.json).

Reprodução atual: `AgentScripts/ValidateRestCursorProgress.cs`, método `ValidateRestCursorProgress.Run`, argumento `[true]`, em Play Mode. O roteiro confirma Descanso, aguarda retorno natural a Idle e solicita Carinho pelo ícone; verifica progresso parcial, limpeza e duração preservada. A primeira tentativa de diagnóstico expirou no convite com estado anterior pendente; o caso foi repetido em uma sessão nova antes de editar produção.

Entrada sintética; sem dados de participantes, webcam ou EEG. Console, regressões e capturas adicionais são registrados ao concluir a revisão.

## Regressão desta revisão

Repetidos e aprovados os oito cenários de recuperação: aproximação após Idle, cursor mantido no ícone, perda de entrada e pausa, cada um na primeira conclusão e na repetição. Os cenários de pausa foram concluídos em uma sessão nova isolada. [Aproximação](Validation/RestCursorRecovery-approached.json), [cursor mantido](Validation/RestCursorRecovery-held.json), [perda de entrada](Validation/RestCursorRecovery-input-loss.json), [pausa](Validation/RestCursorRecovery-pause.json).

Intercorrências do roteiro: frames acima de 200 ms invalidaram a preparação em tentativas intermediárias, e uma retomada encontrou o convite automático de Dar patinha pendente. Os diagnósticos distinguiram essas condições do reset visual. O roteiro passou a observar e rearmar a entrada durante a preparação; os cenários de espera mantêm suas verificações originais. Não foi ampliado o limite de validade nem alterada a regra de bloqueio dos convites no produto.

Regressão comum: 39 verificações de Descanso/Dar patinha, 36 de Carinho e 10 de bloqueio/cancelamento/pausa aprovadas, além da reprodução específica antes/depois. [Regressão](Validation/PettingPolishRegression.json), [Carinho](Validation/PettingPolishActivity.json), [controles](Validation/PettingPolishControls.json).
