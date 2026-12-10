# Animações do Shibi

Preparação de 30/11/2026 em Unity 6000.6.3f1 / URP, com glTFast 6.21.0 e Unity Pipeline 1.0.1.

## Origem e preservação

Fonte: Assets/Molder/Dog/baby.glb, subasset PixCap Animation (35,708333 s). São 121 juntas, 1.260 curvas de transforms, um material, três texturas e nenhum blend shape. O clipe importado informa 60 fps, mas os quadros de origem usados no corte têm passo de 1/24 s. Os índices abaixo começam em zero; os limites indicam os instantes incluídos.

O GLB, o importador, a malha, o rig, os materiais e as texturas foram preservados. A raiz baby continua com posição (-259.1, -121.1, -217.5), rotação (0, 0, 0) e escala (25, 25, 25). A escala interna 0,01 também foi mantida. O único override novo na SampleScene é a referência m_Controller do Animator.

Créditos e restrições dos modelos/texturas: [AssetLicenses.md](AssetLicenses.md). As animações derivadas mantêm a atribuição do cachorro a LasquetiSpice, CC BY 4.0.

## Clipes independentes

Pasta: Assets/Animations/Shibi/Clips. Todos usam curvas locais, sem Avatar humanoide e sem Animation Events.

| Clipe | Quadros da fonte (24 fps) | Intervalo da fonte (s) | Duração (s) | Repetição |
|---|---:|---:|---:|---|
| Idle | 812–846 | 33,833333–35,250000 | 1,416667 | Sim |
| RestSideEnter | 35–70 | 1,458333–2,916667 | 1,458333 | Não |
| RestSide | 106–132 | 4,416667–5,500000 | 1,083333 | Sim |
| RestSideExit | 135–178 | 5,625000–7,416667 | 1,791667 | Não |
| RestBellyEnter | 203–216 | 8,458333–9,000000 | 0,541667 | Não |
| RestBelly | 273–309 | 11,375000–12,875000 | 1,500000 | Sim |
| RestBellyExit | 402–428 | 16,750000–17,833333 | 1,083333 | Não |
| Roll | 216–260 | 9,000000–10,833333 | 1,833333 | Não |
| GivePawEnter | 428–439 | 17,833333–18,291667 | 0,458333 | Não |
| GivePawHold | 439–513 | 18,291667–21,375000 | 3,083333 | Não |
| GivePawExit | 513–534 | 21,375000–22,250000 | 0,875000 | Não |
| LookAround | 607–784 | 25,291667–32,666667 | 7,375000 | Não |
| TailWag | 812–846 | 33,833333–35,250000 | 1,416667 | Sim |

RestSide é repouso lateral; RestBelly é repouso sobre a barriga, com a cabeça erguida. Não se atribuiu sono ou intenção emocional às poses. GivePaw utiliza a pata dianteira esquerda do rig.

Os primeiros trechos sentados tinham emendas desfavoráveis, por isso Idle veio do trecho final. Idle, RestSide, RestBelly e TailWag recebem uma correção gradual nos últimos seis quadros (0,25 s) da cópia derivada, fechando valores e tangentes no início do ciclo. As curvas anteriores à janela de fechamento são preservadas. O recorte mantém chaves e tangentes da fonte, inclusive nas bordas, e evita chaves quase coincidentes causadas pela precisão de float.

TailWag contém somente as 70 curvas das sete juntas da cauda. Os demais clipes contêm as 1.260 curvas de pose completa. Idle mantém os micromovimentos originais, inclusive os da cauda; a camada Tail permite comandar a cauda separadamente, também durante repouso.

## Controller e parâmetros

Controller: Assets/Animations/Shibi/Shibi.controller.

| Parâmetro | Tipo | Uso |
|---|---|---|
| RestMode | Int | 0 = acordado/Idle; 1 = repouso lateral; 2 = repouso sobre a barriga |
| Roll | Trigger | Deita, rola, volta a sentar e retorna a Idle |
| GivePaw | Trigger | Levanta, mantém e abaixa a pata; retorna a Idle |
| LookAround | Trigger | Vira a cabeça, mantém o olhar lateral, retorna e volta a Idle |
| TailWag | Bool | true repete a cauda; false encerra a sobreposição |

Base Layer começa em Idle. Os subestados RestSide e RestBelly têm Enter, Rest e Exit. Roll tem Enter, Roll e Exit; reutiliza as transições verificadas de deitar/voltar a sentar. GivePaw tem Enter, Hold e Exit. LookAround é uma ação completa.

A camada Tail usa uma máscara restrita às sete juntas da cauda, peso 1 e modo Override. Seu estado inicial Off não contém movimento; Wag usa TailWag. Todos os estados usam Write Defaults desativado. Apply Root Motion permanece desativado: deslocamentos do COG continuam dentro do esqueleto, sem mover a raiz da cena.

Ações Roll, GivePaw e LookAround entram somente a partir de Idle com RestMode = 0. Não interrompem transições corporais. Solicitações de repouso são atendidas quando o corpo retorna a Idle. Um trigger acionado enquanto ocupado pode permanecer pendente no Animator; scripts futuros devem testar o estado Idle antes de solicitar uma ação ou limpar triggers pendentes. Repetir SetTrigger antes do consumo representa uma solicitação, não uma contagem.

O fechamento de uma transição por Exit Time acontece após o clipe completo. Blends curtos (até 0,16 s) acomodam diferenças entre as poses de origem sem remover deslocamentos do COG. Não foi normalizado o root do esqueleto.

## Teste manual no Unity

1. Abra Assets/Scenes/SampleScene.unity e selecione baby. Confirme Shibi no campo Controller do Animator.
2. Entre em Play Mode. Use a aba Scene e F com baby selecionado para enquadrar o cachorro sem mudar câmera, posição ou escala do projeto.
3. Abra Window > Animation > Animator. Em Parameters, comece com RestMode = 0 e TailWag desmarcado. Observe Idle por alguns ciclos.
4. Defina RestMode = 1, aguarde o repouso lateral e volte a 0. Repita com 2 para o repouso sobre a barriga.
5. Já em Idle, clique no trigger Roll, depois GivePaw e depois LookAround, aguardando cada ação terminar antes da seguinte.
6. Marque TailWag, observe vários ciclos e desmarque. Repita durante um repouso para conferir que a cauda não move o restante do corpo.
7. Use Pause/Resume do Editor para inspecionar quadros. Saia de Play Mode para restaurar o estado de edição.

Exemplos para scripts futuros, recebendo uma referência explícita ao Animator:

```csharp
animator.SetInteger("RestMode", 1); // Repouso lateral.
animator.SetInteger("RestMode", 0); // Sair do repouso.
animator.SetTrigger("Roll");        // Solicitar apenas quando Idle.
animator.SetTrigger("GivePaw");
animator.SetTrigger("LookAround");
animator.SetBool("TailWag", true);
animator.SetBool("TailWag", false);
```

Não há caminhada, corrida, busca, balões, pontuação ou atividades motoras nesta implementação.

## Reprodução da preparação e validação

Os scripts de autoria ficam em AgentScripts, fora de Assets, e não entram no player. Requerem o Unity Pipeline já instalado e o Editor aberto neste projeto.

Com SampleScene salva, sem alterações pendentes e fora de Play Mode:

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 240 -- --file AgentScripts/BuildShibiAnimations.cs --entry BuildShibiAnimations.Build --timeout 240
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 180 -- --file AgentScripts/BuildShibiAnimations.cs --entry ValidateShibiAnimations.Assets --timeout 180
```

Build atualiza somente os assets derivados e a referência do Controller, mantendo seus GUIDs. Interrompe se o SHA-256 da fonte diferir do revisado ou se a cena estiver suja. A análise de escolha das emendas está em ShibiAnimationAnalysis.cs.

Em Play Mode, ValidateShibiAnimations.PlayMode verifica estados, ações completas, repetição, máscara da cauda, pausa/retomada, habilitação e invariantes das raízes. Os testes usam avanço determinístico do Animator a 60 passos/s e também confirmam que os frames reais do Player estão avançando; isso não é uma medição de desempenho em tempo real.

Artifacts/Shibi contém os relatórios locais detalhados e as prévias, ignorados pelo Git. [ShibiAnimationValidation.md](ShibiAnimationValidation.md) registra as evidências e limitações da execução entregue.

## Expressão de repouso — camada opcional RestFace

A atividade de descanso acrescenta uma terceira camada, RestFace, com peso padrão zero e AvatarMask somente em jaw_jnt.41. RestMouthClosed.anim contém quatro curvas constantes de rotação local, derivadas do quadro 341 da PixCap original (24 fps). RestPoseController mistura o peso durante o repouso e o restaura a zero no despertar. As duas camadas anteriores, parâmetros e clipes corporais permanecem preservados. Inspeção do rig, configuração e capturas: [SleepSignalsAndExpression.md](SleepSignalsAndExpression.md).

## Suavização atual de RestSide.Enter

O clipe bruto permanece com 1,458 s e curvas intactas. No Animator, Enter usa velocidade 0,6489; a entrada a partir de Idle usa blend 0,24 s e a emenda para Rest, 0,28 s. O repouso estável foi atingido em 2,533 s. Demais estados, clipes, saída e camada facial preservados. Gravações, validação e reaplicação focada: [RestEntrySmoothing.md](RestEntrySmoothing.md).

## Clipe próprio de Carinho — 08/12/2026

`Assets/Resources/Affection/Response.anim`: 4,75 s, 30 fps de autoria, 145 amostras e 76 curvas de rotação sobre 19 juntas (pescoço, cabeça, mandíbula, bases e pontas das orelhas, bases das pálpebras e cauda). Reaproveita o material existente e cria a sequência de elevação discreta, inclinação para a esquerda, orelhas relaxadas, fechadinha dos olhos, cauda e retorno. A pose facial fechada foi localizada na fonte aos 1,416667 s; a pose de cabeça aos 0,6 s é usada parcialmente. Não altera as curvas originais.

A atividade amostra o clipe em LateUpdate e mistura/restaura apenas suas juntas. Animator, máscaras, rig e modelo permanecem preservados. Recompensas e conclusão continuam no sistema comum, sem Animation Events. Autoria: `AgentScripts/BuildAffectionResponse.cs`; validação do movimento: `AgentScripts/ValidateAffectionResponse.cs`. [Configuração, evidências e gravação](AffectionActivity.md).
