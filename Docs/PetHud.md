# Barra de atividades do Shibi

Na SampleScene, cinco ícones circulares ficam em uma fileira no canto inferior esquerdo, com margem da área segura. A ordem é Descanso, Carinho, Dar patinha, Música e Bola. Carinho, Dar patinha e Música reutilizam os botões existentes na cena. Descanso e Bola reutilizam o mesmo modelo de botão e os pictogramas de seus balões.

O selo dourado com exclamação é o elemento Pending da interface introduzida em b19950e. Ele permanece visível no canto superior direito de cada botão, como na implementação anterior. A cor de estado aparece no contorno para preservar o fundo, o pictograma e o selo.

| Contorno | Estado |
|---|---|
| Vermelho pastel | Nenhuma tentativa encerrada com sucesso. |
| Dourado | Solicitação ou atividade em curso, inclusive em pausa. |
| Verde suave | Pelo menos uma tentativa encerrada com sucesso. |

O dourado dura até o encerramento efetivo. Cancelar restaura o estado anterior. Carinho, Música e Bola permanecem visuais. O clique em Dar patinha conserva o controle técnico quando a atividade está disponível.

O indicador de nível e patinhas usa o objeto original no canto superior esquerdo, com escala e ancoragem originais. A trajetória das recompensas continua acompanhando o centro do círculo de patinhas. Os balões do Shibi seguem acima dele.

## Validação

O roteiro ValidatePetHud verifica composição e área segura em 1280×720, 800×600 e 720×1280, selos originais, mudanças de estado, balões, cancelamento, repetição e chegada das recompensas ao indicador. O relatório e as capturas da Game View são gerados em Artifacts/PetHudSimplified.
