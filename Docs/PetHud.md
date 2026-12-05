# Interface e interação contextual

A SampleScene exibe a progressão no canto superior esquerdo, os balões de pensamento sobre Shibi e o cursor personalizado. As atividades acontecem no quarto, sem fileira de ícones.

| Atividade | Alvo | Pista em interação livre |
|---|---|---|
| Descanso | Região do tapete | Halo dourado ao aproximar o cursor |
| Dar patinha | Perto da pata dianteira | Halo dourado e cursor de mão aberta |

O convite do Shibi mantém o balão e o halo. Em interação livre, a entrada deve registrar uma posição válida fora dos dois alvos antes de uma nova aproximação. A permanência usa o tempo configurado no seletor. Ao sair antes da confirmação, o progresso é descartado e a mão volta à patinha. A aproximação do outro alvo pode substituir um convite pendente sem concluir a tentativa anterior. Quando ambos se sobrepõem na tela, a região da pata tem prioridade.

A atividade confirmada ocupa o fluxo até o retorno estável a Idle. O intervalo de sete segundos começa nesse retorno. A pausa e a entrada inválida reiniciam a seleção. A pontuação segue quatro patinhas na primeira conclusão e uma nas repetições. O nível 1 exige as cinco atividades e pelo menos 25 patinhas. Bola, carinho e música permanecem planejados.

O registro de eventos usa o esquema 3. Em eventos de tentativa e de intervalo, `initiator` indica `shibi` para convite ou `child` para aproximação espontânea. O campo `source` continua descrevendo o dispositivo de entrada.

## Validação em Play Mode

O roteiro `AgentScripts/ValidateContextualActivities.cs` executou 26 verificações na SampleScene com cursor sintético e gravação da Game View a 800 × 600. Foram concluídos os quatro fluxos, com e sem convite, na mesma sessão. A sequência de recompensas foi 4, 4, 1 e 1. O teste também confirmou a troca de convite sem pontuação, a saída antecipada da região da pata, o bloqueio de outra atividade durante o sono e o intervalo, e o nível 0 ao final.

No primeiro descanso, o retorno a Idle e o início do intervalo foram registrados em 20,84 s da sessão. O convite para Dar patinha apareceu em 27,96 s, após 7,12 s. Os dois intervalos completos seguintes duraram 7,00 s cada. O registro distinguiu `shibi` de `child` nos quatro eventos de recompensa.
