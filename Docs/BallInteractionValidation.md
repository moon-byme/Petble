# Validação da interação com a bola

Implementação iniciada em 30/11/2026 e validada também na sessão de 01/12/2026. Unity 6000.6.3f1, URP 17.6.0, Input System 1.20.0, uGUI 2.6.0 e Unity Pipeline 1.0.1.

Estado: pronta para uso técnico no Editor, com as limitações de plataforma e de validação de acessibilidade descritas abaixo.

## Base e versionamento

AGENTS.md foi lido integralmente. Foram usados os fluxos Unity e Unity Essentials. A branch feature/shibi-thought-bubbles foi revisada pelos relatórios, compilação e integridade LFS; seu commit adc35f9 foi integrado por fast-forward à main e enviado ao repositório privado moon-byme/Petble. A interação está em feature/ball-interaction.

A main em adc35f9 é a referência de recuperação anterior à bola. A tag v0.1.0-pre-animacoes permanece preservada. Uma cópia temporária de referências foi criada antes das mudanças; a pasta Temp foi limpa pelo próprio Unity ao reabrir o Editor. A comparação final usou os blobs da base Git e os SHA-256 dos objetos LFS, sem depender dessa pasta temporária.

## Critérios e evidências

| Critério | Resultado |
|---|---|
| Bola 3D própria, prefab reutilizável | Aprovado; esfera procedural, material e textura próprios |
| Correspondência com Ball.png | Painéis coral/amarelo/azul, forma de bola e acabamento suave |
| Tamanho visual e área independentes | Visual Diameter = 7; área final = 135 unidades do Canvas |
| Entrada modular | Interface comum; troca de fonte validada sem mudar a atividade |
| Dwell técnico de 1 s, sem clique | Aprovado com mouse físico e fonte sintética |
| Saída, pausa e invalidação | Progresso reiniciado e rearme exigido |
| Conclusão única | Uma seleção por tentativa; cursor parado não duplica |
| Pedido, reação e retorno | Play → seleção → ocultação → GivePaw → Idle |
| Cancelar e reiniciar | Aprovados, sem interromper uma ação corporal já iniciada |
| Eventos | IDs, origem, validade, entrada/saída, conclusão, cancelamento e duração |
| Resoluções | Quatro tamanhos reais do Game View aprovados |
| Preservação | Assets e .meta existentes preservados; transforms fixos e Canvas serializado verificados |
| Build de player / dispositivos / crianças | Não executados nesta etapa |

## Testes em Play Mode

A execução final aprovou 28 verificações, com zero reentradas automáticas necessárias por interrupção de continuidade. Os frames reais avançaram de 1628 a 2256. Estes números confirmam execução do Player, não desempenho.

Foram exercitados: pedido inicial, ausência de resposta, cursor já sobre o alvo, progresso parcial, saída e reinício do dwell, entrada inválida, amostra antiga, reacquisição, pausa/retomada do dwell e da animação, seleção única, GivePaw existente, retorno a Idle, cursor mantido após concluir, novo ID no reinício, cancelamento idempotente, pausa na preparação, alvo indisponível, substituição da fonte, cancelamento durante reação, Animator ausente, desabilitação e recuperação.

Relatório: [BallInteractionPlayMode.json](Validation/BallInteractionPlayMode.json). Eventos da fonte sintética são explicitamente SyntheticTest, sem dados de rastreamento motor.

A interação por mouse físico foi acompanhada no Player e confirmada pelo usuário. O registro mostra saída de uma entrada breve de 0,010 s, nova entrada, uma única conclusão com 1,00912428 s de permanência e reaction_completed após GivePaw. A origem permaneceu MouseSimulation e simulated=true. Nenhum clique é necessário na lógica.

Relatório: [BallInteractionMouse.json](Validation/BallInteractionMouse.json). Esse teste físico ocorreu antes do refinamento final da área (92 → 135 unidades); a lógica, o centro do alvo e a duração permaneceram os mesmos. A configuração final ampliada passou novamente nas 28 verificações e nas quatro resoluções.

## Resoluções e revisão visual

O validador selecionou tamanhos fixos e aguardou Screen.width/height corresponderem. Foram verificados o círculo completo dentro de Screen.safeArea, o balão inteiro e sua visibilidade.

| Resolução | Raio final da área (px) | Bola / círculo / balão |
|---|---:|---|
| 1920×1080 | 135,0 | Dentro |
| 1280×720 | 90,0 | Dentro |
| 800×600 | 65,0 | Dentro |
| 720×1280 | 90,0 | Dentro |

[Relatório de resoluções](Validation/BallInteractionResolutions.json).

Primeiro passe: posicionamento no tapete, separado do Shibi, paleta de Ball.png e anel circular. [Captura inicial](Images/BallInteraction/Review1.png).

Segundo passe: preenchimento discreto nas sombras pelo material novo da bola, preservando a iluminação do quarto. Na revisão vertical, a área foi ampliada para 135 unidades para o anel contornar a bola também nessa proporção; a geometria e a posição não mudaram. As novas capturas foram inspecionadas após o ajuste.

- [1920×1080](Images/BallInteraction/Play-1920x1080.png), [1280×720](Images/BallInteraction/Play-1280x720.png), [800×600](Images/BallInteraction/Play-800x600.png), [720×1280](Images/BallInteraction/Play-720x1280.png).
- [Progresso do dwell](Images/BallInteraction/DwellProgress.png), [reação GivePaw](Images/BallInteraction/Reaction.png), [retorno após concluir](Images/BallInteraction/Completed.png).

![Interação no quarto](Images/BallInteraction/Play-1280x720.png)

As capturas são frames reais de ScreenCapture.CaptureScreenshot ou do comando capture game_view do Unity, sem montagem ou retoque.

## Nitidez: Scene e Game View

[Base inspecionada](Validation/BallInteractionBaseline.json) e [diagnóstico](Validation/BallInteractionQuality.json).

| Item | Observado | Interpretação / ação |
|---|---|---|
| Resolução | Inicialmente 1920×1080; após reabertura também foi observado 3840×2160 | O tamanho renderizado e o tamanho visível da janela são coisas diferentes |
| Escala da prévia | 0,67× na inspeção inicial; 0,74× na prévia vertical | A redução da imagem na janela suaviza detalhes; comparar em 1:1 e abrir o PNG nativo |
| Render Scale | 1,0 | Não havia redução interna pela URP |
| Resolução dinâmica | Desativada | Não era a causa observada |
| Anti-aliasing | Camera permite MSAA, mas asset PC estava em 1 amostra; AA de pós-processamento None | Bordas podem apresentar serrilhado; isso não é perda de resolução das texturas |
| Texturas | Shibi: 2048×2048; quarto: várias entre 64 e 512 pixels, trilineares | O zoom de Scene muda a cobertura de pixels; texturas pequenas não ganham detalhe ao ampliar o Game View |
| Qualidade global | Mipmap limit = 0; anisotrópico global ForceEnable | Não foi encontrada redução global de resolução das texturas |
| Efeitos | Bloom e Vignette ativos; MotionBlur inativo; sem DepthOfField na lista do Volume | Não se encontrou desfoque de movimento ou profundidade ativo |

A diferença de zoom/cobertura e a escala da prévia são fatores observáveis que explicam parte da percepção de nitidez; não foi feita uma medição perceptual ou de desempenho.

Foi comparado MSAA 1× e 4× por uma cópia temporária do pipeline em memória. O teste terminou com o asset original PC_RPAsset restaurado e nenhuma mudança persistente de qualidade. As capturas mostram suavização de algumas bordas com 4×, sem recuperar detalhe de textura. Não foi medido o custo de GPU.

[Comparação técnica](Validation/BallInteractionAA.json), [MSAA 1×](Images/BallInteraction/MSAA1.png), [MSAA 4×](Images/BallInteraction/MSAA4.png). Essas duas capturas antecedem o refinamento final da área circular.

Recomendação para comparação visual: mesmo enquadramento, resolução fixa, Game View maximizado quando necessário e escala 1×; confira também o arquivo PNG nativo. Os modelos, materiais e texturas originais não foram modificados para tentar aumentar a nitidez.

## Preservação e referências

A comparação com adc35f9 não encontrou diferenças nos 96 arquivos de assets anteriores, exceto a cena explicitamente excluída por receber novos objetos. Todos os 56 .meta anteriores foram preservados. GLBs, rig, animações, Controller, materiais, texturas e assets de qualidade continuam com o conteúdo original.

O gerador verificou os 236 transforms existentes no momento da montagem. A auditoria após Play Mode verificou 235 transforms fixos idênticos; a única diferença em memória foi a raiz do Canvas Screen Space Overlay, dirigida automaticamente pelo viewport. Seu bloco de transform serializado foi comparado com a base Git, descontando apenas a lista de novos filhos, e permaneceu igual. Essa diferença dirigida não representa movimento do modelo ou mudança de enquadramento.

Não foram encontrados scripts ausentes. A cena terminou salva. [Auditoria de cena](Validation/BallInteractionAssets.json), [preservação Git/LFS](Validation/BallInteractionPreservation.json).

A criação inicial está em [BallInteractionBuild.json](Validation/BallInteractionBuild.json); esse relatório registra a área inicial de 92 unidades. O prefab final utiliza 135, conforme o relatório final de resoluções. A URP acrescentou automaticamente um metadado de pasta em ProjectSettings; essa alteração incidental foi restaurada, sem alterar parâmetros gráficos.

## Ocorrências durante a validação

O Editor foi reaberto pelo usuário após uma recarga de assemblies exceder o prazo da ferramenta. O compilador havia concluído, mas a conexão e a inicialização demoraram. Não se usou uma execução anterior como prova de compilação de código novo.

As primeiras tentativas de mouse virtual não mantiveram o foco de forma confiável. Foram substituídas pela validação com mouse físico. A emulação não confiável foi removida do validador entregue.

Algumas repetições sintéticas interromperam o dwell por lacunas de atualização ou por esperas fixas que não garantiam que a saída tivesse sido observada pelo Player. O validador passou a aguardar o estado de rearme real e a permitir uma saída/reentrada explícita se houver interrupção. As regras de produção não foram relaxadas. A execução final passou com continuityRetries=0.

A comparação inicial de todos os transforms identificou a raiz do Canvas dirigida pelo tamanho da tela. O validador passou a relatá-la separadamente, e a preservação de seu valor serializado foi comprovada pela comparação Git.

Na sessão final, os erros adicionais de Console foram do transporte HTTP do Unity Pipeline (/api/commands) e houve aviso de Account API da Unity AI. Foram classificados como infraestrutura, sem alteração de autenticação ou pacotes. Nenhum Console foi limpo pelo agente. Ao terminar as verificações, compilationFailed=false e o Console visível informou zero erros e avisos. Gerador e validadores finais retornaram diagnostics vazio.

## Reprodução e limpeza

Com o Editor aberto e Play Mode ativo:

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 240 -- --file AgentScripts/ValidateBallInteraction.cs --entry ValidateBallInteraction.Run --timeout 240
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 180 -- --file AgentScripts/ValidateBallInteraction.cs --entry ValidateBallInteraction.CaptureResolutions --timeout 180
```

ManualMouse monitora uma tentativa com o mouse físico: mantenha o Game View em foco, saia do círculo e entre na bola sem clicar. O resultado é salvo em mouse-adapter.json.

Antes de encerrar os testes, execute Cleanup e RestoreResolution pelo mesmo script. Saia efetivamente de Play Mode e então execute Assets para a auditoria. Assets usa o snapshot local em Artifacts/BallInteraction/build-transforms-before.json, produzido pelo gerador; em outro checkout, estabeleça sua própria base antes de modificar a cena.

Na entrega, a fonte de mouse foi restaurada, os tamanhos de teste foram removidos, Play Mode foi encerrado e Run In Background voltou a false. Auto-tick permaneceu no estado anterior, ligado a 16 ms.

Guias consultados: Unity/unity-cli, unity-pipeline, scripts e capture do pacote instalado; Unity Essentials (implementação, input, UI, animação e validação); uGUI do pacote local. Não houve atualização de pacotes.

## Limitações

Não foi feito build de player nem teste em dispositivo físico com recorte de tela. A compreensão e a acessibilidade do pictograma/área precisam de avaliação de uso; a validação técnica não demonstra eficácia clínica.

A duração de 1 s e os limites de validade são configurações técnicas iniciais. Não há adaptação automática, calibração individual ou protocolo MediaPipe/EEG. O enum TrackedMotor e a interface de entrada preparam o ponto de integração, sem implementar rastreamento.

Shibi responde com a animação existente GivePaw e cauda; a bola não é buscada nem transportada. Caminhada, corrida, pontuação, loja e atividades adicionais permanecem fora desta etapa.

Configuração dos componentes, eventos e teste manual: [BallInteraction.md](BallInteraction.md).
