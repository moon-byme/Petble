# Comunicação visual do Shibi

Implementação de 30/11/2026, Unity 6000.6.3f1 / uGUI 2.6.0. Cena: Assets/Scenes/SampleScene.unity.

## Comportamento desta versão

Ao entrar em Play Mode, Shibi permanece em Idle e solicita Play uma única vez, após 1,5 s. Aparece uma nuvem com uma bola e três círculos ligando o pensamento à cabeça. A solicitação permanece até ser encerrada; não há decaimento, punição ou fila de necessidades. Não há seleção da bola nem tarefa motora nesta etapa.

A necessidade é uma intenção lúdica simulada. Os valores Hunger, Thirst, Hygiene, Rest e Affection estão no enum para expansão, mas TryRequest rejeita todos eles nesta versão. BallAlternate representa outra aparência da mesma bola, usada apenas na validação da substituição de pictogramas.

## Objetos e componentes

A raiz ShibiCommunication contém Canvas em Screen Space Overlay, CanvasScaler e PetNeedsController. Seu filho é uma instância de Assets/UI/Shibi/ThoughtBubble.prefab com ThoughtBubbleController, CanvasGroup, Cloud, Pictogram e ThoughtDot1–3. A câmera e o osso head_jnt.40 são referências da cena; o prefab não incorpora o cachorro.

O Canvas usa referência 1920×1080 e Match Width Or Height = 0,5. Não possui GraphicRaycaster nem EventSystem: esta camada apenas comunica, não recebe cliques. Todas as imagens têm Raycast Target desativado; CanvasGroup não é interativo nem bloqueia raycasts.

ThoughtBubbleController projeta a posição da cabeça pela câmera em LateUpdate, depois da animação. SmoothDamp reduz oscilações; tamanho e posição são limitados à interseção entre Screen.safeArea e o viewport da câmera. A posição é reajustada ao mudar a resolução. Atrás da câmera ou sem referências válidas, o balão fica invisível. Nenhum transform da câmera ou do modelo é ajustado pelo componente.

O pictograma permanece quadrado e usa Preserve Aspect. O tamanho mínimo físico do balão é ajustado em telas pequenas, respeitando o espaço disponível. Os círculos seguem o segmento entre a cabeça projetada e a nuvem; são limitados à área segura e desaparecem quando não há espaço entre ambos. Não há texto, áudio, pisca-pisca ou interação obrigatória.

## Configuração no Inspector

| Campo | Padrão | Efeito |
|---|---|---|
| Bubble Size | 340 × 230 | Tamanho nas unidades do Canvas |
| Screen Offset | (110, 190) | Deslocamento da nuvem relativo à cabeça projetada |
| World Offset | (0, 2, 0) | Pequeno deslocamento em unidades da cena antes da projeção |
| Screen Padding | 24 | Margem da área segura em unidades do Canvas |
| Minimum Screen Width | 220 | Largura mínima em pixels, limitada ao espaço disponível |
| Pictogram Scale | 0,72 | Proporção do pictograma em relação ao menor lado da nuvem |
| Position Smooth Time | 0,18 s | Suavização da posição |
| Display Duration | 0 | Zero mantém a apresentação até Hide |
| Fade In / Fade Out | 0,32 / 0,25 s | Transições sem alternância abrupta |
| Default Image | Ball | Pictograma usado por Show sem imagem explícita |
| Request Play On Enable | true | Uma solicitação inicial por habilitação |
| Initial Delay | 1,5 s | Espera antes da solicitação inicial |
| Play Request Duration | -1 | Herda Display Duration do balão |
| Reinforce Play With Tail | true | Sobreposição opcional da cauda quando o corpo está em Idle |

O prefab guarda aparência e comportamento de apresentação. As referências Canvas, World Camera e Follow Target são configuradas na instância da cena. Para reutilizar em outra cena, associe estas referências pelo Inspector ou Configure.

## API pública

```csharp
// Necessidade: aceita Play somente se não estiver pausado, ocupado ou com pedido ativo.
bool accepted = needs.TryRequestPlay();
needs.SetPaused(true);
needs.SetPaused(false);
needs.ClearNeed();       // Fade suave, libera apenas a cauda controlada pelo componente.
needs.ClearNeed(true);   // Limpeza imediata para reset/desabilitação.

// Apresentação genérica, independente de novas necessidades.
bubble.Show(sprite, 4f); // Duração conta após estar visível.
bubble.Show(sprite, 0);  // Até ocultar.
bubble.Show();           // Imagem e duração do Inspector.
bubble.ReplaceImage(otherSprite); // Fade para trocar; mantém o tempo restante.
bubble.Hide();
```

Show retorna false quando não pode apresentar. ReplaceImage rejeita null e uma apresentação já encerrada. Uma nova imagem substitui a anterior; não existe fila. Hidden é emitido ao concluir a ocultação; PetNeedsController usa esse evento para encerrar sua solicitação, inclusive por duração ou desabilitação.

SetPaused congela o prazo de apresentação e suspende a cauda que o componente possui. Não pausa toda a simulação nem o Animator; o controle global da sessão será outra camada. Sem resposta, o pedido padrão permanece estático, sem pressão temporal e sem repetição automática. ClearNeed cancela também a solicitação inicial ainda pendente.

## Integração com as animações

O Controller existente permanece Assets/Animations/Shibi/Shibi.controller, documentado em [ShibiAnimations.md](ShibiAnimations.md). Base Layer começa em Idle.

PetNeedsController não usa SetTrigger, Animator.Play, CrossFade nem muda RestMode. Aceita uma nova solicitação somente com o corpo em Base Layer.Idle, sem transição. Uma tentativa durante outro comportamento retorna false e é descartada, sem interromper o corpo ou ficar pendente.

O reforço utiliza exclusivamente o bool TailWag existente. Se estava false, o componente assume seu uso e libera ao limpar, pausar, desabilitar ou sair de Idle. Retorna ao reforço quando o corpo volta a Idle com o pedido ainda ativo. Se TailWag já estava true antes do pedido, não assume sua propriedade e não o desmarca ao terminar. Scripts futuros devem coordenar a propriedade do mesmo parâmetro quando atuarem simultaneamente.

O balão pode continuar acompanhando a cabeça durante outro comportamento, mesmo quando a cauda é suspensa. Os testes de acompanhamento exibem o balão sobre os repousos, Roll, GivePaw e LookAround; isso não ativa essas ações como expressão de necessidades.

## Teste manual

1. Abra SampleScene e entre em Play Mode. Após 1,5 s, observe Idle, a bola, a nuvem e a cauda.
2. Selecione ShibiCommunication. No menu de contexto de PetNeedsController, use Play/Clear, Play/Request, Play/Pause e Play/Resume.
3. Em ThoughtBubble, use Preview/Hide e Preview/Show configured image. Para testar outra imagem, altere Default Image para BallAlternate e use Preview/Show configured image com o balão visível. Observe desaparecer, trocar e reaparecer.
4. Para testar tempo, limpe a necessidade, configure Display Duration = 3 e use Preview/Show configured image. O balão deve ocultar após a apresentação completa. Zero restaura a duração indefinida.
5. Use os parâmetros do Animator conforme ShibiAnimations.md, aguardando Idle antes de cada trigger. O pensamento deve acompanhar a cabeça; uma nova solicitação durante uma ação deve ser rejeitada.
6. Confira o Game View em 1920×1080, 1280×720, 1024×768, 800×600 e 720×1280. A nuvem deve permanecer inteira e o rosto visível no enquadramento existente.
7. Saia de Play Mode para descartar mudanças temporárias do teste. Não use Apply sobre os modelos.

Os menus de contexto são ferramentas de Inspector para teste, não controles apresentados à criança.

## Autoria e verificação

AgentScripts/BuildShibiCommunication.cs cria somente a nova camada de UI e verifica os transforms existentes. Build se recusa a recriar a camada se ela já existe; edite a instância/prefab em lugar de duplicar. RefineReadability aplica o segundo passe visual no prefab existente e mantém seu GUID.

As quatro imagens em Assets/UI/Shibi/Art são rasterizações de formas matemáticas descritas no gerador, sem fontes, pacotes de ícones ou imagens externas. Não se gerou nem editou material visual dos modelos. Os créditos e restrições dos assets existentes continuam em [AssetLicenses.md](AssetLicenses.md).

Guias consultados: Unity Essentials (implementação e validação), Unity/create-ui e documentação local uGUI UICanvas, HOWTO-UIMultiResolution, CanvasScaler, UIBasicLayout e RectTransform, correspondentes ao pacote instalado. Nenhum pacote foi atualizado.

Evidências: [ShibiCommunicationValidation.md](ShibiCommunicationValidation.md). Os scripts de teste ficam fora de Assets e não entram no player.
