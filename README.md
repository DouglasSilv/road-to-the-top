# Rumo ao Topo (título provisório)

Jogo mobile de carreira de jogador de futebol, com lances decisivos. Android primeiro. Unity 6 (C#).

- Arquitetura e dados: [docs/ARQUITETURA.md](docs/ARQUITETURA.md)
- Assets de terceiros e licenças: nenhum até agora (tudo da Fase 0 é gerado por código).

## Fase 0: como testar o protótipo

1. **Unity Hub → Add → Add project from disk →** selecione `C:\dev\road-to-the-top`.
   O projeto usa o **Unity 6000.3.29f1**. Instale essa versão pelo Hub (com o módulo Android Build Support).
   Na primeira abertura o Unity gera as pastas `Library`, `Packages` e o restante de `ProjectSettings`. Isso é normal.
2. No menu do topo: **Rumo ao Topo → 1. Configurar projeto e criar cena do protótipo**.
3. Na aba **Game**, escolha uma proporção paisagem (ex.: 1920x1080) e aperte **Play**.

### Controles (mouse no editor = dedo no celular)

| Ação | Como |
|---|---|
| Mirar | **arrastar** em qualquer lugar da tela (a seta se move; a câmera dá zoom atrás da bola) |
| Chutar | seta no gol (amarela) + **toque rápido** |
| Passar | leve a seta até um companheiro (fica azul, com anel) + **toque rápido** |
| Margem de erro | o **círculo** na ponta da seta; depende de Finalização/Passe, da pressão do zagueiro e da assistência |
| Voltar lance | depois de um erro: 1 grátis por partida; depois, "anúncio" simulado de 3 s (máx. 3) |

### O que validar (me mande o resultado)

1. A mira é precisa e confortável? (sensibilidade, tamanho do círculo, oscilação)
2. Atributo 30 contra 90 nos sliders muda o círculo de forma perceptível e justa?
3. O goleiro parece justo? Chutes no canto entram, chutes no meio são defendidos?
4. Passe e tabela funcionam? (o herói corre para frente depois de passar)
5. Gol: câmera lenta, flash, comemoração escolhida (3 opções).
6. Voltar lance: grátis, depois anúncio simulado, depois bloqueio.
7. Fim de jogo: nota de 1 a 10 e impacto na carreira (moral, confiança, valor, XP).
8. FPS no celular: build Android (File → Build Profiles → Android → Build) e diga o modelo do aparelho.

Se der erro no Console, copie a **primeira** mensagem vermelha inteira e cole aqui.

### Modo carreira (beta)

No menu: **MODO CARREIRA** → escolha nome, país, posição e perfil. Você começa aos 16 anos no menor clube da divisão mais baixa. Titular joga 6 lances por partida, reserva entra no 2º tempo (3 lances), fora da lista não joga. Tabela, acesso/rebaixamento, evolução por idade e propostas de clubes maiores (inclusive do exterior) no fim da temporada. O progresso é salvo automaticamente.

### Testes automáticos

**Window → General → Test Runner → aba EditMode → Run All.** Todos devem ficar verdes. Se algum ficar vermelho, clique nele e cole aqui a mensagem.

### Prévia dos dados da Fase 1

No menu do jogo, clique em **Prévia: clubes**: Série Ouro e Série Prata (40 clubes), escudos e uniformes gerados por código; clique num clube para ver o elenco gerado. Como editar: [docs/DADOS.md](docs/DADOS.md).
