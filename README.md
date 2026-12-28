<p align="center">
  <img src="docs/images/landing.png" alt="Tabula — Cada partida contada. Cada regra à mão." width="100%">
</p>

<p align="center">
  A <b>self-hosted</b> companion for a board game collection: every play and who won, with a <b>score sheet per game</b>
  that adds itself up, the head-to-head against the people you play with, <b>what to play tonight</b> picked from your
  own shelf, the <b>sleeves</b> still to buy, and a <b>rules referee</b> that answers from the game's rulebook PDF (Claude),
  with the page. On the phone and on the computer, on your own server. The app is in European Portuguese.
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET%20Core-WebApi%20%2B%20MVC-5C2D91">
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL%20Server-Dapper%20%2B%20stored%20procedures-CC2927?logo=microsoftsqlserver&logoColor=white">
  <img alt="Claude" src="https://img.shields.io/badge/Claude-rules%20from%20the%20PDF-D97757?logo=claude&logoColor=white">
  <img alt="BoardGameGeek" src="https://img.shields.io/badge/BoardGameGeek-optional-FF5100">
  <img alt="Docker" src="https://img.shields.io/badge/Docker-UGREEN%20NAS-2496ED?logo=docker&logoColor=white">
  <img alt="PWA" src="https://img.shields.io/badge/PWA-phone%20%2B%20computer-F2B33D">
</p>

<p align="center">
  <a href="#features">Features</a> ·
  <a href="#screenshots">Screenshots</a> ·
  <a href="#deploying-on-the-nas">Deploying on the NAS</a> ·
  <a href="#the-rules-referee-claude">Claude</a> ·
  <a href="#boardgamegeek">BoardGameGeek</a> ·
  <a href="#sign-in-with-discord">Discord</a> ·
  <a href="#development">Development</a>
</p>

<p align="center">
  <img src="docs/images/home.png" alt="Tabula: home on the computer" width="100%">
</p>

> The screenshots use sample plays (Marta and Tiago are made-up players). *Tabula* is Latin for a board, and the name of
> the Roman game that became backgammon.

---

## Features

**The shelf**

- **Fourteen games already filled in** (the starter shelf): Catan, Covenant, Dune: Imperium – Uprising, Dune: War for
  Arrakis, The Lord of the Rings: Fate of the Fellowship, Splendor, Splendor Marvel, Splendor Duel, Sky Team, Duel for
  Cardia, Exploding Kittens, Trio, Regicide and The Old King's Crown, each with players, length, weight, how it's won,
  its score sheet and, where they're known, the cards to sleeve. An empty account starts with them ticked.
- **Or from BoardGameGeek** (as you type, with a token) **or by hand**. Everything stays editable.
- **Shelf and wishlist**, as boxes in each game's colour (or its BGG picture), with how often it's played and whether
  it has a rulebook. Sort by name, most played, played most recently, added, shortest.

**Plays and score sheets**

- **A sheet per game**: Catan (settlements, cities ×2, longest road, largest army, VP cards), Splendor (cards + nobles ×3),
  Splendor Duel (prestige, crowns), Dune: Imperium – Uprising (VP, spice for the tie), Sagrada (with the empty spaces
  taken off), Covenant, The Old King's Crown, Duel for Cardia… Tap + and − per player; the totals and the leader update
  as you go.
- **Plain sheets for the rest**: points, winner only (Exploding Kittens, Trio, War for Arrakis), or **cooperative**: the
  table wins or loses together (Sky Team with the airport, Regicide with the kings defeated, Fate of the Fellowship).
- **The highest total wins** (ties share it), unless you pick the winner by hand. A **timer** at the top fills in the
  length (it survives closing the phone).
- **Who played**: your own player (the account) and the people you play with, who don't need an account; add one
  on the spot.

**Stats**

- **Head-to-head** against each person, overall and game by game, with bars in their colours.
- **Your record** (wins over competitive plays only), the table of everyone, plays per month, hours at the table.
- **Games**: the most played, cooperative records (won/lost), what's still unplayed. Per year or all time.

**What do we play tonight?**

- Pick how many (1 to 5+), how long (under 30 min, 30–60, an hour or more) and the mood (light, strategic,
  cooperative, head-to-head). Only games that fit come up, scored by the mood and by **how long they've waited on the
  shelf** (never played goes up, played yesterday goes down), each with why in a sentence. "Outra sugestão" flips to the
  next; "Vamos jogar" opens its score sheet.

**Sleeves**

- Each game's cards **by size** (Standard 63.5 × 88, Mini Euro, Catan, Tarot, Dune's large cards…) and how many already
  have a sleeve; cards nobody measured yet are counted apart.
- **The shopping list**: everything on the shelf added up per size, minus the loose sleeves in the drawer, in packs of
  the size you buy.

**The rulebook and the rules referee**

- Upload a game's **rulebook PDF** (kept on your server) and **read it in the app** from the game's page: the pages one
  under the other, a page counter and zoom that float at the bottom, and a **search** through the whole book (accents
  and case don't matter) that lists the pages and marks the word on them. Works the same on the phone.
- And ask: Claude reads the PDF with the question and answers **only from it**, briefly, in the language you asked in,
  with **the page and section**: tap it to open the rulebook at that page. It says so when the rulebook doesn't settle
  it. Follow-ups ("e se…") know the last questions.

**Everywhere**

- An **animated landing page** (a die tumbling over the felt, the last plays orbiting it), sign-in with a password or
  **Discord**, eight colour themes, installable as an app on the phone.

## Screenshots

### On the phone

<img src="docs/images/phones.png" alt="Home, a score sheet, the rules referee and tonight's pick on the phone" width="100%">

### On the computer

| | |
|---|---|
| <img src="docs/images/score-sheet.png" alt="Logging a play of Catan"> | <img src="docs/images/game.png" alt="A game's page"> |
| <img src="docs/images/stats.png" alt="Head-to-head"> | <img src="docs/images/tonight.png" alt="What do we play tonight?"> |
| <img src="docs/images/sleeves.png" alt="Sleeves"> | <img src="docs/images/rules.png" alt="The rules referee"> |

## Deploying on the NAS

Tabula joins the other apps on Prometheus: its own folder next to them, the **shared SQL Server** and a **Portainer
stack** managed by `apps.sh`. Run these over SSH.

**The quick way**: clone it next to the other apps and run the setup script. It writes the `.env` (the sa password from
`shared-sql`, new random keys, **the claude-cli key from Kardia's or Obol's `.env`** when they use it, and the Discord
credentials from Ludex's), builds on the NAS, adds Tabula to `apps.py`, creates the Portainer stack, checks the database
and the `tabula` login (and that it can't open the other apps' databases), and adds a Tabula card to Homepage.

```bash
cd /volume1/docker/apps
git clone https://github.com/rodrigocoelho2/Tabula.git Tabula
sudo bash Tabula/deploy/prometheus-setup.sh
```

Open `http://<nas-ip>:5104`, create the first account with the setup key the script prints, and keep the starter
games ticked.

**By hand**

1. **Get the code and fill in `.env`**

   ```bash
   cd /volume1/docker/apps
   git clone https://github.com/rodrigocoelho2/Tabula.git Tabula
   cd Tabula
   cp .env.example .env
   nano .env
   ```

   - `SQL_SA_PASSWORD`: the same as in `shared-sql/.env`.
   - `SQL_APP_PASSWORD`: a new password for the `tabula` login (`.env.example` has a one-liner that makes one). You
     don't create the login: db-deploy does.
   - `TABULA_API_KEY`, `TABULA_SETUP_KEY`: two more random strings.
   - `TABULA_AI_API_KEY`: the key of the `claude-cli` container (the same as `KARDIA_AI_API_KEY` / `OBOL_AI_API_KEY`).
   - `BGG_TOKEN`: optional, see [BoardGameGeek](#boardgamegeek).

2. **Build it, and make the volume for the sign-in keys**

   ```bash
   sudo docker compose build
   sudo docker volume create tabula_keys
   ```

3. **Add it to `apps.py` and create the stack**

   In `/volume1/docker/_scripts/apps/apps.py`, add one line to `APPS`:

   ```python
       "tabula":     ("Tabula",     "tabula"),
   ```

   then:

   ```bash
   sudo bash /volume1/docker/_scripts/apps/apps.sh migrar tabula
   ```

   `tabula-db-deploy` runs once and exits (database and login), then `tabula-webapi` and `tabula-website` come up.

4. **Reach it from outside** (optional): in Nginx Proxy Manager, a proxy host `tabula.prometheus-nas.com` →
   `tabula-website`, port `8080` (the website is on `nas-net`).

**Updating** after a push to `main`:

```bash
sudo bash /volume1/docker/_scripts/apps/apps.sh atualizar tabula
```

### Anywhere else

`docker-compose.yml` expects a SQL Server called `shared-sql` on a Docker network called `sql-net`. With your own SQL
Server, set `SQL_SERVER` in `.env` to its container name (on `sql-net`) and run
`docker network create nas-net && docker compose up -d --build`.

## The rules referee (Claude)

Claude answers through the `claude-cli` container on `sql-net`: the Claude Code CLI, signed in with my own Claude plan,
behind a small chat API. That plan is for one person: close the registration (`TABULA_ALLOW_REGISTRATION=false`). Set
`TABULA_AI_API_KEY` to that container's key. The model is the newest Sonnet unless `TABULA_AI_MODEL` says otherwise.

- Rulebooks are stored in the database (one PDF per game, up to `TABULA_RULEBOOK_MB`, 40 MB by default) and only leave
  the server when you ask. Over 22 MB, the container makes the
  pictures smaller first (Claude takes 32 MB with a question).
- Answers come back as JSON (answer, whether the rulebook settled it, page and section) and are kept with the
  question, so the thread is there next time.
- Without a key, rulebooks can still be uploaded and read; the chat waits for the key.
- The reader is [pdf.js](https://mozilla.github.io/pdf.js/) (Apache 2.0), served from `wwwroot/lib/pdfjs`, so it needs
  nothing from the internet.

## BoardGameGeek

BGG asks every application for a token: register one at
[boardgamegeek.com/applications](https://boardgamegeek.com/applications) and put it in `BGG_TOKEN`. "Adicionar jogo"
then gets a **BoardGameGeek** tab: search as you type, pick a result, and the form comes filled in (players, length,
weight from BGG's average, cooperative when BGG says so, the picture). Without a token, the starter shelf and adding by
hand cover it.

Pictures are fetched from their address **once**: the WebApi downloads each one the first time it's shown and keeps it
in the `Cover` table. The page then makes two smaller copies in the browser (480 px for the shelf and tiles, 1280 px
for the game's page, WebP where the browser can write it) and sends them back, so from then on every page gets the small
copy and the browser keeps it for a year. A game's page shows its whole picture, uncropped.

## Sign in with Discord

One Discord application can serve all the apps ([discord.com/developers](https://discord.com/developers/applications) →
your app → OAuth2): put its Client ID and Client Secret in `DISCORD_CLIENT_ID` / `DISCORD_CLIENT_SECRET` and add
`https://tabula.<your-domain>/signin-discord` under Redirects. Link it to an existing account in Definições → Discord.

## Development

```
Tabula.Database    SQL Server project: tables, stored procedures, and the app login (post-deploy) → dacpac
Tabula.Library     shared enums, the starter shelf, the score sheets, the sleeve sizes, ServiceApiResponse
Tabula.WebApi      the engine: accounts, games and cards, players and plays, stats, tonight's pick, sleeves, rules (Claude), BGG
Tabula.Sdk         typed client of the WebApi (the Website's only way in)
Tabula.Website     the app: ASP.NET Core MVC, Razor views, the landing page, one stylesheet and one script, a PWA
Tabula.UnitTest    score sheets and winners, stats and head-to-head, the picker, the sleeves list, the starter shelf, Claude's answers, the SDK contract
```

- Every database call is a stored procedure through Dapper; no SQL in C#.
- The Website never references the WebApi: `Tabula.Sdk` carries copies of the DTOs, and a test checks they match.
- The rules that decide things are plain functions with their own tests: `ScoreSheets` and `PlayService.Score` (totals
  and winners), `StatsCalculator`, `Picker`, `SleeveCalculator`, `RulesAiClient.Parse`.
- Builds and checks happen on the NAS (`apps.sh atualizar tabula`); there is no GitHub Actions workflow.
- Locally: copy the two `appsettings.Development.json.example` files to `appsettings.Development.json`, point the
  WebApi at a SQL Server, and run both projects (`Tabula.WebApi` on :5103, `Tabula.Website` on :5104).

---

<p align="center"><sub>Tabula isn't affiliated with BoardGameGeek, Google or any publisher. Game names are their owners' trademarks.</sub></p>
