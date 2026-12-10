# Cena somente com o quarto — 09/12/2026

Por solicitação da usuária, a SampleScene deixa de instanciar cozinha, sala e os demais elementos fora do quarto. A remoção foi feita pelo Editor sobre a instância do prefab importado, com overrides de objetos removidos; não houve edição manual do YAML, recorte destrutivo de meshes ou exclusão de materiais/texturas compartilhados.

A inspeção inicial encontrou 86 MeshRenderers e agrupamentos por material contendo vários móveis. Os limites dos triângulos foram conferidos antes da seleção da lista explícita de objetos. Foram retiradas 54 instâncias, incluindo Object_66, uma peça de teto estacionada abaixo e fora da área útil. Permanecem 32 MeshRenderers e 12.404 triângulos, dos 19.376 originais instanciados. Nenhum objeto preservado foi parcialmente recortado: todos mantêm mesh, materiais e matriz de transformação originais. A cama do Shibi (Mesh_0), tapetes, móveis, paredes, piso e janela vistos no jogo permanecem intactos.

O arquivo fonte `Assets/Molder/Room/room_clean.glb` permanece integral e com o mesmo hash/GUID. É uma fonte reutilizável; pode conter a casa completa no importador e nas dependências do projeto. Esta mudança limpa a cena de jogo, sem prometer redução equivalente no tamanho do arquivo ou do build. Os materiais e texturas compartilhados continuam disponíveis para o quarto.

Não havia referências de componentes externos aos objetos retirados. A câmera, Shibi, luzes, alvos, bola desativada e componentes de atividades não foram movidos nem removidos. A mudança serializada limita-se a 54 overrides adicionais de objetos removidos e ao índice de inserção de um objeto já adicionado, recalculado pelo Editor. A remoção persistiu após reabrir a cena salva.

A comparação de duas renderizações com a mesma câmera antes e depois registrou **zero pixels diferentes** em 1280×720. A câmera temporária da vista superior foi posicionada abaixo do teto exclusivamente para inspecionar o interior; a câmera do jogo não foi alterada.

[Antes, câmera do jogo](Images/Bedroom/BeforeGame.png) · [Depois, câmera do jogo](Images/Bedroom/AfterGame.png)

![Somente o quarto, vista de inspeção superior](Images/Bedroom/AfterTop.png)

[Casa antes da limpeza](Images/Bedroom/BeforeTop.png) · [Inspeção dos objetos e materiais](Validation/BedroomInspection.json) · [Lista removida e preservada](Validation/BedroomTrim.json) · [Comparação de pixels](Validation/BedroomVisualComparison.json) · [Preservação da fonte](Validation/BedroomPreservation.json).

Ferramentas reproduzíveis: `AgentScripts/InspectBedroom.cs` e `AgentScripts/TrimHouseToBedroom.cs`, fora de Assets e do Player. O autor requer SampleScene limpa e fora de Play Mode, valida o manifesto de 86 objetos, cria backup em `C:/Users/camar/.codex/backups/Petble-20261209-bedroom`, agrupa a operação em Undo e só salva após verificar os invariantes. Não reaplicar sobre a cena já reduzida; o manifesto impede isso. Font TMP e cenas locais de recuperação permanecem preservados e fora da PR.

## Validação das atividades

Após reabrir a cena salva e iniciar Play Mode, Descanso e Dar patinha passaram nas 39 verificações do roteiro comum. Carinho passou em 37 verificações, já com a mão deslocada à esquerda, incluindo recompensas, pausa, perda de entrada, retorno e convite automático. [Regressão](Validation/BedroomRegressionActivities.json) · [Eventos](Validation/BedroomRegressionEvents.json) · [Carinho](Validation/AffectionEarsAndHandActivity.json). Entrada sintética pelo contrato comum; sem build Player, webcam, EEG ou participantes.

[Console final](Validation/BedroomFinalConsole.json): compilação concluída e zero erros/avisos atuais. O histórico do Pipeline foi preservado: um comando de refresh indisponível e quatro erros no descarte de RenderTexture na ferramenta de captura. O descarte foi corrigido para desvincular o target antes de liberar a textura; não afeta os objetos da cena nem a lógica do Player. Uma nova captura após a correção terminou sem diagnósticos e sem aumentar o contador histórico de erros. Os erros de serialização/compilação dos primeiros roteiros foram corrigidos antes da aplicação. [Histórico identificado](Validation/BedroomConsoleHistory.json).
