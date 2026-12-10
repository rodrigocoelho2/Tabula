#!/bin/bash
# Tabula on Prometheus, from a fresh clone to a running Portainer stack:
#   .env (secrets generated, sa taken from shared-sql) → build on the NAS → apps.py → Portainer stack →
#   checks (database, tabula login, website) → Homepage card.
# Safe to run again: what's already done is kept (the .env, the apps.py line, the Homepage card).
#
#   sudo bash /volume1/docker/apps/Tabula/deploy/prometheus-setup.sh
# The folders are found from where the clone is (…/docker/apps/Tabula, or …/docker/self-hosted/Tabula on an older
# layout), so the script works on /volume1 as well as /volume3.
set -u
APP=$(cd "$(dirname "$0")/.." && pwd)
SELF=$(dirname "$APP")
ROOT=$(dirname "$SELF")
SHARED=$SELF/shared-sql/.env
APPS_PY=$ROOT/_scripts/apps/apps.py
APPS_SH=$ROOT/_scripts/apps/apps.sh
HOMEPAGE=$ROOT/dashboard/homepage
[ -d "$HOMEPAGE" ] || HOMEPAGE=$ROOT/homepage
PORT=5104

ok()   { echo "   OK  $*"; }
fail() { echo "   !!! $*"; exit 1; }
step() { echo; echo "== $*"; }

[ "$(id -u)" = 0 ] || fail "corre com sudo: sudo bash $0"
cd "$APP" || fail "não encontro $APP (faz primeiro o git clone)"

step "código"
# No NAS o git corre num contentor (alpine/git) quando não está instalado.
if command -v git >/dev/null 2>&1; then
  git -c safe.directory="$APP" pull --ff-only 2>&1 | sed 's/^/   /'
else
  docker run --rm -v "$APP:/git" -w /git alpine/git -c safe.directory=/git pull --ff-only 2>&1 | sed 's/^/   /'
fi

step ".env"
[ -f "$SHARED" ] || fail "não encontro $SHARED"
gen() { echo "Aa1$(LC_ALL=C tr -dc 'A-Za-z0-9' </dev/urandom | head -c 24)"; }
get() { grep -m1 "^$1=" "$2" 2>/dev/null | cut -d= -f2- | sed "s/^['\"]//; s/['\"]$//"; }
SA=$(get SQL_SA_PASSWORD "$SHARED")
# A chave do Gemini que o Kardia ou o Obol já usam (só se o fornecedor deles for o Gemini).
ai_key() {
  local app prefix provider k
  for app in Kardia Obol; do
    prefix=$(echo "$app" | tr '[:lower:]' '[:upper:]')
    provider=$(get "${prefix}_AI_PROVIDER" "$SELF/$app/.env" | tr '[:upper:]' '[:lower:]')
    k=$(get "${prefix}_AI_API_KEY" "$SELF/$app/.env")
    if [ -n "$k" ] && { [ "$provider" = gemini ] || [ "$provider" = google ]; }; then echo "$k"; return; fi
  done
}
[ -n "$SA" ] || fail "o $SHARED não tem SQL_SA_PASSWORD"

# A password própria do login tabula fica também no .env do shared-sql, como a das outras apps.
APP_PW=$(get TABULA_DB_PASSWORD "$SHARED")
if [ -z "$APP_PW" ]; then
  APP_PW=$(get SQL_APP_PASSWORD .env)
  [ -n "$APP_PW" ] || APP_PW=$(gen)
  printf '\nTABULA_DB_PASSWORD=%s\n' "$APP_PW" >> "$SHARED"
  ok "TABULA_DB_PASSWORD acrescentada a $SHARED"
fi

if [ -f .env ]; then
  ok ".env já existe: fica como está (só acerto o sa e a password do tabula)"
  sed -i "s|^SQL_SA_PASSWORD=.*|SQL_SA_PASSWORD=$SA|; s|^SQL_APP_PASSWORD=.*|SQL_APP_PASSWORD=$APP_PW|" .env
  if ! grep -q "^TABULA_AI_API_KEY=." .env && [ -n "$(ai_key)" ]; then
    sed -i '/^TABULA_AI_API_KEY=/d' .env
    printf '\nTABULA_AI_API_KEY=%s\n' "$(ai_key)" >> .env
    ok "chave do Gemini copiada do Kardia/Obol"
  fi
else
  cat > .env <<EOF
# Tabula — gerado por deploy/prometheus-setup.sh. Guarda estes valores no Vaultwarden.
SQL_SA_PASSWORD=$SA
SQL_APP_PASSWORD=$APP_PW
TABULA_API_KEY=$(gen)
TABULA_SETUP_KEY=$(gen)

# Assistente de regras: a mesma chave do Gemini do Kardia (ou do Obol).
TABULA_AI_API_KEY=$(ai_key)
TABULA_AI_MODEL=

# BoardGameGeek (https://boardgamegeek.com/applications): um token para procurar jogos no BGG. Opcional.
BGG_TOKEN=

# Discord: a mesma aplicação do Ludex. Acrescenta o redirect da Tabula no Discord Developer Portal → OAuth2.
DISCORD_CLIENT_ID=$(get DISCORD_CLIENT_ID "$SELF/Ludex/.env")
DISCORD_CLIENT_SECRET=$(get DISCORD_CLIENT_SECRET "$SELF/Ludex/.env")
EOF
  ok ".env criado"
fi
chmod 600 .env

step "porta $PORT"
if ss -ltn 2>/dev/null | grep -q ":$PORT " && ! docker ps --format '{{.Names}}' | grep -q '^tabula-website$'; then
  fail "a porta $PORT já está ocupada: acrescenta TABULA_PORT=<outra> ao .env e corre outra vez"
fi
ok "livre"

step "a compilar no NAS (alguns minutos)"
if ! docker compose build > /tmp/tabula-build.log 2>&1; then
  tail -40 /tmp/tabula-build.log
  fail "a compilação falhou (log completo em /tmp/tabula-build.log). Nada foi alterado no Portainer."
fi
ok "imagens tabula-db-deploy, tabula-webapi e tabula-website"
docker volume inspect tabula_keys >/dev/null 2>&1 || docker volume create tabula_keys >/dev/null
ok "volume tabula_keys"

step "apps.py"
[ -f "$APPS_PY" ] || fail "não encontro $APPS_PY"
if grep -q '"tabula"' "$APPS_PY"; then
  ok "o Tabula já está lá"
else
  cp "$APPS_PY" "$APPS_PY.bak-$(date +%Y%m%d%H%M%S)"
  python3 - "$APPS_PY" <<'PY' || fail "não consegui acrescentar o Tabula ao apps.py"
import re, sys
p = sys.argv[1]; s = open(p).read()
m = re.search(r'^(\s*)"collectbl":[^\n]*\n', s, re.M) or re.search(r'^(\s*)"holo":[^\n]*\n', s, re.M) or re.search(r'^(\s*)"obol":[^\n]*\n', s, re.M)
if not m: sys.exit("no collectbl/holo/obol line")
s = s[:m.end()] + f'{m.group(1)}"tabula":         ("Tabula",         "tabula"),\n' + s[m.end():]
s = re.sub(r'^(Apps: [^\n]*?)(\n)', lambda x: x.group(1) + ("" if "tabula" in x.group(1) else ", tabula") + x.group(2), s, count=1, flags=re.M)
open(p, "w").write(s)
PY
  python3 -m py_compile "$APPS_PY" || fail "o apps.py ficou inválido (cópia em $APPS_PY.bak-*)"
  ok "linha \"tabula\" acrescentada (cópia de segurança ao lado)"
fi

step "stack no Portainer"
set -o pipefail
if bash "$APPS_SH" 2>/dev/null | grep -qE '^tabula +sim'; then
  bash "$APPS_SH" atualizar tabula 2>&1 | sed 's/^/   /' || fail "o apps.sh atualizar falhou (vê acima)"
else
  bash "$APPS_SH" migrar tabula 2>&1 | sed 's/^/   /' || fail "o apps.sh migrar falhou (vê acima)"
fi
set +o pipefail

step "verificações"
for i in $(seq 1 60); do
  state=$(docker inspect -f '{{.State.Status}} {{.State.ExitCode}}' tabula-db-deploy 2>/dev/null)
  [ "${state%% *}" = exited ] && break
  sleep 3
done
[ "$state" = "exited 0" ] || { docker logs tabula-db-deploy 2>&1 | tail -30; fail "o tabula-db-deploy não terminou bem ($state)"; }
ok "base de dados Tabula publicada"

SQLCMD="docker exec shared-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -C -b -h -1 -W"
n=$($SQLCMD -U tabula -P "$APP_PW" -d Tabula -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.procedures" 2>&1 | tr -d '[:space:]')
[[ "$n" =~ ^[0-9]+$ ]] && [ "$n" -ge 20 ] || fail "o login tabula não entra na base Tabula: $n"
ok "login tabula entra na Tabula ($n procedures)"
for other in Obol Milo Kardia LivingDex Ludex Ledger Collectbl; do
  if $SQLCMD -U tabula -P "$APP_PW" -d "$other" -Q "SELECT 1" >/dev/null 2>&1; then
    fail "o login tabula consegue abrir a base $other (não devia)"
  fi
done
ok "e não consegue abrir as bases das outras apps"

for i in $(seq 1 40); do
  code=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORT/create-account")
  [ "$code" = 200 ] && break
  sleep 3
done
[ "$code" = 200 ] || { docker logs tabula-webapi 2>&1 | tail -20; docker logs tabula-website 2>&1 | tail -20; fail "o site não responde (HTTP $code)"; }
ok "site a responder em http://<ip-do-nas>:$PORT"

step "Homepage"
add_card() {
  local f=$1
  [ -f "$f" ] || return 0
  if grep -q -- '- Tabula:' "$f"; then ok "$(basename "$(dirname "$f")")/services.yaml já tem o Tabula"; return 0; fi
  cp "$f" "$f.bak-$(date +%Y%m%d%H%M%S)"
  python3 - "$f" <<'PY' || { echo "   (não encontrei o cartão do Collectbl, do Ludex nem do Obol em $1: acrescenta o Tabula à mão)"; return 0; }
import re, sys
p = sys.argv[1]; s = open(p).read()
m = re.search(r'^( +)- Collectbl:\n((?:\1 +[^\n]*\n)+)', s, re.M) or re.search(r'^( +)- Ludex:\n((?:\1 +[^\n]*\n)+)', s, re.M) or re.search(r'^( +)- Obol:\n((?:\1 +[^\n]*\n)+)', s, re.M)
if not m: sys.exit(1)
i, j = m.group(1), m.group(1) + "    "
server = f"{j}server: prometheus\n" if "server: prometheus" in m.group(2) else ""
card = (f"\n{i}- Tabula:\n{j}icon: mdi-dice-multiple-#f2b33d\n{j}href: http://{{{{HOMEPAGE_VAR_NAS}}}}:5104\n"
        f"{j}description: Jogos de tabuleiro: partidas, stats e regras\n{server}{j}container: tabula-website\n")
end = m.end()
s = s[:end] + card + s[end:]
open(p, "w").write(s)
PY
  ok "cartão do Tabula em $f"
}
add_card "$HOMEPAGE/config/services.yaml"
add_card "$HOMEPAGE/themes/shared/services.yaml"      # o use-theme.sh copia este para config
grep -q -- '- Tabula:' "$HOMEPAGE/config/services.yaml" 2>/dev/null && ok "o Homepage recarrega sozinho (refresca a página)"

echo
echo "Feito. Abre http://<ip-do-nas>:$PORT e cria a primeira conta com o setup key:"
echo "   $(get TABULA_SETUP_KEY .env)"
echo "Guarda o .env no Vaultwarden:  sudo cat $APP/.env"
grep -q "^TABULA_AI_API_KEY=." .env || echo "Nota: não encontrei a chave do Gemini no Kardia nem no Obol. Põe-na em TABULA_AI_API_KEY no .env e corre: sudo bash $APPS_SH atualizar tabula"
