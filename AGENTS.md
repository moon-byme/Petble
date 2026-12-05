# AGENTS.md — Pediatric BCI Interface / Petble

## Research purpose
Research title: **Interface Cérebro-Máquina para Neuro-Habilitação de Membros Superiores em Crianças com Paralisia Cerebral**.

Petble is a playful 3D research interface, not a conventional pet simulator. The project proposes natural, accessible and eventually coadaptive brain-computer interaction (BCI/ICC) for upper-limb neuro-habilitation. A child-friendly virtual agent presents visual/auditory stimuli, computer vision measures motor interactions, and future EEG integration supports investigation of individualized sensorimotor cortical patterns. Reducing continuous verbal prompting does not remove human supervision. Neuroplasticity, clinical efficacy and semi-supervised/coadaptive learning are research goals, not established outcomes.

Use Brazilian Portuguese for user-facing communication and research documentation; English for code, identifiers, filenames and commits. O escopo funcional vigente está na seção Escopo do MVP — decisão de 01/12/2026.

## Provisional target population
- Children aged 2–5 years with unilateral spastic cerebral palsy (hemiparesis), levels II–III of Mini-MACS/MACS according to age and clinician assessment.
- GMFCS and communication characteristics may be recorded for characterization. MACS measures habitual manual ability, not global severity or isolated arm range.
- Accommodate verbal/nonverbal communication, different cognitive and motor abilities, and independent limb calibration. Do not assume bilateral symmetry or fine finger dexterity.
- This is a working design scope, subject to supervisor, clinical and ethics review; formal eligibility and intervention parameters remain open.

## Shibi and gameplay
Shibi, a friendly Shiba Inu, is the proactive virtual agent. Shibi can express a simulated need or playful intention within a supervised session plan. During free interaction, the child can also initiate an available activity through its contextual target in the room. The child responds through accessible upper-limb interaction, may choose among objects or rewards, and can request help, repetition, pause, refuse or stop. Never use simulated suffering, hunger penalties, blame or pressure to continue.

### Need presentation — approved design direction
A large pictorial thought bubble above Shibi is the primary communication mechanism, inspired by virtual pet games for preschool children. Shibi initiates the activity by showing a recognizable picture of the current need (e.g. paw, play/ball, affection, rest, music). The child identifies the pictured need and responds by selecting or interacting with the corresponding accessible object in the environment. Use clear, consistent illustrations matching the actual objects where possible; do not require reading, speech or color recognition alone. The bubble serves as a cue, not the primary selection target. Natural dog behavior (e.g. looking toward a toy, wagging its tail, play bow if available) and brief Portuguese narration may reinforce the cue, depending on the child's needs. Inspect actual animation clips first. Avoid rapid flashing. Begin with one need and one accessible object; introduce alternatives gradually and provide graded visual/audio guidance as needed. Exact timing, artwork, animation clips and cue sequence remain to be implemented and validated. Preserve the child's ability to request help, repeat, pause or stop.

### Escopo do MVP — decisão de 01/12/2026

O primeiro nível deve conter cinco atividades obrigatórias: dar patinha, bola, carinho, descanso e música. A amiga humana fica para expansão futura. Alimentação, banho, água e outras atividades de cuidado permanecem no backlog, não são requisitos deste MVP.

| Atividade | Fluxo previsto | Reutilização / limite atual |
|---|---|---|
| Dar patinha (GivePaw) | Shibi apresenta o pictograma; mostra a pata; alvo acessível próximo/abaixo da pata com orientação contextual; a criança aproxima e mantém a patinha-cursor; reação positiva e recompensa. | Animator já possui GivePawEnter/Hold/Exit; validar sincronização com a janela de seleção; não exigir contato físico preciso. |
| Bola (Fetch) | Shibi solicita a bola por pictograma; a criança seleciona o objeto destacado por permanência; feedback positivo; depois introduzir cor, tamanho e posição. | Balão de Play já implementado; criar bola e alvo interativo. Caminhada/corrida/busca não estão implementadas; usar resposta disponível até existir animação validada. |
| Carinho (Affection) | Pictograma de carinho; região ampla indicada junto à cabeça; cursor em forma de patinha; interação acessível de aproximação/permanência ou movimento simples, configurável. | Reaproveitar TailWag como feedback; não exigir gesto de dedos ou trajetória precisa. |
| Descanso (Rest) | Shibi solicita repouso; criança confirma por alvo acessível; Shibi deita e depois retorna a Idle por tempo configurável ou nova interação. Pausa real continua disponível e não depende de completar a atividade. | RestMode 1/2 e transições já documentados; não presumir sono clínico nem penalizar interrupção. |
| Música (Music) | Pictograma musical; elementos grandes, como notas, selecionáveis pela patinha-cursor; cada seleção produz som suave; padrões e sequências opcionais em etapas posteriores. | Criar interação sonora e alvos; volume independente, possibilidade de silenciar e evitar exigência de ritmo. |

### Core loop

1. Iniciar sessão supervisionada com rastreamento ativo quando disponível; durante o desenvolvimento, utilizar mouse/debug pelo mesmo contrato de entrada.
2. Shibi pode apresentar uma solicitação no balão pictográfico. Durante a interação livre, a criança pode se aproximar de um alvo contextual disponível.
3. Destacar o alvo acessível da atividade. O cursor principal é uma patinha virtual; não mostrar uma mão humana fixa. Usar guias contextuais apenas quando úteis.
4. Receber tentativa motora, validar entrada e progressão. Começar com seleção por permanência (dwell) configurável, progresso visível e cancelamento ao sair; não exigir clique, arrastar ou destreza fina.
5. Oferecer assistência graduada e possibilidade de repetir, recusar, pausar ou parar. Distinguir ausência de resposta e perda de rastreamento.
6. Confirmar uma única conclusão, oferecer feedback positivo, registrar o resultado e creditar patinhas conforme as regras do MVP.
7. Mostrar patinhas indo ao indicador como feedback visual (animação proposta); intervalo livre inicial de 7 s, ajustável, com comportamentos de Idle/TailWag/LookAround quando seguros. Depois, próxima solicitação conforme plano supervisionado.

### Interação contextual — decisão de 05/12/2026

Descanso e Dar patinha podem começar por convite ou espontaneamente ao aproximar o cursor do tapete ou da pata dianteira e completar a permanência. Os halos aparecem no convite e durante a aproximação livre. Não há fileira de ícones. A criança pode trocar uma solicitação pendente, mas uma atividade confirmada tem exclusividade até o retorno a Idle e o intervalo subsequente de sete segundos. A entrada precisa ser válida e passar fora dos alvos antes de armar espontaneamente. A telemetria identifica quem iniciou a tentativa. Bola, carinho e música continuam planejados para alvos contextuais, sem execução nesta etapa.

### Motivation and progression — MVP

- Primeira conclusão de cada uma das cinco atividades: +4 patinhas; cada repetição concluída da mesma atividade: +1 patinha. Cinco primeiras conclusões totalizam 20; mais cinco repetições totalizam 25.
- Ao alcançar 25 patinhas, desbloquear um acessório de Shibi e o nível 1. Desbloqueio único e registro por atividade; definir aparência do acessório e persistência entre sessões em etapa própria. Não cobrar por necessidades básicas.
- Separar pontos recreativos de métricas científicas. Não deduzir pontos, impor competição, usar penalidades de velocidade ou pressão. Valorizar tentativas com feedback amigável, sem alterar a regra de pontuação definida.
- Prevenir duplicação por callbacks, permanência contínua, pausa/resume e eventos repetidos. Uma confirmação válida por tentativa; testar primeira conclusão, repetição e limiar 25.

### Ordem de implementação recomendada

Primeiro incrementar a interação comum com mouse/debug e dwell; usar Descanso como prova técnica mais simples (alvo único e RestMode existente). Dar patinha é a primeira atividade motora recomendada após a base, usando GivePaw e um alvo amplo, antes de Carinho, Bola e Música. A ordem de implementação é uma recomendação técnica, não uma restrição da sessão infantil. Reutilizar a comunicação existente e não introduzir cinco sistemas de interação independentes.

### Expansões posteriores

Alimentação com contagem, busca com conceitos espaciais, cuidados diários, reconhecimento de emoções, comunicação inspirada em CAA e cooperação com cuidador/amiga humana são possibilidades posteriores; não compõem o primeiro nível. Não alegar benefícios clínicos ou sociais sem validação.

### Independent adaptations
- Motor: individual comfortable workspace, gain/sensitivity, target size, distance, position, smoothing, dwell and response window.
- Educational: number of alternatives, concept complexity, memory and sequencing.
- Communication: pictograms, brief instructions, repetition, demonstrations and visual/audio cues.
Start with transparent configurable rules and approved bounds before ML. Example assistance: request → static highlight → directional cue → demonstration → easier target. Log configuration and changes with reason/time; allow supervisor override. Preserve comparable experimental conditions when required. Do not automatically change all dimensions at once or infer cognitive deficits from unsuccessful movement.

Music should be gentle, optional and independently adjustable from narration/effects. Log stimulus onsets and control auditory/visual conditions for EEG. Always support pause/stop.

## Current repository and proposed distributed architecture

Estado verificado na main em 01/12/2026: o repositório privado moon-byme/Petble contém o projeto Unity (Assets, Packages, ProjectSettings), SampleScene, o quarto e Shibi. A documentação registra clipes e Animator preparados e validados, incluindo Idle, RestSide, RestBelly, GivePaw, Roll, LookAround e TailWag. A camada de comunicação visual já apresenta um balão pictográfico de Play com bola e reforço de cauda, mas não implementa seleção ou tarefa motora. Consultar [ShibiAnimations](Docs/ShibiAnimations.md), [ShibiCommunication](Docs/ShibiCommunication.md) e respectivos relatórios de validação. Não confundir documentação de etapas anteriores com o escopo vigente.

O protótipo Python de visão computacional é separado e não está presente na árvore main consultada. Preservar seu MediaPipe Pose Landmarker/OpenCV, rastreamento de ombros, cotovelos e punhos, calibração, trajetórias e métricas. Verificar a localização e o estado do código antes de integração; não presumir execução ou integração existentes.

### Responsabilidades dos componentes (arquitetura alvo)

| Componente | Responsabilidade |
|---|---|
| Python / Tracking | Webcam, inferência de pose, calibração por braço, coordenadas, qualidade/validade, trajetórias e medidas motoras. |
| TrackingBridge | Transporte local versionado entre processos Python e Unity; contrato de mensagem, timestamp, validade, rejeição de amostras antigas, desconexão/reconexão. Protocolo concreto ainda a decidir e testar. |
| Unity / Input + Interaction | Adaptadores mouse/debug e tracking; cursor-patinha, alvo, dwell e cancelamento; interface de entrada comum para todas as atividades. |
| Unity / Pet + Activities | Máquina de estados de sessão/atividade, balão, Animator, regras de conclusão, assistência, feedback, recompensas, pausa/stop. |
| Telemetry | IDs de sessão/tentativa, marcadores de eventos, configuração e sincronização de relógios; persistência e análise de dados anonimizados. |
| EEG (futuro) | Aquisição e processamento separados, sincronizados com estímulos e eventos comportamentais; ainda não implementado. |

Fluxo planejado: webcam → Python → TrackingBridge → adaptador Unity → cursor e atividade → feedback/telemetria. O adaptador mouse permite validar a lógica sem webcam. Não tratar o protótipo mouse/webcam como ICM baseada em EEG já concluída.

Preservar lateralidade anatômica, processar quadros não espelhados e espelhar somente apresentação/interação quando apropriado. Calibrar cada braço em espaço confortável individual, suavizar coordenadas, tratar baixa confiança, oclusão e perda de conexão sem completar automaticamente uma tarefa ou atribuir fracasso. Não exigir simetria ou gestos finos. Rastreamento ativo durante a sessão prevista, exceto pausa/stop e condições de privacidade/segurança; não gravar vídeo por padrão. Separar coordenadas brutas de cursor ajustado. O protocolo deve documentar versão, timestamp, braço, origem/intervalo de coordenadas e qualidade; persistência e transporte ainda não foram escolhidos.

Não misturar o protótipo Python e o projeto Unity no Git sem decidir o layout. Preservar LFS, .meta/GUIDs, modelos e configurações; excluir Library, Temp, Logs, Obj, builds e dados sensíveis.

## Research data and safeguards
Candidate records: anonymized session/trial identifiers, arm, calibration/configuration, tracking quality, raw/mapped coordinates, target, instruction/stimulus onsets, movement onset/offset, response time, movement duration, trajectory length, amplitude, velocity, movement regularity, dwell, success, assistance, pauses and adaptations. Document units, coordinate frames and thresholds. Distinguish refusal, timeout, tracking loss, assisted and unassisted completion. Missing is not zero. Cursor speed is not physical arm velocity. Trunk compensation is exploratory and requires suitable tracking/validation.

Webcam estimates require validation before clinical interpretation. Never classify MACS/Mini-MACS/GMFCS automatically, diagnose or infer comprehension, fatigue or neural reorganization from isolated measurements. Keep game score independent from research outcomes.

Future EEG: explore mu/beta ERD/ERS relative to a defined baseline, synchronize behavioral/stimulus events and document artifacts/confounds. Typically developing children's cortical patterns are a research reference, not a normalization target. Semi-supervised/coadaptive modeling is a later exploratory stage with validation and researcher oversight.

Research prototype only; no validated therapy or medical device claims. Obtain ethics approval, guardian consent, age-appropriate assent where applicable, and qualified clinical supervision before involving children. Respect withdrawal, comfort and data minimization. Regardless of repository visibility, never commit identifiable participant information, webcam recordings, EEG recordings, consent documents or secrets. Use synthetic test data and review data handling before real collection.

## Incremental plan

1. Base já documentada: Unity, cena, câmera, materiais, Animator, balão de Play. Confirmar runtime e editor local antes de editar; não duplicar componentes.
2. Implementar entrada comum mouse/debug, cursor-patinha, alvo único, dwell com progresso e confirmação única. Prova técnica: Descanso com RestMode e retorno seguro a Idle.
3. Implementar Dar patinha, sincronizando alvo com GivePaw; testar acessibilidade e estados. Reutilizar base para Carinho, Bola e Música até completar as cinco atividades.
4. Implementar contador de patinhas, regras +4/+1, desbloqueio 25/nível 1, fluxo de solicitação, feedback, pausa/ajuda/repetição/stop, intervalo livre e registro de eventos.
5. Implementar configurações motoras, educativas e comunicativas independentes e assistência por regras com supervisão.
6. Integrar Python via contrato local versionado; validar coordenadas, lateralidade, validade, latência, desconexão e equivalência da entrada.
7. Consolidar telemetria, testes e análise de sessão; revisar protocolos de pesquisa, segurança e privacidade.
8. Expandir atividades, personalização e EEG/coadaptação somente após pré-requisitos e aprovação.

Critérios mínimos de aceitação do primeiro incremento: alvo acessível, progresso visual, confirmação única, cancelamento ao sair, sem pontos duplicados, controle de pausa/stop e retorno seguro do Animator. Validar Play Mode e Console; testar seleção inválida, repetição, cancelamento e perda de entrada quando aplicável. Não relatar testes ou funcionalidade como concluídos antes de verificação.

## Agent workflow
- Inspect current branch and existing code before edits. Use Unity and Unity Essentials plugins if available; verify their capabilities rather than assuming direct editor access.
- Make small reviewable changes; preserve working tracking, calibration, materials, geometry, rig, animations and transforms unless changes are explicitly requested and justified.
- Preserve Unity .meta files and GUIDs; use supported editor workflows for scenes/prefabs.
- Use English identifiers, modular code, explicit states, configurable parameters, documented contracts. Avoid unnecessary dependencies, additional motion sensors, mandatory fine-hand gestures and large refactors.
- Test normal path, tracking loss, wrong target, repeat selection, no response, assisted completion, pause/reset/stop, missing asset and input substitution. Report actual tests and anything not run.
- Report changed files, assumptions, limitations and next steps. Do not claim proposed or untested functionality is implemented. Ask before changing clinical scope or collecting real participant data.

## Approved rest and progression implementation direction (2026-12-01)
- Rest on the existing rug replaces the automatic ball request for now. Preserve ball files and disable its scene objects; do not develop a new ball.
- Use the existing RestSide sequence (RestMode=1) and its natural enter/exit transitions; never move Shibi, the rug, the bed or the camera to implement this activity.
- The thought cloud shows three original ascending Z glyphs; selection occurs on a warm soft golden rug halo with configurable dwell and a reusable paw cursor.
- A interface de jogo não usa menu de atividades. Descanso e Dar patinha são os alvos ativos desta etapa.
- Approved recreational rewards: first completion of each implemented activity +4 paws; each repeat +1. Each completion has a unique receipt. No penalties or duplicated rewards.
- The initial HUD shows 0/25 paws and level 0. Level 1 requires all five mandatory activities implemented and completed at least once plus 25 paws. Repeated rest alone must never unlock it.
- The mandatory MVP catalog is rest, play, affection, give-paw and music; only rest and give-paw are enabled in this stage. Do not treat unimplemented activities as completed.
- Prepare an accessory unlock event at level 1; do not equip or unlock an accessory while the gate is incomplete.
- Show four separate gently floating reward paws on first completion, one on repeats, traveling to the badge with visual count increments on arrival.
- Provide at least seven free seconds between completed activities, pause/resume/cancel/repeat. After eight individual sleep Z emissions fade, wake naturally through RestSideExit to Idle; never log natural waking as cancellation. Do not impose a rigid activity order or automatic mission loop.
- Preserve the existing communication, animation and input architecture. Unity owns presentation/tasks/rewards; future Python owns tracking/calibration/motor metrics. No effective Python/EEG integration in this stage.
- These approved reward values supersede the earlier illustrative motivation values for this implementation. Ball/fetch remains a deferred activity, not the active default.
- Commit and push the feature branch and open a PR for user review; do not merge without review.
