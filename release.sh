#!/bin/bash
# release.sh - Veroeffentlicht NetProfileNext als Release auf der Forgejo-Instanz,
#              auf die "git remote origin" zeigt.
#
# Vorher unter Windows bauen (legt dist/release/ an):
#   build.cmd
#
# Die Schritte:
#   1. Pruefen: sauberer Arbeitsbaum, HEAD auf origin gepusht, die Dateien in
#      dist/release/ passen zur Version und zu SHA256SUMS.txt
#   2. Tag vVERSION setzen und pushen          (SSH, ueber origin)
#   3. Release anlegen                         (REST-API)
#   4. EXEs und SHA256SUMS.txt hochladen       (REST-API)
#   5. Gegenprobe: Anhaenge zurueckladen und Pruefsummen vergleichen
#
# Verwendung:
#   bash release.sh                    # Version aus src/NetProfileNext/NetProfileNext.csproj
#   bash release.sh 0.3.1              # Version ausdruecklich
#   bash release.sh --dry-run          # nur pruefen, nichts veroeffentlichen
#
# Optionen:
#   -n, --notes-file DATEI Release-Text aus DATEI lesen
#                          (Vorgabe: der Abschnitt "## VERSION" aus CHANGELOG.md)
#       --prerelease       als Vorabversion kennzeichnen
#       --draft            als Entwurf anlegen
#       --force            bei einem vorhandenen Release: Release-Text aktualisieren, Anhaenge
#                          gleichen Namens ersetzen und Anhaenge entfernen, die nicht mehr zu den
#                          Dateien gehoeren (z. B. nach einer Umbenennung)
#       --dry-run          alle Pruefungen, aber kein Schreibzugriff
#       --insecure         TLS-Zertifikat der Instanz nicht pruefen
#   -h, --help             diese Hilfe
#
# Instanz:
#   Host, Eigentuemer und Repository kommen aus der URL von "git remote origin"
#   (steht in .git/config, nicht im Repository). Der Port der REST-API ist ein
#   anderer als der des SSH-Zugangs: $FORGEJO_API_PORT, Vorgabe 3053.
#   Ueberschreibbar: $FORGEJO_HOST, $FORGEJO_API_PORT, $FORGEJO_OWNER, $FORGEJO_REPO.
#
# TLS:
#   Das Zertifikat der Instanz ist selbstsigniert und wird gegen eine CA-Datei
#   geprueft: $FORGEJO_CAFILE, Vorgabe ~/.config/scidc/forgejo-ca.pem (dieselbe
#   wie bei den anderen Projekten). Ohne Datei bricht das Skript ab, ausser mit
#   --insecure.
#
# Anmeldung:
#   Schritt 2 laeuft ueber den SSH-Schluessel, Schritt 3-5 brauchen Benutzer und
#   Geheimnis fuer die REST-API: $FORGEJO_CRED ("benutzer:geheim"), sonst die
#   Zeile fuer den Eigentuemer aus ~/.git-credentials. Das Geheimnis wird nie
#   ausgegeben und nie als Befehlszeilenargument uebergeben (curl liest es ueber
#   --config von der Standardeingabe).

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

# --- Instanz aus "git remote origin" -----------------------------------------
origin_url=$(git config --get remote.origin.url 2>/dev/null || true)
origin_rest=${origin_url#*://}
origin_rest=${origin_rest#*@}
origin_host=${origin_rest%%[:/]*}
origin_path=${origin_rest#"$origin_host"}
origin_path=${origin_path#:}
case $origin_path in [0-9]*/*) origin_path=${origin_path#*/} ;; esac
origin_path=${origin_path#/}
origin_path=${origin_path%.git}

FORGEJO_HOST="${FORGEJO_HOST:-$origin_host}"
FORGEJO_PORT="${FORGEJO_API_PORT:-3053}"
REPO_OWNER="${FORGEJO_OWNER:-${origin_path%%/*}}"
REPO_NAME="${FORGEJO_REPO:-${origin_path##*/}}"
API="https://${FORGEJO_HOST}:${FORGEJO_PORT}/api/v1/repos/${REPO_OWNER}/${REPO_NAME}"

# --- Argumente ---------------------------------------------------------------
VERSION=""; NOTES_FILE=""
PRERELEASE=false; DRAFT=false; FORCE=false; DRY_RUN=false; INSECURE=false
CAFILE="${FORGEJO_CAFILE:-$HOME/.config/scidc/forgejo-ca.pem}"

usage() { sed -n '2,/^set -euo/p' "$0" | sed 's/^# \{0,1\}//;$d'; }

while [ $# -gt 0 ]; do
	case "$1" in
		-n|--notes-file) NOTES_FILE="$2"; shift 2 ;;
		--prerelease)    PRERELEASE=true; shift ;;
		--draft)         DRAFT=true; shift ;;
		--force)         FORCE=true; shift ;;
		--dry-run)       DRY_RUN=true; shift ;;
		--insecure)      INSECURE=true; shift ;;
		-h|--help)       usage; exit 0 ;;
		-*)              echo "Unbekannte Option: $1" >&2; exit 2 ;;
		*)               VERSION="$1"; shift ;;
	esac
done

fail() { echo "FEHLER: $*" >&2; exit 1; }
step() { echo; echo "=== $* ==="; }

[ -n "$FORGEJO_HOST" ] || fail "kein Host - \"git remote origin\" setzen oder \$FORGEJO_HOST angeben"
[ -n "$REPO_OWNER" ] && [ -n "$REPO_NAME" ] && [ "$REPO_OWNER" != "$REPO_NAME" ] || \
	fail "Eigentuemer/Repository nicht aus origin ableitbar - \$FORGEJO_OWNER und \$FORGEJO_REPO setzen"
command -v python3 >/dev/null || fail "python3 wird zum Lesen der API-Antworten gebraucht"

# --- Version, Tag, Dateien ---------------------------------------------------
if [ -z "$VERSION" ]; then
	VERSION=$(sed -n 's#.*<Version>\(.*\)</Version>.*#\1#p' src/NetProfileNext/NetProfileNext.csproj | head -n1)
fi
[ -n "$VERSION" ] || fail "Version nicht ermittelbar"
TAG="v${VERSION}"
DIST="dist/release"
ASSETS=("$DIST/NetProfileNext-${VERSION}.exe")
ASSETS+=("$DIST/SHA256SUMS.txt")

step "1. Pruefungen (Version ${VERSION}, Tag ${TAG}, ${REPO_OWNER}/${REPO_NAME} auf ${FORGEJO_HOST})"
for a in "${ASSETS[@]}"; do
	[ -f "$a" ] || fail "$a fehlt - erst unter Windows bauen: build.cmd"
done
( cd "$DIST" && sha256sum --quiet -c SHA256SUMS.txt ) || fail "Pruefsummen in $DIST/SHA256SUMS.txt stimmen nicht"
for a in "${ASSETS[@]}"; do
	case $a in *.exe) grep -q " $(basename "$a")\$" "$DIST/SHA256SUMS.txt" || fail "$(basename "$a") fehlt in SHA256SUMS.txt" ;; esac
done
echo "Dateien: ${ASSETS[*]}"

[ -z "$(git status --porcelain)" ] || fail "Arbeitsbaum ist nicht sauber (erst committen)"
git fetch -q origin
branch=$(git rev-parse --abbrev-ref HEAD)
[ "$(git rev-parse HEAD)" = "$(git rev-parse "origin/${branch}")" ] || fail "HEAD ist nicht auf origin/${branch} gepusht"

if [ -n "$NOTES_FILE" ]; then
	[ -f "$NOTES_FILE" ] || fail "$NOTES_FILE nicht gefunden"
	NOTES=$(cat "$NOTES_FILE")
else
	NOTES=$(awk -v v="## ${VERSION}" '
		$0 == v || index($0, v " ") == 1 { on = 1; next }
		on && /^## / { exit }
		on { print }' CHANGELOG.md | tr -d '\r' | sed -e '/./,$!d')
	[ -n "$NOTES" ] || fail "kein Abschnitt \"## ${VERSION}\" in CHANGELOG.md (oder --notes-file angeben)"
fi

# --- TLS und Anmeldung -------------------------------------------------------
CURL_OPTS=(-sS)
if [ "$INSECURE" = true ]; then
	CURL_OPTS+=(-k)
elif [ -f "$CAFILE" ]; then
	CURL_OPTS+=(--cacert "$CAFILE")
else
	fail "CA-Datei $CAFILE fehlt (siehe --help) - oder ausdruecklich --insecure angeben"
fi

CRED="${FORGEJO_CRED:-}"
if [ -z "$CRED" ] && [ -f "$HOME/.git-credentials" ]; then
	line=$(grep -aE "^https?://${REPO_OWNER}:[^@]+@" "$HOME/.git-credentials" | head -n1 || true)
	[ -n "$line" ] && CRED=$(printf '%s\n' "$line" | sed -E 's#^https?://([^@]+)@.*#\1#')
fi
[ -n "$CRED" ] || fail "keine Zugangsdaten fuer ${REPO_OWNER} (\$FORGEJO_CRED oder ~/.git-credentials)"

api() { printf 'user = "%s"\n' "$CRED" | curl "${CURL_OPTS[@]}" --config - "$@"; }
json() { python3 -c "import json,sys
try: d = json.load(sys.stdin)
except Exception: d = None
$1" | tr -d '\r'; }  # python under Windows writes CRLF

if [ "$DRY_RUN" = true ]; then
	code=$(api -o /dev/null -w '%{http_code}' "$API")
	[ "$code" = 200 ] || fail "API nicht erreichbar oder Anmeldung abgelehnt (HTTP $code)"
	echo "API erreichbar, Anmeldung ok."
	echo; echo "--- Release-Text ---"; echo "$NOTES"; echo "--------------------"
	echo "Trockenlauf: nichts veroeffentlicht."
	exit 0
fi

# --- 2. Tag ------------------------------------------------------------------
step "2. Tag ${TAG}"
if git rev-parse -q --verify "refs/tags/${TAG}" >/dev/null; then
	echo "Tag existiert bereits ($(git rev-list -n1 --abbrev-commit "$TAG"))."
	[ "$(git rev-list -n1 "$TAG")" = "$(git rev-parse HEAD)" ] || echo "Hinweis: Tag zeigt nicht auf HEAD - die EXEs muessen aus dem Stand des Tags gebaut sein."
else
	git tag -a "$TAG" -m "NetProfileNext ${VERSION}"
fi
git push -q origin "refs/tags/${TAG}"
echo "Tag gepusht."

# --- 3. Release --------------------------------------------------------------
step "3. Release"
REL_ID=$(api "$API/releases/tags/${TAG}" | json 'print(d.get("id", "") if isinstance(d, dict) else "")')
if [ -n "$REL_ID" ]; then
	echo "Release existiert bereits (ID ${REL_ID})."
	if [ "$FORCE" = true ]; then
		body=$(VER="$VERSION" NOTES="$NOTES" python3 -c 'import json, os
print(json.dumps({"name": "NetProfileNext " + os.environ["VER"], "body": os.environ["NOTES"]}))')
		resp=$(api -H "Content-Type: application/json" -X PATCH -d "$body" "$API/releases/${REL_ID}")
		[ -n "$(printf '%s' "$resp" | json 'print(d.get("id", "") if isinstance(d, dict) else "")')" ] || \
			fail "Release-Text nicht aktualisierbar. Antwort: $resp"
		echo "Release-Text aktualisiert."
	fi
else
	body=$(TAG="$TAG" VER="$VERSION" NOTES="$NOTES" PRE="$PRERELEASE" DRAFT="$DRAFT" python3 -c 'import json, os
print(json.dumps({"tag_name": os.environ["TAG"], "name": "NetProfileNext " + os.environ["VER"],
                  "body": os.environ["NOTES"], "prerelease": os.environ["PRE"] == "true",
                  "draft": os.environ["DRAFT"] == "true"}))')
	resp=$(api -H "Content-Type: application/json" -X POST -d "$body" "$API/releases")
	REL_ID=$(printf '%s' "$resp" | json 'print(d.get("id", "") if isinstance(d, dict) else "")')
	[ -n "$REL_ID" ] || fail "Release nicht anlegbar. Antwort: $resp"
	echo "Release angelegt (ID ${REL_ID})."
fi

# --- 4. Anhaenge -------------------------------------------------------------
step "4. Anhaenge"
if [ "$FORCE" = true ]; then
	names=$(for a in "${ASSETS[@]}"; do basename "$a"; done)
	api "$API/releases/${REL_ID}/assets" | NAMES="$names" json '
import os
keep = set(os.environ["NAMES"].split("\n"))
for x in d or []:
    if x.get("name") not in keep: print(str(x["id"]) + "\t" + x["name"])' |
	while IFS=$'\t' read -r id name; do
		api -X DELETE "$API/releases/${REL_ID}/assets/${id}" >/dev/null
		echo "$name entfernt (gehoert nicht mehr zu den Dateien)."
	done
fi
for a in "${ASSETS[@]}"; do
	name=$(basename "$a")
	existing=$(api "$API/releases/${REL_ID}/assets" | NAME="$name" json '
import os
print(next((str(x["id"]) for x in (d or []) if x.get("name") == os.environ["NAME"]), ""))')
	if [ -n "$existing" ]; then
		[ "$FORCE" = true ] || { echo "$name ist schon angehaengt (--force ersetzt ihn)."; continue; }
		api -X DELETE "$API/releases/${REL_ID}/assets/${existing}" >/dev/null
	fi
	resp=$(api -X POST -F "attachment=@${a};type=application/octet-stream" "$API/releases/${REL_ID}/assets?name=${name}")
	[ -n "$(printf '%s' "$resp" | json 'print(d.get("id", "") if isinstance(d, dict) else "")')" ] || \
		fail "Hochladen von $name fehlgeschlagen. Antwort: $resp"
	echo "$name hochgeladen."
done

# --- 5. Gegenprobe -----------------------------------------------------------
step "5. Gegenprobe"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
api "$API/releases/${REL_ID}/assets" | json 'for x in d or []: print(x["name"] + "\t" + x["browser_download_url"])' |
while IFS=$'\t' read -r name url; do
	[ -f "$DIST/$name" ] || continue
	# Download over the API host (its certificate is the one checked) instead of the public address
	api -L -o "$tmp/$name" "https://${FORGEJO_HOST}:${FORGEJO_PORT}/${url#*://*/}"
	want=$(sha256sum "$DIST/$name" | cut -d' ' -f1); got=$(sha256sum "$tmp/$name" | cut -d' ' -f1)
	[ "$want" = "$got" ] || fail "Pruefsumme von $name weicht ab (lokal $want, Forgejo $got)"
	echo "$name: Pruefsumme stimmt."
done

echo
echo "Fertig: $(api "$API/releases/${REL_ID}" | json 'print(d.get("html_url", "") if isinstance(d, dict) else "")')"