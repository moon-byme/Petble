# Patinhas de recompensa ao redor do Shibi

A alteração fica restrita às posições de surgimento no RestInterfaceView. A referência passa a ser o centro do contorno projetado da malha na pose atual de repouso, incluindo os deslocamentos internos do esqueleto.

Quatro setores elípticos distribuem as patinhas acima à direita, acima à esquerda, abaixo à esquerda e abaixo à direita. Pequenas diferenças de ângulo preservam a assimetria. As folgas são ajustadas para manter o rosto livre, separar as patinhas e afastar a parte opaca dos ícones da silhueta durante a flutuação inicial. A distribuição permanece ao redor do cachorro.

O fator inicial de distância é 0,6. Os limites físicos do corpo e o tamanho preservado das patinhas determinam a folga final. Em 1280×720, o maior afastamento ao centro visual caiu aproximadamente 44%; a distância média caiu 29%. Os cálculos completos, em unidades do Canvas, estão no relatório.

A malha original permanece intacta. Uma cópia temporária da pose é lida somente no início de cada recompensa e liberada ao desativar ou destruir a interface. A API usada para obter a pose atual é [SkinnedMeshRenderer.BakeMesh](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/skinnedmeshrenderer/bakemesh), com compensação da escala importada.

| Propriedade preservada | Valor / evidência |
|---|---|
| Quantidade | Quatro na primeira conclusão; uma nas repetições |
| Tamanho | 76×76 unidades do Canvas; escala animada original |
| Flutuação inicial | 0,65 s |
| Voo até o indicador | 1,15 s |
| Intervalo entre patinhas | 0,16 s |
| Aparência e iluminação | Mesmos sprites, materiais e cores |
| Curva, fade, escala, destino e contagem visual | Método UpdateTokens idêntico ao anterior |
| Cachorro, pictograma, câmera, cenário e pontuação | Arquivos protegidos e 243 transforms originais conferidos |

## Validação

A seleção ocorreu pelo provedor SyntheticTest, usando o mesmo sistema de dwell. Foram verificadas separação dos ícones, rosto livre, silhueta livre na flutuação, quatro chegadas ao indicador, crédito único e retorno natural a Idle. Os 36 testes do fluxo e os 10 do modelo de progressão também passaram novamente.

Sem falha de compilação ou erro novo do Petble. O histórico contém um aviso de acesso à Account API do Unity AI, separado desta implementação. O Console não foi limpo. Play Mode encerrado, resolução original do Game View, execução em segundo plano e auto-tick restaurados.

Captura real do fluxo em Play Mode, pausado tecnicamente para revisão. O cursor de simulação está no canto inferior direito, separado das quatro recompensas.

![Quatro patinhas ao redor do Shibi](Images/RewardLayout/RewardPaws.png)

[Relatório dos testes e preservação](Validation/RewardPawLayout.json).

Esta revisão foi conferida em 1280×720; build de Player e novas sessões com rastreamento real não foram executados.
