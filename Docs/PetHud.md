# Barra de atividades do Shibi

Na SampleScene, cinco ícones circulares ficam em uma fileira no canto inferior esquerdo, com margem da área segura. A ordem é Descanso, Carinho, Dar patinha, Música e Bola. Carinho, Dar patinha e Música reutilizam os botões existentes na cena. Descanso e Bola reutilizam o mesmo modelo de botão e os pictogramas de seus balões.

O selo dourado com exclamação indica uma atividade pendente. Ele some quando a primeira conclusão é registrada na sessão e volta ao reiniciar o progresso da sessão. Os botões usam o acabamento do próprio sprite, sem contorno adicional por estado.

Carinho, Música e Bola permanecem visuais. Permanecer 1,75 s sobre Descanso ou Dar patinha solicita o convite e o halo, sem clique. O halo confirma com permanência independente de 2,75 s. A seleção pode trocar um convite pendente e abrir outro assim que Shibi retornar a Idle. Sair, perder entrada ou pausar zera a permanência e exige rearme. O intervalo de sete segundos continua valendo para os convites automáticos. O menu respeita pausas e atividades em andamento.

O indicador de nível e patinhas usa o objeto original no canto superior esquerdo, com escala e ancoragem originais. A trajetória das recompensas continua acompanhando o centro do círculo de patinhas. Os balões do Shibi seguem acima dele.

A primeira conclusão concede cinco patinhas animadas e repetições concedem uma. Em 25, a barra fica cheia e verde suave, sem contador numérico; o saldo e as animações continuam crescendo. Nível 1 exige as cinco atividades obrigatórias concluídas, além dos pontos. Ver [implementação e validação atuais](ScopeInteraction.md).

## Validação histórica

O roteiro ValidatePetHud verifica composição e área segura em 1280×720, 800×600 e 720×1280, selos originais, ausência de contorno adicional, balões, cancelamento, repetição e chegada das recompensas ao indicador. O relatório e as capturas da Game View são gerados em Artifacts/PetHudSimplified.
