# Correções do pictograma e repouso lateral

Correção de 02/12/2026 na mesma branch e PR #1, sem merge.

- Rest.png agora representa uma pequena almofada azul/lilás com lua crescente em amarelo suave e contornos leves. O gerador procedural foi atualizado para conservar essa arte em futuras regenerações.
- GUID preservado: 2a18d7c1173270e4e8b76eb5da593320; fileID do sprite: 21300000. O arquivo .meta, restPictogram, a referência do balão e sua estrutura permanecem iguais.
- A sequência RestSideEnter → RestSide → RestSideExit foi visualizada antes da alteração. Shibi fica deitado de lado com a cabeça baixa; a saída retorna naturalmente a Idle.
- RestPoseController e sua configuração serializada na SampleScene usam RestMode=1. Os clipes e o Animator Controller não foram modificados; não foi necessário recortar novamente PixCap Animation.
- As 28 verificações do fluxo passaram novamente, incluindo +4/+1, bloqueio de duplicação, intervalo mínimo de sete segundos, pausa, repetição e cancelamento. O teste prepara uma tentativa sintética controlada para não depender de uma resposta anterior do mouse durante a compilação.
- Posição, escala, rig, geometria, materiais, seleção e regras de progressão foram preservados.

## Capturas reais para aprovação

![Nova almofada e lua no balão existente](Images/RestActivity/Request.png)

![RestSide após concluir a seleção](Images/RestActivity/Completed.png)

As imagens são capturas do Game View, sem retoques.

## Enquadramento e Console

A pose aparece completa em 1280×720. Em 720×1280, a animação original desloca internamente a cabeça para a esquerda e parte do focinho fica cortada. A câmera e os transforms foram preservados; essa limitação está visível na [captura vertical](Images/RestActivity/Rest-720x1280.png). A verificação de headVisible do relatório anterior mede a âncora da cabeça, não o contorno completo do modelo.

Na conferência final o C# estava sem falha de compilação e o Console tinha zero erros visíveis. Permaneceu um aviso do Pipeline sobre acesso ao arquivo de conexão. O histórico também contém os erros de Burst, transporte e avisos de conta já registrados antes da execução final; não são atribuídos ao código destas correções.

[Relatório de preservação](Validation/RestAppearanceCorrection.json) · [Teste do fluxo atualizado](Validation/RestActivityPlayMode.json).

O Editor foi deixado fora de Play Mode, com o Game View e Run In Background restaurados. Build de player e teste físico acompanhado por mouse não foram executados nesta correção.
