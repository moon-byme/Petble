# Interação com a bola

> **Escopo vigente (07/12/2026):** este guia descreve a implementação e os testes históricos. Consulte [Scope.md](Scope.md) para as novas regras de permanência (2,5 s no ícone e 4 s no alvo, configuráveis), iniciativa da criança sem clique, pontuação +5/+1 e intervalo automático após Idle. Os valores e resultados históricos abaixo não comprovam implementação das novas regras.


Primeira interação funcional, 30/11/2026, Unity 6000.6.3f1 / Input System 1.20 / uGUI 2.6.

## Fluxo e teste manual

Abra Assets/Scenes/SampleScene.unity e entre em Play Mode, mantendo o Game View em foco. Shibi solicita Play após 1,5 s em Idle. A bola no tapete corresponde aos painéis coral, amarelo e azul do pictograma Ball.png.

Mova o cursor para fora do círculo e depois para dentro. O arco azul preenche durante uma permanência contínua de 1 segundo. Sair antes de concluir zera o progresso. Ao concluir, o pedido desaparece, o círculo confirma em amarelo e Shibi executa GivePaw, retornando naturalmente a Idle. A bola permanece no ambiente; não há busca ou locomoção nesta etapa.

Uma tentativa termina sem iniciar outra automaticamente. Segurar o cursor sobre a bola não repete a conclusão. Se o cursor já estiver no alvo quando o pedido aparecer, saia e entre para armar a seleção.

Controles técnicos do supervisor, sem exigir leitura ou teclado da criança:

| Ação | Game View em foco | Inspector de BallInteraction / BallActivityController |
|---|---|---|
| Pausar / retomar | Espaço | Technical tests/Pause e Resume |
| Cancelar | Esc | Technical tests/Cancel |
| Nova tentativa | R | Technical tests/Restart attempt |

A pausa zera a seleção parcial, congela o Animator e preserva o pedido. Ao retomar, saia e entre no círculo novamente. Cancelar encerra o pedido e limpa o trigger controlado pelo componente; se GivePaw já começou, ele termina pelas transições originais. Reiniciar durante uma ação aguarda Idle antes do próximo pedido. Desabilitar a atividade cancela com segurança; ao reabilitar, use Restart para iniciar outra tentativa.

O tempo de 1 s é um parâmetro para testes técnicos. Não é um tempo terapêutico prescrito, limite para responder ou penalidade. Sem resposta, a solicitação permanece disponível. Não há pontuação, loja ou adaptação automática.

## Prefab e aparência

Prefab: Assets/Interaction/Ball.prefab. Raiz PlayBall com BallInteractionTarget e filho Visual com MeshFilter/MeshRenderer. Não utiliza Rigidbody, física de lançamento ou assets externos.

A esfera foi gerada no Unity por BuildBallInteraction: 6.305 vértices, 12.288 triângulos, normais suaves, UVs e tangentes. A textura própria BallSurface.png (1024×512) tem painéis longitudinais nas cores do pictograma e variação discreta de superfície. Ball.mat usa URP/Lit com baixa metalicidade, acabamento suave e preenchimento discreto nas sombras, somente na bola. Nenhum material do quarto ou do cachorro é alterado.

A foto fornecida orientou a ideia de brinquedo suave; o padrão visual e as cores correspondem ao Ball.png existente. Não se copiou textura ou estampa de um asset externo.

| Configuração | Local | Independência |
|---|---|---|
| Posição | Transform da raiz PlayBall | Não muda Shibi, câmera ou alvo visual |
| Visual Diameter | BallInteractionTarget | Escala somente o filho Visual |
| Interaction Radius | BallInteractionTarget | Raio do círculo em unidades de referência do Canvas |
| Minimum Radius Pixels | BallInteractionTarget | Evita área minúscula em resoluções reduzidas |
| Cor / textura / acabamento | Material do MeshRenderer de Visual | Permite materiais e texturas próprios alternativos |
| Duração | DwellSelector / Dwell Seconds | Padrão técnico de 1 s |

A raiz mantém escala 1. Após mudar o diâmetro, ajuste sua altura para apoiar a esfera no piso. O gerador usou interseção com a geometria horizontal do quarto para colocá-la no tapete, sem adicionar colliders ao ambiente. Posição inicial: (-274.544281, -117.612061, -199.6691), diâmetro 7 unidades da cena. O raio de interação padrão é 135 unidades do Canvas, com mínimo de 44 pixels físicos.

A área de interação é um círculo projetado na tela, independente da malha. O indicador mostra exatamente a área usada pelo dwell. Um círculo cortado pelos limites da área segura fica indisponível; não há seleção de um alvo invisível. Para futuras variações educativas, duplique o prefab/material próprio e ajuste tamanho, textura e área separadamente.

## Componentes e responsabilidades

| Arquivo em Assets/Interaction | Responsabilidade |
|---|---|
| PointerInput.cs | IInteractionPointerSource, PointerSample e identificação da origem |
| MousePointerInput.cs | Lê Mouse.current pelo Input System; requer foco e entrada válida |
| BallInteractionTarget.cs | Tamanho visual e projeção do alvo configurável |
| DwellSelector.cs | Permanência, saída, validade, rearme e conclusão única |
| DwellProgressView.cs | Arco circular não interativo, alinhado ao alvo |
| BallActivityController.cs | Estados, pedido, pausa, cancelamento, reinício e reação |
| ShibiReactionController.cs | Solicita GivePaw somente em Idle e observa o retorno natural |
| InteractionEventLog.cs | Eventos em memória e exportação técnica explícita |

A raiz BallInteraction reúne os componentes de atividade, entrada e registro. BallDwellIndicator foi acrescentado ao Canvas ShibiCommunication existente. Todas as imagens novas têm raycastTarget=false e o CanvasGroup não bloqueia input. Não se criou um segundo sistema de balões.

A atividade usa as APIs existentes de PetNeedsController: ClearNeed cancela a solicitação inicial independente, TryRequestPlay apresenta o pedido da tentativa e SetPaused controla a apresentação. A implementação dos balões permanece preservada. O Controller de animações e os clipes não foram editados.

## Contrato da entrada substituível

IInteractionPointerSource.ReadSample retorna:

| Campo | Contrato |
|---|---|
| Position | Coordenadas normalizadas de toda a área renderizada do Game View, de 0 a 1 |
| Origem / eixos | Canto inferior esquerdo; X cresce para a direita, Y para cima |
| Timestamp | Segundos no relógio monotônico do Unity, compatível com Time.realtimeSinceStartupAsDouble |
| Valid | Validade explícita do dispositivo/amostra |
| Kind | MouseSimulation, SyntheticTest ou TrackedMotor |
| Source | Identificador técnico da origem |

A lógica da atividade não lê mouse, punho ou câmera diretamente. DwellSelector.SetPointerSource recebe outro objeto que implemente a interface, sem alterar BallActivityController. O mouse é a configuração padrão no Inspector.

Amostras fora da faixa, inválidas, NaN/infinito, mais antigas que 0,25 s ou futuras além da tolerância de 0,05 s não progridem. Uma lacuna de frame maior que 0,2 s também quebra a continuidade. Após perda de validade, é necessário observar uma posição válida fora do alvo antes de reentrar. Isso evita completar por um salto, perda de foco ou reacquisição.

A integração Python/MediaPipe ainda não existe. Um adaptador futuro precisará converter seu sistema de coordenadas, espelhamento, validade e relógio para esse contrato, preservando separadamente os dados brutos. Não envie timestamps de relógios diferentes como se já fossem comparáveis. A entrada do mouse é simulação técnica, não medida motora.

## Estados e animação

Estados: Preparing, AwaitingSelection, Reacting, Completed, Paused, Cancelled e Unavailable. Somente AwaitingSelection pode concluir um dwell. O estado muda para Reacting antes dos callbacks, impedindo conclusões duplicadas.

A seleção fica suspensa se o corpo sair de Idle; recomeça com rearme quando o corpo retorna. A reação aguarda Idle e RestMode=0 antes de enviar GivePaw uma única vez. Não usa Animator.Play/CrossFade nem reescreve transições. GivePaw e a camada TailWag existentes constituem a resposta amigável; não se inventou uma animação de comemoração.

Referência: [ShibiAnimations.md](ShibiAnimations.md). Pausar preserva e restaura a velocidade anterior do Animator. Cancelar limpa apenas o trigger assumido pela reação e libera a cauda que ela ativou. Scripts futuros precisam coordenar a propriedade dos mesmos parâmetros.

## Registro de eventos

Cada tentativa recebe um GUID novo. O log contém schemaVersion, sessionId, attemptId, eventName, utcTimestamp, monotonicSeconds, source, dataKind, simulated, inputValid, selectionDurationAvailable, selectionSeconds e reason.

Eventos: attempt_started, request_presented, target_entered, target_exited, selection_completed, reaction_requested, reaction_completed, paused, resumed, cancelled e unavailable.

selectionSeconds é a duração técnica da permanência contínua, em segundos; não é duração de movimento do braço. Leia esse campo somente quando selectionDurationAvailable=true. Zero com a flag false representa ausência de uma medida aplicável. target_exited pode encerrar um intervalo por saída, pausa, invalidação ou cancelamento; reason distingue a causa. A invalidação não é classificada como insucesso motor.

utcTimestamp usa UTC ISO 8601. monotonicSeconds usa o relógio monotônico local do Unity. request_presented marca o frame lógico em que a apresentação ficou visível, não o instante físico de emissão de pixels nem um marcador validado para EEG.

O buffer é local e limitado a 1.000 eventos por padrão; DroppedRecords informa descarte dos mais antigos. Não há gravação contínua em disco ou envio de dados. Para exportar durante Play Mode, use InteractionEventLog > Technical tests/Export events. O JSON é salvo em Application.persistentDataPath/TechnicalTests, fora do repositório. A API ToJson permite um consumidor local futuro. Não se coletaram dados de participantes, webcam ou EEG.

## Autoria e evidências

AgentScripts/BuildBallInteraction.cs monta a bola, o material e a atividade pelo Editor. Recusa duplicar BallInteraction se já existir. Edite o prefab e os componentes existentes em lugar de recriar referências. RefineReadability atualiza somente Ball.mat.

AgentScripts/ValidateBallInteraction.cs valida o Player e produz capturas reais. InspectBallInteraction registra a base e os transforms; InspectBallQuality registra resolução, prévia e anti-aliasing. São scripts fora de Assets e não entram no player.

Consulte [BallInteractionValidation.md](BallInteractionValidation.md) para resultados, nitidez, capturas, limitações e comandos.
