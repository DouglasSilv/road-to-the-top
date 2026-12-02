# Dados do jogo: como editar

Todos os dados ficam em `Assets/_Project/Resources/RumoAoTopo/Data/` e são JSON comum (dá para editar no Bloco de Notas ou no VS Code).

| Arquivo | O que tem |
|---|---|
| `Leagues/index.json` | ordem dos 13 países no jogo |
| `Leagues/<país>.json` | país, ligas e clubes (`br` tem 2 divisões e 40 clubes; os outros 12 têm a 1ª divisão, 226 clubes) |
| `Names/<país>.json` | nomes, sobrenomes e apelidos usados nos jogadores gerados de cada país |
| `prototype_moments.json` | os 6 lances do protótipo |

Países: `br` Brasil, `en` Inglaterra, `es` Espanha, `it` Itália, `de` Alemanha, `fr` França, `ar` Argentina, `pt` Portugal, `nl` Holanda, `tr` Turquia, `us` Estados Unidos, `sa` Arábia Saudita, `mx` México. Total: 266 clubes.

Para adicionar um país: crie `Leagues/<id>.json` e `Names/<id>.json` e inclua o id em `index.json`. Para adicionar uma divisão inferior: acrescente uma liga em `leagues` (com `tier: 2`) e os clubes em `clubs`.

## Campos de um clube

```json
{ "id": "br_fla", "name": "Flamenco RJ", "city": "Rio de Janeiro", "shortName": "FLA",
  "reputation": 88, "budget": 15500000,
  "primary": "#C8102E", "secondary": "#111111", "shorts": "#FFFFFF", "socks": "#111111",
  "pattern": "hoops",
  "crest": { "shape": "shield", "symbol": "star", "seed": 1 },
  "stadiumName": "Arena Rubro-Negra" }
```

- `pattern` (camisa e escudo): `solid`, `stripes` (listras verticais), `hoops` (listras horizontais), `halves` (metades), `sash` (faixa diagonal), `band` (faixa horizontal única)
- `crest.shape`: `shield`, `circle`, `diamond`, `roundsquare`, `pennant`
- `crest.symbol`: `star`, `ball`, `chevron`, `mountain`, `crown`, `wave`, `none`
- `reputation` (1 a 100) define a força média do elenco gerado e, na Fase 1, salários e propostas.
- `id` é interno e não deve mudar depois que existirem saves. Os campos `name`, `shortName` e as cores podem mudar à vontade.

## Nomes dos clubes

Os nomes são variações próximas dos originais (ex.: "Flamenco RJ", "Corintianos SP"), com as **siglas reais**. Os escudos continuam 100% originais (gerados por código). Isso foi pedido em 2026-11-30 e é diferente da regra inicial ("cidade + apelido original"). Vale confirmar com o jurídico antes da publicação.

## Como conferir

- No jogo: botão **Prévia: clubes** no menu; setas `<` `>` trocam de país.
- Automático: **Window → General → Test Runner → EditMode → Run All**. O teste `AllCountries_LoadAndValidate` aponta ids repetidos, siglas repetidas, cores inválidas e clubes fora de liga.
