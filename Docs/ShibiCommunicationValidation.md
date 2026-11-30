# Validação da comunicação visual do Shibi

Execução em 30/11/2026, Unity 6000.6.3f1, uGUI 2.6.0, URP 17.6.0, Unity Pipeline 1.0.1. AGENTS.md lido integralmente. Foram usados os fluxos dos plugins Unity e Unity Essentials, sem atualizar pacotes.

## Versionamento e preservação

A branch codex/shibi-animacoes foi revisada por seus relatórios ShibiAssets.json e ShibiPlayMode.json, estado do Git e integridade LFS. O commit 908964b foi integrado por fast-forward à main e enviado ao repositório privado moon-byme/Petble. A implementação de comunicação está em feature/shibi-thought-bubbles.

Antes da implementação, o Editor continha um enquadramento de câmera e um objeto vazio já modificados pelo usuário. Foram preservados, salvos e registrados separadamente em 3e43ca0 (chore: preserve existing scene framing before communication UI). O sistema de UI não muda esses transforms. Backup de referências Git: Temp/restore/thought-bubbles/animations-baseline.bundle; cópia da cena em memória e manifesto de arquivos na mesma pasta, ignorada pelo Git.

A comparação final de SHA-256 verificou 126 arquivos da base: 125 idênticos e somente SampleScene alterada para acrescentar a camada de comunicação e referências. GLBs, materiais, texturas existentes, rig, clipes, Controller e todos os .meta anteriores permaneceram idênticos. Os 229 transforms anteriores foram comparados no Editor após sair de Play Mode, sem diferenças.

Evidências: [preservação dos arquivos](Validation/ShibiCommunicationPreservation.json), [auditoria da cena](Validation/ShibiCommunicationAssets.json) e [criação da camada](Validation/ShibiCommunicationBuild.json).

## Testes funcionais

[ShibiCommunicationPlayMode.json](Validation/ShibiCommunicationPlayMode.json) registra 52 verificações aprovadas. O Player avançou de frame 775 a 1301 durante a bateria; este número confirma execução real e não mede desempenho.

| Grupo | Verificado |
|---|---|
| Solicitação inicial | Um pedido Play em Idle; TailWag opcional ativo |
| Exclusividade | Pedido repetido e outras cinco necessidades rejeitados |
| Apresentação | Mostrar, trocar sprite, rejeitar null, ocultar com fade e expirar duração |
| Pausa | Prazo congelado; cauda própria suspensa e restaurada ao retomar |
| Propriedade da cauda | Limpeza libera apenas a cauda assumida pelo componente; valor externo pré-ativado é preservado |
| Corpo ocupado | Repousos lateral e sobre a barriga, Roll, GivePaw e LookAround rejeitam novos pedidos sem fila; o estado corporal não é interrompido |
| Ação externa | LookAround solicitado pelo teste mantém o pedido visual e suspende o reforço de cauda |
| Acompanhamento | Balão sobre a cabeça animada nos cinco comportamentos, dentro dos limites da tela |
| Bordas | Quatro cantos, com âncora temporária; modelo e câmera não são deslocados |
| Falhas de referência | Atrás da câmera, âncora ausente, câmera ausente e pictograma ausente tratados sem exceção do componente |
| Ciclo de vida | Desabilitar limpa apresentação/cauda; reabilitar restaura somente um pedido inicial |
| Entrada | Imagens e CanvasGroup não interceptam input; nenhum sistema de seleção implementado |

O teste amostra estados do Animator existente para avaliar a projeção da cabeça. As transições completas das animações já tinham sido verificadas na etapa anterior. Esta bateria não modifica os assets de animação nem introduz novas ações.

## Resoluções reais do Game View

O validador selecionou tamanhos fixos e aguardou Screen.width/height corresponderem. Os PNGs foram produzidos por ScreenCapture.CaptureScreenshot durante frames reais em Play Mode, sem composição, geração ou retoque.

| Resolução | Largura do retângulo do balão (px) | Largura do pictograma (px) | Limites |
|---|---:|---:|---|
| 1920×1080 | 340,0 | 165,6 | Dentro |
| 1280×720 | 226,7 | 110,4 | Dentro |
| 1024×768 | 220,0 | 107,2 | Dentro |
| 800×600 | 220,0 | 107,2 | Dentro |
| 720×1280 | 226,7 | 110,4 | Dentro |

O retângulo inclui a margem transparente da arte; as medidas não são uma avaliação clínica de legibilidade. A câmera conserva sua transformação, portanto o campo horizontal visível do quarto muda conforme a proporção da tela.

Dados: [ShibiCommunicationResolutions.json](Validation/ShibiCommunicationResolutions.json).

Capturas inspecionadas:

- [1920×1080](Images/ThoughtBubbles/Play-1920x1080.png), [1280×720](Images/ThoughtBubbles/Play-1280x720.png), [1024×768](Images/ThoughtBubbles/Play-1024x768.png), [800×600](Images/ThoughtBubbles/Play-800x600.png), [720×1280](Images/ThoughtBubbles/Play-720x1280.png).
- [Acompanhamento em repouso](Images/ThoughtBubbles/RestTracking.png), [substituição do pictograma](Images/ThoughtBubbles/Replacement.png), [ocultação](Images/ThoughtBubbles/Hidden.png).

![Resultado final no Game View](Images/ThoughtBubbles/Final.png)

## Revisões visuais

Primeiro passe: nuvem de fundo creme, contorno azul escuro, sombra discreta, bola coral/amarela/azul e ligação por três círculos. Foi avaliado no enquadramento existente, com o rosto do cachorro descoberto. [Captura do primeiro passe](Images/ThoughtBubbles/Review1.png), obtida pelo capture game_view do plugin (1920×1080 reduzido pela ferramenta a 1280×720).

Segundo passe: pictograma aumentado de 0,68 para 0,72 do menor lado do balão, círculos aumentados para 12/22/32 unidades de referência. O prefab foi atualizado em lugar de recriado, mantendo o GUID. Nova captura real e revisão das cinco resoluções: [resultado final](Images/ThoughtBubbles/Final.png). Não foi alterada a estética do quarto.

## Compilação, Console e restauração do Editor

A compilação final dos componentes retornou completed, compilationFailed=false, erros=0 e avisos=0. Gerador e validador terminaram com diagnostics vazio nas execuções finais.

O buffer histórico anterior continha seis erros, relacionados ao layout/autenticação do Editor. Durante esta etapa:
- O pacote Unity AI Assistant emitiu mais um aviso ambiental de Account API inacessível (seq. 29).
- A primeira compilação do validador encontrou um uso incorreto de JToken.Value; foi corrigido antes da bateria aprovada.
- A primeira limpeza das resoluções temporárias gerou cinco mensagens Invalid index (seq. 45–49), causadas pelo utilitário de teste fora de Assets. RemoveCustomSize precisava do índice absoluto, incluindo os tamanhos internos. O utilitário foi corrigido e executado novamente com sucesso.
- Uma verificação de preservação foi tentada antes da saída efetiva do Play Mode; a guarda impediu a auditoria até o Editor estar parado.
- Após as correções, não houve novas entradas de erro/aviso desde o cursor 49. Nenhum erro de runtime foi atribuído aos componentes de comunicação.

O Console não foi limpo pelo agente. Ao terminar, o Console visível informou zero erros/avisos, a cena estava salva, Play Mode encerrado e Run In Background=false. Auto-tick manteve o estado inicial, ligado a 16 ms. O tamanho original do Game View foi restaurado e os cinco tamanhos temporários removidos.

## Reprodução

Com Editor aberto neste projeto, entre em Play Mode e aguarde o pedido inicial. Então execute:

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 240 -- --file AgentScripts/ValidateShibiCommunication.cs --entry ValidateShibiCommunication.PlayMode --timeout 240
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble --timeout 180 -- --file AgentScripts/ValidateShibiCommunication.cs --entry ValidateShibiCommunication.CapturePass --timeout 180
unity command script run --caller plugin --skill unity-pipeline --project-path C:\Users\camar\Petble -- --file AgentScripts/ValidateShibiCommunication.cs --entry ValidateShibiCommunication.RestoreResolution
```

Saia efetivamente de Play Mode antes de executar ValidateShibiCommunication.Assets. Esse método usa o snapshot local produzido pelo gerador em Artifacts/ThoughtBubbles/transforms-before.json. Em outro checkout, use os relatórios versionados e estabeleça seu próprio snapshot antes de editar. Os relatórios locais e capturas são escritos em Artifacts/ThoughtBubbles e não entram automaticamente no Git.

## Arquivos e limites

Novos: dois componentes C#, ThoughtBubble.prefab, quatro imagens e respectivos .meta em Assets/UI/Shibi; dois scripts de autoria/validação fora de Assets; esta documentação, guia de configuração, relatórios JSON e capturas.

SampleScene recebeu somente a camada ShibiCommunication e referências aos objetos existentes, além do checkpoint anterior das mudanças que já estavam na memória do Editor. O Controller e seus clipes não foram editados.

Não foi feito build de player, teste em dispositivo físico/notch, medição de desempenho nem avaliação de compreensão dos pictogramas com crianças. O comportamento foi validado no Editor nas cinco resoluções descritas. A identificação da bola ainda precisa de avaliação de uso e deverá corresponder ao objeto acessível quando a atividade for implementada.

Somente Play está habilitado. Seleção da bola, caminhada, corrida, pontuação, loja, atividades motoras, Python e EEG permanecem fora desta etapa. Configurações e teste manual: [ShibiCommunication.md](ShibiCommunication.md).
