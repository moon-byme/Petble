# Validação do descanso, interface e progressão

Validações em 01–02/12/2026, Unity 6000.6.3f1, URP 17.6, uGUI 2.6, Input System 1.20 e Unity Pipeline 1.0.1. Foram utilizados Unity e os procedimentos Unity Essentials de implementação e validação. Nenhum pacote ou Editor foi atualizado.

Estado: pronto para revisão técnica no Editor, com as limitações abaixo. Não representa validação clínica nem confirmação de build de player.

## Resultados

| Critério | Evidência e resultado |
|---|---|
| Solicitação de descanso substitui Play | Pictograma almofada/lua; bola e fluxo anterior conservados, inativos |
| Permanência sem clique | Progresso, saída, cancelamento, falta de resposta, perda de validade, dado antigo e rearme aprovados |
| Repouso existente | RestMode=1, entrada → RestSide → permanência; cancelamento usa a saída existente até Idle |
| Recompensas | Primeira conclusão +4, repetição +1; quatro chegadas individuais; recibo duplicado recusado |
| Intervalo | Pelo menos 7 s; pausa congela o intervalo; cancelamento não permite antecipar nova recompensa |
| Menu visual | Não executa atividades nem concede saldo |
| Nível e acessório | Descanso repetido acima de 25 mantém nível 0; catálogo de teste com cinco atividades confirma a regra futura |
| Sessões | Saldo/histórico preservados ao reabilitar componentes; nova entrada em Play Mode começa em zero, com novo ID e mouse |
| Preservação | 243 transforms originais comparados; nenhuma alteração nos 242 fixos; raiz do Canvas dirigida pela resolução verificada separadamente |
| Referências | Sem scripts ausentes; cena salva; bola retida e desativada |
| Compilação | C# compilado, sem novos erros durante a validação final |

A execução final aprovou **28 verificações do fluxo em Play Mode**, além das **10 verificações das regras de progressão**. A fonte sintética percorreu a mesma seleção e atividade usadas pelo mouse; não foram injetadas conclusões diretamente na atividade.

Relatórios: [fluxo](Validation/RestActivityPlayMode.json), [progressão](Validation/RestActivityModel.json), [preservação na sessão](Validation/RestActivitySessionPreservation.json), [reinício de sessão e entrada](Validation/RestActivitySessionRestart.json), [preenchimento e quatro chegadas](Validation/RestActivitySmoke.json).

Os testes de sessão confirmam saldo 5 conservado ao reabilitar progressão e histórico, seguido de nova sessão com 0/25, nível 0, ID novo e MouseSimulation. Também confirmam substituição por fonte sintética, invalidação ao desativar o roteador e retorno ao mouse configurado.

## Resoluções e revisão visual

Pedido, alvo, barra, menu e balão foram conferidos em 1920×1080, 1280×720, 800×600 e 720×1280. O menu não sobrepôs a cabeça. Repouso e Zzz foram conferidos em 1280×720 e 720×1280.

[Relatório de resoluções](Validation/RestActivityResolutions.json) e [repouso nas duas orientações](Validation/RestActivityRestResolutions.json).

Capturas históricas das revisões iniciais, anteriores à substituição do pictograma:

Primeira revisão temática: transparência corrigida, contornos marrons, cores pastéis e halo oval no tapete. A patinha do menu tinha pouco contraste. [Captura](Images/RestActivity/Review1.png).

Segunda revisão: patinha dourada, ícones maiores, pictograma ampliado e sombras suaves apenas na nova UI. [Captura](Images/RestActivity/Review2.png).

Conferência adicional: o preenchimento começa ao lado do círculo maior, permitindo visualizar a primeira patinha recebida. O teste confirmou quatro chegadas, saldo visual 4 e preenchimento 0,16. Nenhum pixel das capturas foi retocado.

![Pedido de descanso](Images/RestActivity/Request.png)

![Quatro patinhas individuais](Images/RestActivity/FourPaws.png)

![Repouso e barra após a recompensa](Images/RestActivity/Completed.png)

Outras capturas: [permanência](Images/RestActivity/DwellProgress.png), [1920×1080](Images/RestActivity/Play-1920x1080.png), [800×600](Images/RestActivity/Play-800x600.png), [pedido vertical](Images/RestActivity/Play-720x1280.png), [repouso vertical](Images/RestActivity/Rest-720x1280.png).

## Integridade e versionamento

[Relatório dos assets](Validation/RestActivityAssets.json) e [comparação com a base Git](Validation/RestActivityPreservation.json). Os blocos serializados dos transforms originais permaneceram iguais, inclusive o Canvas cujo tamanho em memória acompanha o Game View. GLBs, rig, clipes, Animator Controller, materiais, texturas originais, câmera e iluminação não foram alterados. Metas e GUIDs existentes foram preservados.

A branch deriva de feature/ball-interaction para reutilizar entrada e permanência; por isso a PR para main inclui também os arquivos anteriores da bola, conservados e inativos. Não houve novo desenvolvimento da bola nem merge automático.

Os recursos de imagem e fonte são versionados com LFS; caches, backups e relatórios técnicos locais permanecem ignorados. Os comprovantes selecionados nesta pasta contêm apenas dados de teste, sem participantes. Repositório privado confirmado antes do envio; restrições do quarto permanecem em [AssetLicenses.md](AssetLicenses.md).

## Ocorrências e limitações

- O projeto já desativa recarga de cena e domínio. Foi acrescentado início explícito de sessão; duas sessões consecutivas foram testadas após a correção.
- Houve indisponibilidade e timeouts da conexão CLI/Editor. A validação final utilizou diretamente o plugin Unity.
- Antes dos testes da retomada havia dois erros de inicialização do servidor Burst (pipe indisponível) e um aviso de conta Unity. Durante a validação foram capturados dois novos avisos de autenticação Unity AI, sem erros novos. A amostragem final mostrou C# sem falha de compilação e Console visível com zero erros e avisos. O histórico foi preservado; não foi limpo pelo agente. [Relatório](Validation/RestActivityConsole.json).
- As três opções do menu são placeholders. As demais atividades, acessório visual, persistência de progresso, assistência automática, Python/MediaPipe e EEG não foram implementados.
- As cinco atividades obrigatórias foram confirmadas nas diretrizes atuais do MVP. Apenas Rest está habilitada nesta entrega.
- O novo fluxo foi testado automaticamente com SyntheticTest. O adaptador de mouse foi conferido no reinício; não houve nova observação acompanhada de uma seleção física por mouse nesta etapa.
- Não foram executados build de player, testes em dispositivos móveis, testes com crianças ou validação clínica.
- O Editor foi deixado fora de Play Mode, com resolução anterior restaurada e Run In Background no valor original false.

Procedimento manual e Inspector: [RestActivityAndProgression.md](RestActivityAndProgression.md).

Correção atual do pictograma e repouso lateral, com capturas para aprovação e limitação em retrato: [RestAppearanceCorrection.md](RestAppearanceCorrection.md).

Refinamento atual: [Z individuais, despertar automático e boca fechada](SleepSignalsAndExpression.md), com 36 verificações do fluxo e 10 de progressão aprovadas. As capturas e descrições anteriores são históricas.

Distribuição atual das recompensas: [patinhas ao redor do Shibi](RewardPawLayout.md), com nova captura e validação das posições.

Entrada suavizada para avaliação: [gravações reais e relatório](RestEntrySmoothing.md), com 2,533 s até o repouso estável e limitações de contato da fonte documentadas.
