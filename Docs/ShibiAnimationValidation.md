# Evidências de validação das animações do Shibi

Data: 30/11/2026. Estado: concluído e validado no Unity Editor; aviso ambiental da Unity AI registrado abaixo.

## Ambiente e base de recuperação

- Unity 6000.6.3f1, URP 17.6.0, glTFast 6.21.0 e Unity Pipeline 1.0.1. Nenhum pacote foi atualizado.
- main: ca89fb9c33cd870784a880c653f2a41a8383b43c; tag anotada v0.1.0-pre-animacoes.
- Repositório confirmado privado: moon-byme/Petble. Main, tag e três objetos LFS foram enviados.
- Clone remoto independente: 85 arquivos recuperados; os dois GLBs e todos os .meta da base (30 arquivos comparados) eram idênticos aos locais; git lfs fsck --objects passou.
- Backup anterior às modificações: ../Petble-backups/20261130-093024-pre-animacoes. Os 222 arquivos do ZIP foram verificados com SHA-256.
- AGENTS.md corresponde ao blob ed67ef2d7daae5fb21a14449871f53ef52d7e2f7 da fonte indicada.

## Clipes e emendas

Os 13 clipes passaram na comparação das curvas em passos de 1/96 s, incluindo pontos entre os quadros de origem de 24 fps. A maior diferença escalar fora das janelas de fechamento foi 0,0000770092, decorrente da precisão de float no rebase dos tempos. Não é uma medida de distância física.

Idle, RestSide, RestBelly e TailWag tiveram erro local de posição e rotação igual a zero entre os extremos dos loops na verificação realizada. O fechamento gradual ocupa somente os seis quadros finais das cópias derivadas. O GLB e seu clipe importado não foram editados.

Foram verificados: existência dos caminhos das curvas, 1.260 curvas por clipe completo, 70 curvas no clipe de cauda, ausência de conversão humanoide/Legacy, ausência de eventos, duas camadas no Controller, Idle como padrão e máscara de sete juntas.

Resultado detalhado: [Validation/ShibiAssets.json](Validation/ShibiAssets.json).

## Inspeção visual

Foram renderizadas seis amostras de cada um dos 13 clipes no Unity, usando cópias isoladas do cachorro e os materiais existentes. A malha temporária da prévia é recalculada por amostra para evitar cache de skinning do mesmo frame; isso não altera a geometria ou o rig do asset.

Foram inspecionados os repousos, rolamento completo, levantar/manter/abaixar a pata, atenção, cauda e poses de entrada/saída. As amostras de loop incluem a região anterior à emenda, o extremo e o retorno ao começo. As prévias locais estão em Artifacts/Shibi/previews e a folha de contato em Artifacts/Shibi/clip-overview.jpg. Não incluem o quarto.

## Play Mode

Executado em SampleScene sobre o Animator real de baby. Os 11 cenários passaram:

| Cenário | Resultado observado |
|---|---|
| Frames reais do Player | Avançaram; sessão não estava congelada |
| Idle inicial | Estado padrão e repetição por mais de dois ciclos |
| Repouso lateral | Enter, Rest repetido e Exit retornando a Idle |
| Repouso sobre a barriga | Enter, Rest repetido e Exit retornando a Idle |
| Roll | Todos os estados da ação visitados e retorno a Idle |
| GivePaw | Enter, Hold e Exit visitados; pata levanta e abaixa |
| LookAround | Estado visitado, cabeça gira e retorna a Idle |
| Trigger repetido antes do consumo | Uma solicitação, sem duplicação da ação |
| Cauda | Repete e para; altera somente as juntas da máscara |
| Pausa e retomada do Animator | Tempo normalizado para e volta a avançar |
| Desabilitar/habilitar e raízes | Retomada válida; raízes do cachorro e quarto preservadas |

Foram 2.838 passos determinísticos de Animator.Update a 1/60 s e 123 frames reais do Player durante a execução. Isso valida estados e comportamento do Animator, não desempenho em tempo real ou taxa de quadros de um build.

A cauda apresentou diferença angular de 21,9014 graus no teste de sobreposição, com diferença zero nos transforms fora da máscara. A variação de altura da pata foi 0,4184744 unidades no espaço do modelo, e a rotação de atenção medida foi 13,3097 graus. Esses valores descrevem o cachorro virtual, não dados de participantes.

Resultado detalhado: [Validation/ShibiPlayMode.json](Validation/ShibiPlayMode.json).

Play Mode foi encerrado. Run In Background voltou a false e auto-tick foi mantido no estado original, habilitado a 16 ms. A cena terminou salva e sem alterações pendentes.

## Compilação e Console

O gerador e os validadores foram compilados e executados no Editor, com diagnostics vazio nas execuções finais. CompilationFailed permaneceu false. Nenhum novo erro de Console foi registrado a partir do cursor inicial 27.

O buffer do Pipeline preserva seis erros anteriores à implementação: cinco mensagens de layout da barra do Editor e uma de atualização de token. Após o ciclo de Play Mode, o Console visível informou zero erros e zero avisos; o buffer histórico não foi apagado por esta implementação.

O único novo aviso (seq. 28) foi do pacote Unity AI Assistant: Account API não ficou acessível em 30 segundos, possivelmente por rede/foco do Editor. Classificação: ambiental, sem relação com o Controller ou os clipes. Não foi feita alteração de autenticação ou pacotes.

A comparação inicial detectou um erro de tangentes na borda da janela de fechamento e chaves quase duplicadas por precisão de float. O gerador foi corrigido, os clipes foram regenerados preservando seus GUIDs e a verificação final passou. A primeira chamada longa de geração excedeu o timeout de transporte, mas sua conclusão foi inspecionada antes de prosseguir.

## Preservação e limites

Os hashes dos dois GLBs e de todos os .meta preexistentes foram preservados. A única alteração na SampleScene foi o override m_Controller do Animator de baby. Nenhum material, textura, mesh, rig, posição ou escala dos modelos foi alterado.

Build de player e testes em dispositivo não foram executados; não faziam parte desta preparação no Editor. Não foi medida performance. Não há locomoção, busca de objetos, balões, pontuação ou atividades motoras. As restrições de distribuição dos modelos continuam descritas em [AssetLicenses.md](AssetLicenses.md).

O contrato de parâmetros e o roteiro de teste manual estão em [ShibiAnimations.md](ShibiAnimations.md).
