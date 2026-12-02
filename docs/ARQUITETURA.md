# Rumo ao Topo: arquitetura

## 1. Estrutura de pastas (projeto Unity)

```
Assets/_Project/
  Scripts/
    Runtime/                 (asmdef RumoAoTopo.Runtime)
      Core/                  RNG com semente, constantes do campo, materiais e texturas procedurais
      Controls/              leitura de toque/mouse (Input System novo ou antigo)
      Data/                  definições puras: MomentSpec, atributos, uniformes, ligas/clubes (DTO)
      Gameplay/              MOMENTO DE JOGO: mira, resolução do lance, bola, câmera, controlador
      World/                 estádio procedural, avatares, comemorações
      MatchFlow/             partida: sessão, simulação, nota, MomentResult/MatchReport
      CareerSim/             estado da carreira, regras de evolução, save local
      Services/              interfaces de anúncios/IAP/analytics/nuvem + implementações falsas
      UI/                    interface uGUI montada por código (UiKit + GameUi: menus, HUD do lance, carreira)
    Editor/                  (asmdef RumoAoTopo.Editor) menu "Rumo ao Topo", geradores de dados
  Resources/RumoAoTopo/
    Data/                    JSON (momentos do protótipo; na Fase 1: ligas, clubes, banco de nomes)
    Lit.mat, Unlit.mat       materiais-base (garantem os shaders no build)
  Scenes/                    Prototype.unity (gerada pelo menu)
  Art/  Audio/               (Fase 1) modelos, animações, sons, com licenças em docs/ASSETS.md
```

Regra de dependência (de cima para baixo, nunca o contrário):
`UI → Career/MatchFlow → Gameplay → World/Core/Data`. O Gameplay não conhece a carreira.

## 2. Dados: ligas, clubes e jogadores

**Estáticos (vêm no app, editáveis em JSON, sobrescrevíveis por Remote Config):**

| Arquivo | Conteúdo |
|---|---|
| `leagues/<país>.json` | `CountryDef` → `LeagueDef[]` (tier, acessos/rebaixamentos, reputação, ids dos clubes) |
| `clubs/<país>.json` | `ClubDef` (cidade, apelido original, cores hex, padrão de uniforme, `CrestDef`, reputação, orçamento) |
| `names/<país>.json` | `NameBank` (nomes, sobrenomes, apelidos) |
| `moments/templates.json` | modelos de momentos por posição/situação (base do MomentDirector) |
| `balance.json` | curvas de idade, XP, nota, valores de mercado (tudo ajustável sem novo build) |

- ~260 clubes ≈ 13 arquivos pequenos (< 50 KB cada). Carregados sob demanda por país.
- Uniforme e escudo são **gerados por código** a partir de `ClubDef` (textura 16×16 e malha 2D, com cache).
- **Jogadores fictícios não são armazenados**: cada elenco é gerado na criação da carreira com
  `seed = hash(saveId, clubId, temporada)` + banco de nomes do país. Só o estado que muda
  (atributos, contrato, lesão) entra no save. Save pequeno e reproduzível.

**Dinâmicos (save da carreira, JSON local → sincroniza com Firestore):**

```
CareerSave
  meta: versão, saveId, seed, atualizadoEm
  player: nome, idade, posição, país, perfil, atributos, potencial oculto, forma, moral,
          condicionamento, lesão, cartões, confiança do técnico, status (titular/reserva/fora)
  contract: clube, salário, duração, cláusulas, empréstimo
  agent, sponsors[], narrativeFlags[]
  world: temporada, rodada, tabela por liga, elencos alterados (diff sobre o gerado)
  history: partidas[], títulos[], conquistas[], coleções[]
  legacy: hallDaFama[], bônus herdado
```

Offline-first: grava local a cada partida (escrita atômica). Quando há rede, envia para o Firestore
com `atualizadoEm` e versão; conflito = vence o mais recente e o outro fica como backup.

## 3. Como o momento-chave se conecta à carreira

```
CareerLoop (calendário, rodada)
  └─ MatchSession (1 partida)
       ├─ MatchSimulator ............ simula os minutos entre momentos (e "Simular tudo")
       ├─ MomentDirector (Fase 1) ... escolhe 6–10 MomentSpec conforme posição, força, placar, forma
       └─ MomentController .......... joga 1 MomentSpec  →  MomentResult (eventos do herói)
  └─ MatchRating ...................... eventos → nota 1–10
  └─ CareerService.ApplyMatch ......... nota → moral, confiança do técnico, minutos, valor, XP, propostas
```

- O contrato entre as camadas é só `MomentSpec` (entra) e `MomentResult` (sai). Isso permite simular
  lances sem gráfico, testar regras em testes automatizados e trocar a apresentação sem mexer na carreira.
- Atributos entram no momento só como **margem de erro** (finalização/passe), **velocidade do chute**
  (força) e **efeito da pressão** (frieza). A IA do goleiro e dos zagueiros depende só da habilidade
  deles e do tempo da bola: sem rubberbanding.
- Voltar lance: snapshot antes de cada toque na bola. O custo (1 grátis, extras por anúncio) é
  decidido pela `MatchSession`, não pelo momento.

## 4. Serviços externos (atrás de interfaces)

`IAuthService, ICloudSave, IRemoteConfig, IAnalytics, ICrashReporter, IPushService,
IRewardedAdService, IPurchaseService`. Cada um com implementação real (Firebase/AdMob/Unity IAP)
e uma falsa para editor/offline. O jogo nunca chama SDK diretamente.

## 5. Performance (celulares de entrada)

- Alvo de 30 FPS garantidos e 60 quando o aparelho aguentar. Sem sombras em tempo real (sombras "blob").
- Estádio com static batching e texturas procedurais minúsculas (filtro point).
- Fase 1: URP Mobile, modelos de até ~1,5k triângulos por jogador, 1 material com atlas,
  animações com compressão e LOD/culling de animação fora da câmera.

## Arte de terceiros
- Fonte **Lilita One** (Juan Montoreano), licença **SIL Open Font License 1.1**: `Assets/_Project/Resources/RumoAoTopo/Fonts/` (o arquivo `OFL.txt` acompanha a fonte e deve continuar no projeto). Fonte: github.com/google/fonts.
- Bandeiras de todos os países: **country-flags** (github.com/hampusborgos/country-flags), **domínio público**. Convertidas de SVG para PNG em `Assets/_Project/Resources/RumoAoTopo/Flags/`.
- Todo o resto (personagens, estádio, ícones, botões, bola, patrocinadores fictícios) é gerado por código.
- Empresário "Marcão" (mascote): arte própria, desenhada em SVG e convertida para PNG (`Resources/RumoAoTopo/Agent/`).
- Sons: todos gerados por código (`Settings/Sfx.cs`), sem arquivos de áudio de terceiros.
- Pós-processamento e sombras: código próprio (`Core/PostFx.cs`, `Resources/RumoAoTopo/Shaders/`), sem pacotes de terceiros.

## Jogo corrido (lances)
- `Gameplay/MomentController.cs`: a jogada nasce em qualquer parte do campo; a IA conduz (desvia da marcação), troca passes
  e leva a bola até o seu jogador (passe no pé, enfiada, cruzamento ou passe para trás). Na decisão o tempo desacelera:
  deslize = direção + força (%), depois a cena da batida (toque na bola no tempo certo; sem toque = furou).
- Goleiro: posição na bissetriz do ângulo, sai do gol conforme a bola se aproxima, passadas laterais, mergulho em arco,
  encaixe de bolas no corpo e levantar depois da queda (`World/PlayerAvatar.cs`).
- Rede viva: `World/GoalNet.cs` (malha que estufa com a bola) + física da bola dentro do gol em `BallController`.
- Cenas da partida: `Gameplay/Cutscenes.Match.cs` (túnel, entrada, perfilados; 8 finais conforme o resultado).
- Opções (idioma PT/EN/ES, gráficos, som, vibração) em `Settings/`; tradução em `Settings/Localization.cs`.
