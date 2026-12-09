# Recuperação dos ícones após Descanso — 08/12/2026

## Sintoma e reprodução

Depois de Shibi concluir Descanso, terminar os oito Z e voltar a sentar em Idle estável, permanecer sobre Carinho ou Dar patinha podia não abrir o balão. A primeira conclusão e a repetição apresentavam o mesmo bloqueio. Sair do ícone e entrar novamente permitia solicitar a atividade.

A reprodução usa SampleScene, Unity 6000.6.3f1 e entrada sintética pelo `PointerInputRouter`, sem cliques. O código anterior era `49a65e2`. Foram exercitados o primeiro descanso (+5) e uma repetição (+1), seguidos de Carinho e Dar patinha, durante o intervalo automático.

Evidências anteriores à correção: [aproximação após Idle](Validation/RestMenuRecoveryBeforeFix.json) e [cursor já mantido no ícone](Validation/RestMenuRecoveryBeforeFixHeld.json). Nos quatro casos, `IsIdle=true`, `canMenu=true`, `armedAtWake=false` e `requested=false`; uma saída/reentrada válida fazia `afterExit=true`. O intervalo ainda tinha cerca de 4,9 s quando o primeiro pedido falhava.

## Causa confirmada

`PetHud.UpdateInteraction` chamava `StopSelection` a cada frame em que o corpo estava ocupado. Isso apagava o rearme de todos os ícones, inclusive a saída válida já observada quando a criança saiu do menu para confirmar o halo.

Na liberação, `BeginSelection` começava desarmado. Quando o cursor já estava sobre um ícone — ou chegava no primeiro frame após Idle — o seletor exigia uma saída adicional, mesmo com o cachorro disponível. A espera no ícone não avançava e parecia que o menu continuava bloqueado. A janela entre atualização do Animator, controlador e LateUpdate permite que o cachorro já apareça sentado antes de o menu completar essa retomada.

O registro de `CanRequestFromMenu=true`, junto ao saldo positivo do intervalo automático, isolou a falha no rearme do seletor. O contrato já permitia a iniciativa manual durante os sete segundos.

## Correção

- `DwellSelector.SuspendSelection` observa somente amostras válidas e saídas do alvo durante a indisponibilidade corporal. Não acumula tempo nem dispara seleção.
- `ResumeSelection` conserva esse rearme exclusivamente ao retomar uma suspensão. A permanência completa de 1,75 s começa quando o menu fica disponível, após Idle estável.
- `BeginSelection` mantém seu contrato anterior, inclusive nos halos. `StopSelection`, pausa, reset, mudança de configuração, desativação e perda de entrada continuam descartando o rearme.
- `PetHud` usa suspensão apenas enquanto o corpo está ocupado e o sistema não está pausado. A pausa/desativação da view continua usando parada completa. A leitura de posição, validade e região é a mesma do seletor comum.

Não existe pedido enfileirado enquanto Shibi dorme ou levanta. Manter o cursor no ícone durante a ação corporal só permite começar uma permanência nova quando o cachorro estiver disponível. Após pausa ou perda de entrada, permanecer dentro do ícone não basta: é necessário sair validamente e aproximar novamente.

Sem alterações em cenário, câmera, modelos, Animator, clipes, halos, durações, recompensas ou progressão. Foram modificados apenas `DwellSelector.cs`, `PetHud.cs` e a chamada de atualização em `RestInterfaceView.cs`, além do roteiro reproduzível e desta documentação.

## Validação reproduzível

`AgentScripts/ValidateRestMenuRecovery.cs` fica fora de Assets. Cada caso executa dois ciclos de Descanso e confere o pedido seguinte, os créditos 5/6, a ausência de pedido durante o sono/levantamento, a permanência completa após Idle.

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateRestMenuRecovery.cs --entry ValidateRestMenuRecovery.Run --args '[false]' --timeout 180
unity command script run --caller plugin --skill unity-pipeline --project-path C:/Users/camar/Petble --detach -- --file AgentScripts/ValidateRestMenuRecovery.cs --entry ValidateRestMenuRecovery.Safety --timeout 240
```

Executar em Play Mode, uma etapa de cada vez, aguardando o resultado do job. `Run(false)` aproxima o cursor no primeiro momento de Idle; `Safety` cobre cursor mantido no ícone, perda de entrada durante o repouso e pausa/retomada. Nos dois últimos, o pedido só é aceito após a nova saída/reentrada válida. Os relatórios ficam em `Artifacts/RestMenuRecovery`, ignorado no Git.

As regressões existentes são `ValidateScopeInteraction.Activities` (38 verificações, em Play Mode recém-iniciado) e `ValidateAffectionActivity.Activities` (31 verificações). A execução usa apenas dados técnicos sintéticos; não valida webcam, EEG, uso infantil ou build Player.

## Resultado dos cenários específicos

**Oito cenários aprovados**: aproximação após Idle, cursor mantido no ícone, entrada perdida durante o repouso e pausa/retomada; cada condição foi executada na primeira conclusão e na repetição, solicitando Carinho e Dar patinha em seguida. Os pedidos normais ocorreram aproximadamente 1,78 s após Idle, com cerca de 5,2 s ainda disponíveis no intervalo automático. Não houve pedido antecipado durante a atividade corporal; o saldo foi 5 na primeira conclusão e 6 após repetir Descanso.

Depois de perda de entrada ou pausa com o cursor mantido no ícone, o progresso ficou zerado e o pedido só aconteceu após uma saída válida e nova permanência. Esse bloqueio deliberado permanece; a liberação corporal comum preserva a saída já validada durante a interação.

Evidências após a correção: [aproximação](Validation/RestMenuRecoveryApproached.json), [cursor aguardando](Validation/RestMenuRecoveryHeld.json), [perda de entrada](Validation/RestMenuRecoveryInputLoss.json) e [pausa](Validation/RestMenuRecoveryPause.json).

## Regressões e encerramento

Aprovadas **38 verificações de Descanso/Dar patinha** e **31 de Carinho**, além dos oito cenários específicos acima. Incluem permanência independente, saída do alvo, pausa/rearme, perda de entrada, conclusão única, recompensas e intervalo automático. Nenhuma regra de progressão foi modificada.

[Regressão comum](Validation/RestMenuRecoveryRegressionActivities.json) · [Eventos](Validation/RestMenuRecoveryRegressionEvents.json) · [Carinho](Validation/RestMenuRecoveryRegressionAffection.json) · [Resumo](Validation/RestMenuRecoverySummary.json).

Compilação concluída e [Console final](Validation/RestMenuRecoveryConsole.json) com zero erros e zero avisos, sem limpar o histórico. Play Mode encerrado, auto-tick desligado e execução em segundo plano restaurada ao valor anterior. Não foram modificados assets de cena, animação, modelos, imagens, Packages ou ProjectSettings. A alteração local de TMP e a pasta de recuperação permaneceram fora do commit.

## Revalidação com bloqueio de balão e halo de 2 s

A revisão posterior de [Carinho](AffectionActivity.md#revisão-de-convite-duração-e-reação--08122026) bloqueia ícones durante convites e reduz o halo compartilhado para 2 s. Os oito cenários foram repetidos por `ValidateRestMenuRecovery.All`, com aprovação. O resultado histórico acima usa a versão anterior; [as evidências atuais](AffectionActivity.md) estão identificadas por `AffectionRevisionRest-*`. O bloqueio termina quando Shibi está disponível e o balão desaparece; o intervalo automático não impede a iniciativa da criança.

## Limpeza do anel após a confirmação — 09/12/2026

A seleção dos ícones após Descanso continua sendo um fluxo separado da apresentação do progresso. A usuária confirmou o acesso recuperado, mas relatou o anel cheio depois de acordar. A [correção do progresso consumido](RestCursorProgress.md) zera elapsed ao confirmar e preserva completed, armed e a conservação de saída válida durante indisponibilidade. O roteiro de recuperação registra agora pausas de frame acima de 200 ms para distinguir invalidação deliberada da entrada de bloqueios de atividade.
