#!/usr/bin/env python3
import copy
import json
import os
import re
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer


ROOT_DIR = os.path.dirname(os.path.abspath(__file__))
MANIFEST_PATH = os.path.join(ROOT_DIR, "manifest.json")
GAMES_DIR = os.path.join(ROOT_DIR, "games")
ADMIN_HOST = "127.0.0.1"
ADMIN_PORT = 8001
_LOCK = threading.Lock()


HTML = """<!doctype html>
<html lang=\"en\">
<head>
  <meta charset=\"utf-8\" />
  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />
  <title>Proto Server Admin</title>
  <style>
    :root {
      --bg-1:#f7f7f2; --bg-2:#ece8df; --card:#fff; --ink:#1f1f1a;
      --soft:#575448; --accent:#c95a24; --ok:#2e7d32; --warn:#a35e00; --line:#d4d0c4;
    }
    * { box-sizing: border-box; }
    body { margin:0; color:var(--ink); font:15px/1.45 ui-sans-serif,-apple-system,sans-serif;
           background:linear-gradient(140deg,var(--bg-1),var(--bg-2)); min-height:100vh; }
    .wrap { max-width:1200px; margin:24px auto 80px; padding:0 16px; }
    .head { display:flex; flex-wrap:wrap; gap:12px; align-items:center;
            justify-content:space-between; margin-bottom:14px; }
    h1 { margin:0; font-size:28px; font-weight:700; }
    .muted { color:var(--soft); font-size:13px; }
    .status { margin:12px 0 16px; min-height:22px; font-size:14px; color:var(--soft); }
    .status.ok { color:var(--ok); } .status.warn { color:var(--warn); }
    button, select { border:1px solid var(--line); border-radius:9px; background:#fff;
                     color:var(--ink); padding:7px 11px; font:inherit; cursor:pointer; }
    button { background:var(--accent); color:#fff; border-color:transparent; font-weight:600; }
    button.alt { background:#fff; color:var(--ink); border-color:var(--line); font-weight:500; }
    button.add-btn { background:#15803d; }
    button.rm-btn  { background:#b91c1c; padding:5px 9px; font-size:13px; }
    button:disabled { opacity:.55; cursor:default; }
    .card { background:var(--card); border:1px solid var(--line); border-radius:14px;
            box-shadow:0 6px 18px rgba(33,27,17,.07); padding:14px; }
    .card-title { margin:0; font-size:17px; font-weight:700; }
    .card-sub { margin:2px 0 10px; color:var(--soft); font-size:13px; }
    .active-badge { display:inline-block; margin:0 0 10px; font-size:12px;
                    border:1px solid #a8d1ac; color:#1e5e22; background:#eaf6eb;
                    border-radius:999px; padding:3px 9px; }
    .row { display:flex; gap:8px; align-items:center; flex-wrap:wrap; }
    .hint { margin-top:8px; color:var(--soft); font-size:12px; }
    code { background:#f6f3ea; border:1px solid #ece7d9; padding:2px 6px;
           border-radius:6px; font-size:12px; }
    .shared-badge { display:inline-block; font-size:11px; font-weight:700; padding:2px 7px;
                    border-radius:999px; background:#dbeafe; color:#1d4ed8;
                    border:1px solid #93c5fd; margin-left:5px; vertical-align:middle; }
    .dep-tag { display:inline-block; font-size:11px; padding:2px 7px; border-radius:999px;
               background:#f3f4f6; color:#6b7280; border:1px solid #d1d5db;
               margin-left:4px; vertical-align:middle; }
    .dll-list { margin:8px 0 0; }
    .dll-row { display:flex; align-items:center; gap:4px; padding:2px 0;
               font-size:12px; color:var(--soft); }
    /* Shared Libraries */
    .shared-section { margin-bottom:22px; }
    .shared-section > h2 { margin:0 0 10px; font-size:16px; font-weight:600; color:var(--soft); }
    .shared-grid { display:flex; flex-wrap:wrap; gap:10px; }
    /* Two-column layout */
    .two-col { display:grid; grid-template-columns:1fr 1.7fr; gap:22px; align-items:start; }
    .panel-head { display:flex; align-items:center; gap:8px; margin-bottom:12px;
                  border-bottom:2px solid var(--line); padding-bottom:10px; }
    .panel-head h2 { margin:0; font-size:17px; font-weight:700; color:var(--soft); }
    .count-badge { background:#e5e7eb; color:#374151; font-size:12px; font-weight:700;
                   padding:2px 8px; border-radius:999px; }
    .avail-card { display:flex; align-items:center; justify-content:space-between;
                  background:var(--card); border:1px solid var(--line); border-radius:12px;
                  box-shadow:0 4px 12px rgba(33,27,17,.05); padding:12px 14px;
                  gap:10px; margin-bottom:8px; }
    .avail-title { font-size:15px; font-weight:700; margin:0 0 2px; }
    .avail-sub { font-size:12px; color:var(--soft); }
    .manifest-card { margin-bottom:12px; }
    .empty-hint { color:var(--soft); font-size:14px; font-style:italic;
                  padding:20px 0; text-align:center; }
  </style>
</head>
<body>
  <div class=\"wrap\">
    <div class=\"head\">
      <div>
        <h1>Server Management</h1>
        <div class=\"muted\">Add &amp; remove games on the fly \u2014 manage DLL versions per game</div>
      </div>
      <button class=\"alt\" id=\"refreshBtn\">Refresh</button>
    </div>
    <div id=\"status\" class=\"status\"></div>
    <div id=\"shared-panel\"></div>
    <div class=\"two-col\">
      <div>
        <div class=\"panel-head\">
          <h2>Available Games</h2>
          <span id=\"avail-count\" class=\"count-badge\">0</span>
        </div>
        <div id=\"available\"></div>
        <div id=\"avail-empty\" class=\"empty-hint\">
          No games available.<br>
          Remove a game from manifest, or drop a new DLL folder in <code>Server/games/</code>.
        </div>
      </div>
      <div>
        <div class=\"panel-head\">
          <h2>Games in Manifest</h2>
          <span id=\"games-count\" class=\"count-badge\">0</span>
        </div>
        <div id=\"games\"></div>
      </div>
    </div>
  </div>

  <script>
    const statusEl  = document.getElementById('status');
    const gamesEl   = document.getElementById('games');
    const availEl   = document.getElementById('available');
    const availEmpty = document.getElementById('avail-empty');
    const refreshBtn = document.getElementById('refreshBtn');

    function setStatus(msg, kind) {
      statusEl.textContent = msg || '';
      statusEl.className = 'status' + (kind ? ' ' + kind : '');
    }
    function esc(t) {
      return String(t).replaceAll('&','&amp;').replaceAll('<','&lt;')
                      .replaceAll('>','&gt;').replaceAll('\"','&quot;');
    }

    function dllRows(dlls) {
      if (!dlls || !dlls.length) return '';
      return '<div class=\"dll-list\">' + dlls.map(d => {
        const shared = d.is_shared ? '<span class=\"shared-badge\">SHARED</span>' : '';
        const dep    = d.depends_on
          ? `<span class=\"dep-tag\">depends on: ${esc(d.depends_on)}</span>` : '';
        return `<div class=\"dll-row\"><code>${esc(d.assembly_name || d.id)}</code>${shared}${dep}</div>`;
      }).join('') + '</div>';
    }

    function sharedPanel(games) {
      const seen = new Map();
      (games || []).forEach(g => {
        (g.dlls || []).forEach(d => {
          if (!d.is_shared) return;
          if (!seen.has(d.assembly_name)) seen.set(d.assembly_name, { dll: d, usedBy: [] });
          seen.get(d.assembly_name).usedBy.push(g.name || g.id);
        });
      });
      if (!seen.size) return '';
      const cards = [...seen.values()].map(({ dll, usedBy }) => `
        <article class=\"card\" style=\"min-width:220px;max-width:320px\">
          <div style=\"display:flex;align-items:center;gap:6px;margin-bottom:6px\">
            <code style=\"font-size:14px\">${esc(dll.assembly_name || dll.id)}</code>
            <span class=\"shared-badge\">SHARED</span>
          </div>
          <div style=\"font-size:12px;color:#6b7280\">url: <code>${esc(dll.url || '')}</code></div>
          <div style=\"font-size:12px;margin-top:4px\">Used by: ${[...new Set(usedBy)].map(esc).join(', ')}</div>
        </article>`).join('');
      return `<div class=\"shared-section\"><h2>Shared Libraries</h2>
        <div class=\"shared-grid\">${cards}</div></div>`;
    }

    function availableCard(game) {
      const src = game.source === 'catalog' ? 'previously removed' : 'new on disk';
      return `<div class=\"avail-card\" data-avail-id=\"${esc(game.id)}\">
        <div>
          <div class=\"avail-title\">${esc(game.name || game.id)}</div>
          <div class=\"avail-sub\">id: <code>${esc(game.id)}</code> &nbsp;\u00b7&nbsp; ${src}</div>
        </div>
        <button class=\"add-btn\">+ Add</button>
      </div>`;
    }

    function gameCard(game) {
      const versions = game.available_versions || [];
      const opts = versions.map(v =>
        `<option value=\"${esc(v.id)}\"${v.id === game.active_version ? ' selected' : ''}>${esc(v.id)}</option>`
      ).join('');
      const hasV = versions.length > 0;
      return `<article class=\"card manifest-card\" data-game-id=\"${esc(game.id)}\">
        <div style=\"display:flex;justify-content:space-between;align-items:flex-start\">
          <div>
            <h3 class=\"card-title\">${esc(game.name || game.id)}</h3>
            <div class=\"card-sub\">id: <code>${esc(game.id)}</code></div>
          </div>
          <button class=\"rm-btn\">Remove</button>
        </div>
        <div class=\"active-badge\">active: ${esc(game.active_version || 'unknown')}</div>
        <div class=\"row\">
          <select ${hasV ? '' : 'disabled'}>${opts || '<option>none</option>'}</select>
          <button ${hasV ? '' : 'disabled'}>Activate</button>
        </div>
        ${dllRows(game.dlls)}
        <div class=\"hint\">Updates entry_class, dll urls/assembly names, and component bindings</div>
      </article>`;
    }

    async function load() {
      setStatus('Loading...');
      gamesEl.innerHTML = '';
      availEl.innerHTML = '';
      try {
        const [mRes, aRes] = await Promise.all([
          fetch('/api/manifest',  { cache: 'no-store' }),
          fetch('/api/available', { cache: 'no-store' }),
        ]);
        if (!mRes.ok) throw new Error('Failed to fetch manifest');
        const mData = await mRes.json();
        const aData = aRes.ok ? await aRes.json() : { available: [] };
        const games = mData.games   || [];
        const avail = aData.available || [];

        document.getElementById('shared-panel').innerHTML = sharedPanel(games);
        document.getElementById('games-count').textContent = games.length;
        document.getElementById('avail-count').textContent = avail.length;
        availEmpty.style.display = avail.length ? 'none' : '';

        gamesEl.innerHTML = games.map(gameCard).join('');
        availEl.innerHTML = avail.map(availableCard).join('');
        attachHandlers();
        setStatus(`${games.length} game(s) in manifest, ${avail.length} available.`, 'ok');
      } catch (err) {
        setStatus('Load failed. Check admin.py logs.', 'warn');
        console.error(err);
      }
    }

    function attachHandlers() {
      // Manifest cards: Activate + Remove
      document.querySelectorAll('[data-game-id]').forEach(card => {
        const gameId = card.getAttribute('data-game-id');
        const sel    = card.querySelector('select');
        const actBtn = card.querySelector('button:not(.rm-btn):not(.alt)');
        const rmBtn  = card.querySelector('.rm-btn');

        if (actBtn && sel && !sel.disabled) {
          actBtn.addEventListener('click', async () => {
            actBtn.disabled = true;
            setStatus(`Switching ${gameId} \u2192 ${sel.value}\u2026`);
            try {
              const r = await fetch('/api/set-version', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ game_id: gameId, version: sel.value }),
              });
              const b = await r.json();
              if (!r.ok || !b.ok) throw new Error(b.error || 'Switch failed');
              setStatus(`Switched ${gameId} \u2192 ${sel.value}.`, 'ok');
              await load();
            } catch (e) { setStatus(String(e.message || e), 'warn'); }
            finally { actBtn.disabled = false; }
          });
        }
        if (rmBtn) {
          rmBtn.addEventListener('click', async () => {
            rmBtn.disabled = true;
            setStatus(`Removing ${gameId}\u2026`);
            try {
              const r = await fetch('/api/remove-game', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ game_id: gameId }),
              });
              const b = await r.json();
              if (!r.ok || !b.ok) throw new Error(b.error || 'Remove failed');
              setStatus(`Removed ${gameId} from manifest.`, 'ok');
              await load();
            } catch (e) { setStatus(String(e.message || e), 'warn'); }
            finally { rmBtn.disabled = false; }
          });
        }
      });

      // Available cards: Add
      document.querySelectorAll('[data-avail-id]').forEach(card => {
        const gameId = card.getAttribute('data-avail-id');
        const addBtn = card.querySelector('.add-btn');
        if (!addBtn) return;
        addBtn.addEventListener('click', async () => {
          addBtn.disabled = true;
          setStatus(`Adding ${gameId}\u2026`);
          try {
            const r = await fetch('/api/add-game', {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({ game_id: gameId }),
            });
            const b = await r.json();
            if (!r.ok || !b.ok) throw new Error(b.error || 'Add failed');
            setStatus(`Added ${gameId} to manifest.`, 'ok');
            await load();
          } catch (e) { setStatus(String(e.message || e), 'warn'); }
          finally { addBtn.disabled = false; }
        });
      });
    }

    refreshBtn.addEventListener('click', load);
    load();
  </script>
</body>
</html>
"""


def load_manifest():
    with open(MANIFEST_PATH, "r", encoding="utf-8") as f:
        return json.load(f)


def save_manifest(data):
    temp_path = MANIFEST_PATH + ".tmp"
    with open(temp_path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)
        f.write("\n")
    os.replace(temp_path, MANIFEST_PATH)


# ─────────────────────────────────────────────────────────────────────────────
# Disk-scan helpers
# ─────────────────────────────────────────────────────────────────────────────

def find_game_folder(game_id):
    """Find the actual folder name for a game id (case-insensitive, ignores non-alphanumeric)."""
    if not os.path.isdir(GAMES_DIR):
        return None
    game_key = re.sub(r'[^a-z0-9]', '', game_id.lower())
    for name in sorted(os.listdir(GAMES_DIR)):
        folder_key = re.sub(r'[^a-z0-9]', '', name.lower())
        if folder_key == game_key:
            folder = os.path.join(GAMES_DIR, name)
            if os.path.isdir(folder):
                return folder, name
    return None


def derive_version_id(game_id, dll_stem):
    """Derive a short version id from a dll filename stem.
    clicker       -> v1
    clicker_v1    -> v1
    clicker_v2    -> v2
    clicker_faulty -> faulty
    """
    stem_lower = dll_stem.lower()
    game_lower = game_id.lower()
    if stem_lower == game_lower:
        return "v1"
    prefix = game_lower + "_"
    if stem_lower.startswith(prefix):
        tag = stem_lower[len(prefix):]
        return "v1" if tag == "v1" else tag
    return stem_lower


def derive_entry_class(folder_name, game_id, dll_stem):
    """Derive a best-guess entry_class from a dll filename stem.
    Namespace is always folder_name.  Class = {FolderName}{Suffix}Game.
    clicker_v2  -> Clicker.ClickerV2Game
    clicker_faulty -> Clicker.ClickerFaultyGame
    runnergame  -> RunnerGame.RunnerGameGame
    """
    stem_lower = dll_stem.lower()
    game_lower = game_id.lower()

    if stem_lower == game_lower:
        return f"{folder_name}.{folder_name}Game"

    prefix = game_lower + "_"
    if not stem_lower.startswith(prefix):
        return f"{folder_name}.{dll_stem}Game"

    tag = dll_stem[len(prefix):]   # e.g. "v2", "faulty", original casing

    if tag.lower() == "v1":
        return f"{folder_name}.{folder_name}Game"

    # vN -> VN, faulty -> Faulty, etc.
    if re.match(r'^v\d+$', tag, re.IGNORECASE):
        suffix = tag.upper()           # v2 -> V2
    else:
        suffix = tag[0].upper() + tag[1:]   # faulty -> Faulty

    return f"{folder_name}.{folder_name}{suffix}Game"


def _dll_stem_from_version(version):
    """Return lowercased stem of the first dll url in a version entry, or None."""
    for vdll in (version.get("dlls") or []):
        url = vdll.get("url") or ""
        fname = url.split("/")[-1]
        if fname.lower().endswith(".dll"):
            return fname[:-4].lower()
    return None


def sync_versions_from_disk(manifest):
    """Scan game folders and keep each game's versions[] in sync with disk.

    - Adds a new version entry for any .dll found on disk with no matching entry.
    - Removes version entries whose .dll no longer exists on disk.
    - Normalises assembly_name to always equal the base game_id (same asmdef for all versions).
    - If the active default_version was removed, advances to the first remaining version.

    Returns True if the manifest was modified (caller should save it).
    """
    changed = False

    for game in manifest.get("games", []):
        game_id = game.get("id")
        if not game_id:
            continue

        result = find_game_folder(game_id)
        if result is None:
            continue
        folder_path, folder_name = result

        try:
            dll_files = sorted(
                f for f in os.listdir(folder_path) if f.lower().endswith(".dll")
            )
        except OSError:
            continue

        disk_stems = {f[:-4].lower() for f in dll_files}

        # Ensure versions[] list exists
        if not isinstance(game.get("versions"), list):
            game["versions"] = []
            changed = True
        versions = game["versions"]

        # --- Remove stale version entries (DLL deleted from disk) ---
        surviving = []
        for v in versions:
            stem = _dll_stem_from_version(v)
            if stem is None or stem in disk_stems:
                surviving.append(v)
            else:
                print(f"[admin] sync: removing version '{v.get('id')}' from '{game_id}' "
                      f"(dll '{stem}.dll' no longer on disk)")
                changed = True
        versions[:] = surviving

        # --- Add new version entries for DLLs not yet tracked ---
        tracked_stems = {_dll_stem_from_version(v) for v in versions} - {None}

        for dll_file in dll_files:
            stem = dll_file[:-4].lower()
            if stem in tracked_stems:
                continue
            version_id = derive_version_id(game_id, dll_file[:-4])
            entry_class = derive_entry_class(folder_name, game_id, dll_file[:-4])
            rel_url = f"games/{folder_name}/{dll_file}"
            new_version = {
                "id": version_id,
                "entry_class": entry_class,
                "dlls": [{"id": game_id, "assembly_name": game_id, "url": rel_url}],
            }
            print(f"[admin] sync: adding version '{version_id}' to '{game_id}' "
                  f"(entry_class={entry_class})")
            versions.append(new_version)
            changed = True

        # --- Normalise assembly_name to base game_id in versions[] and active dlls ---
        for v in versions:
            for vdll in (v.get("dlls") or []):
                if vdll.get("is_shared"):
                    continue  # Never normalise shared-lib assembly names
                if vdll.get("assembly_name") != game_id:
                    vdll["assembly_name"] = game_id
                    changed = True
        for dll_entry in (game.get("dlls") or []):
            if dll_entry.get("is_shared"):
                continue  # Never normalise shared-lib assembly names
            if dll_entry.get("assembly_name") and dll_entry["assembly_name"] != game_id:
                dll_entry["assembly_name"] = game_id
                changed = True

        # --- If active default_version was removed, advance to first remaining ---
        default_v = game.get("default_version")
        if default_v and not any(v.get("id") == default_v for v in versions):
            if versions:
                game["default_version"] = versions[0]["id"]
                print(f"[admin] sync: active version '{default_v}' removed from "
                      f"'{game_id}', advancing to '{game['default_version']}'")
                changed = True

    return changed


# ─────────────────────────────────────────────────────────────────────────────
# Original manifest helpers
# ─────────────────────────────────────────────────────────────────────────────

def active_version_id(game, versions):
    current_entry = game.get("entry_class")
    current_bindings = game.get("component_bindings")
    current_dlls = game.get("dlls") or []

    for version in versions:
        if version.get("entry_class") != current_entry:
            continue

        vdlls = version.get("dlls") or []
        matched = True
        for vdll in vdlls:
            target = next((d for d in current_dlls if d.get("id") == vdll.get("id")), None)
            if not target:
                matched = False
                break
            if vdll.get("url") and vdll.get("url") != target.get("url"):
                matched = False
                break
            if vdll.get("assembly_name") and vdll.get("assembly_name") != target.get("assembly_name"):
                matched = False
                break

        if not matched:
            continue

        if "component_bindings" in version:
            if version.get("component_bindings") != current_bindings:
                continue

        return version.get("id")

    return game.get("default_version")


def extract_legacy_versions(game):
    versions = []
    dlls = game.get("dlls") or []

    if game.get("v1_entry_class"):
        v = {
            "id": "v1",
            "entry_class": game.get("v1_entry_class"),
            "dlls": [],
            "source": "legacy",
        }
        for d in dlls:
            dv = {"id": d.get("id")}
            if d.get("_v1_url"):
                dv["url"] = d.get("_v1_url")
            if d.get("_v1_assembly_name"):
                dv["assembly_name"] = d.get("_v1_assembly_name")
            if len(dv) > 1:
                v["dlls"].append(dv)
        versions.append(v)

    if game.get("_entry_class"):
        v = {
            "id": "faulty",
            "entry_class": game.get("_entry_class"),
            "dlls": [],
            "source": "legacy",
        }
        for d in dlls:
            dv = {"id": d.get("id")}
            if d.get("_url"):
                dv["url"] = d.get("_url")
            if d.get("_faulty_assembly_name"):
                dv["assembly_name"] = d.get("_faulty_assembly_name")
            if len(dv) > 1:
                v["dlls"].append(dv)
        versions.append(v)

    if game.get("entry_class"):
        v = {
            "id": game.get("default_version") or "current",
            "entry_class": game.get("entry_class"),
            "dlls": [],
            "source": "legacy",
        }
        for d in dlls:
            dv = {"id": d.get("id")}
            if d.get("url"):
                dv["url"] = d.get("url")
            if d.get("assembly_name"):
                dv["assembly_name"] = d.get("assembly_name")
            if len(dv) > 1:
                v["dlls"].append(dv)
        if game.get("component_bindings") is not None:
            v["component_bindings"] = copy.deepcopy(game.get("component_bindings"))
        versions.append(v)

    unique = []
    seen = set()
    for v in versions:
        vid = v.get("id")
        if not vid or vid in seen:
            continue
        seen.add(vid)
        unique.append(v)
    return unique


def get_versions_for_game(game):
    versions = game.get("versions")
    if isinstance(versions, list) and versions:
        return copy.deepcopy(versions)
    return extract_legacy_versions(game)


def apply_version(game, version_id):
    versions = get_versions_for_game(game)
    chosen = next((v for v in versions if v.get("id") == version_id), None)
    if not chosen:
        raise ValueError(f"Version '{version_id}' not found for game '{game.get('id')}'")

    if chosen.get("entry_class"):
        game["entry_class"] = chosen.get("entry_class")

    if "component_bindings" in chosen:
        game["component_bindings"] = copy.deepcopy(chosen.get("component_bindings"))
    # If the version entry has no component_bindings key, leave the root entry's
    # bindings untouched — do not strip them.

    chosen_dlls = chosen.get("dlls") or []
    game_dlls = game.get("dlls") or []
    for d in chosen_dlls:
        target = next((g for g in game_dlls if g.get("id") == d.get("id")), None)
        if not target:
            continue
        if d.get("url"):
            target["url"] = d.get("url")
        if d.get("assembly_name"):
            target["assembly_name"] = d.get("assembly_name")

    game["default_version"] = chosen.get("id")


# ---------------------------------------------------------------------------
# Available-games helpers
# ---------------------------------------------------------------------------

def _get_shared_folder_names(manifest):
    """Return lowercase folder names of shared-lib DLLs (derived from their URLs)."""
    shared = set()
    for game in manifest.get("games", []) + manifest.get("catalog", []):
        for d in (game.get("dlls") or []):
            if d.get("is_shared"):
                parts = (d.get("url") or "").split("/")
                if len(parts) >= 2:
                    shared.add(parts[-2].lower())
    return shared


def _scan_disk_new_games(active_ids, catalog_ids, shared_folder_names):
    """Return game folders on disk not yet represented in manifest or catalog."""
    if not os.path.isdir(GAMES_DIR):
        return []
    active_keys   = {re.sub(r"[^a-z0-9]", "", g.lower()) for g in active_ids}
    catalog_keys  = {re.sub(r"[^a-z0-9]", "", g.lower()) for g in catalog_ids}
    result = []
    for name in sorted(os.listdir(GAMES_DIR)):
        folder = os.path.join(GAMES_DIR, name)
        if not os.path.isdir(folder):
            continue
        if name.lower() in shared_folder_names:
            continue
        folder_key = re.sub(r"[^a-z0-9]", "", name.lower())
        if folder_key in active_keys or folder_key in catalog_keys:
            continue
        dlls = [f for f in os.listdir(folder) if f.lower().endswith(".dll")]
        if dlls:
            result.append({"id": name.lower(), "name": name,
                           "folder": name, "source": "disk"})
    return result


def _make_game_entry_from_disk(folder_name):
    """Build a minimal manifest game entry from a games/ sub-folder."""
    folder  = os.path.join(GAMES_DIR, folder_name)
    game_id = folder_name.lower()
    dlls    = sorted(f for f in os.listdir(folder) if f.lower().endswith(".dll"))
    versions = []
    for dll_file in dlls:
        stem     = dll_file[:-4]
        ver_id   = derive_version_id(game_id, stem)
        ecls     = derive_entry_class(folder_name, game_id, stem)
        rel_url  = f"games/{folder_name}/{dll_file}"
        versions.append({"id": ver_id, "entry_class": ecls,
                          "dlls": [{"id": game_id, "assembly_name": game_id, "url": rel_url}]})
    first_dll  = dlls[0] if dlls else f"{game_id}.dll"
    first_stem = first_dll[:-4]
    default_v  = derive_version_id(game_id, first_stem)
    ecls       = derive_entry_class(folder_name, game_id, first_stem)
    return {
        "id": game_id, "name": folder_name,
        "description": f"{folder_name} game.", "icon_color": "#6b7280",
        "version": "1.0.0", "entry_class": ecls,
        "default_version": default_v, "versions": versions,
        "root_prefab": f"{folder_name}Root", "asset_bundle_required": True,
        "dlls": [{"id": game_id, "assembly_name": game_id,
                  "url": f"games/{folder_name}/{first_dll}"}],
        "metadata_dlls": [],
    }


def api_available_view():
    manifest     = load_manifest()
    catalog      = manifest.get("catalog", [])
    active_ids   = [g.get("id") for g in manifest.get("games", [])]
    catalog_ids  = [g.get("id") for g in catalog]
    shared_names = _get_shared_folder_names(manifest)
    disk_new     = _scan_disk_new_games(active_ids, catalog_ids, shared_names)
    available = (
        [{"id": g.get("id"), "name": g.get("name") or g.get("id"), "source": "catalog"}
         for g in catalog]
        + disk_new
    )
    return {"available": available}


def api_add_game(game_id):
    with _LOCK:
        manifest = load_manifest()
        catalog  = manifest.setdefault("catalog", [])
        cat_entry = next((g for g in catalog if g.get("id") == game_id), None)
        if cat_entry:
            catalog.remove(cat_entry)
            manifest.setdefault("games", []).append(cat_entry)
            save_manifest(manifest)
            return {"ok": True, "source": "catalog"}
        result = find_game_folder(game_id)
        if result is None:
            raise ValueError(f"Game folder not found for '{game_id}'")
        _, folder_name = result
        entry = _make_game_entry_from_disk(folder_name)
        manifest.setdefault("games", []).append(entry)
        save_manifest(manifest)
        return {"ok": True, "source": "disk"}


def api_remove_game(game_id):
    with _LOCK:
        manifest = load_manifest()
        games    = manifest.get("games", [])
        game     = next((g for g in games if g.get("id") == game_id), None)
        if not game:
            raise ValueError(f"Game '{game_id}' not in manifest")
        games.remove(game)
        manifest.setdefault("catalog", []).append(game)
        save_manifest(manifest)
        return {"ok": True}


def api_manifest_view():
    manifest = load_manifest()
    if sync_versions_from_disk(manifest):
        save_manifest(manifest)
    out = {
        "manifest_version": manifest.get("manifest_version"),
        "base_url": manifest.get("base_url"),
        "version": manifest.get("version"),
        "games": [],
    }
    for game in manifest.get("games", []):
        versions = get_versions_for_game(game)
        out["games"].append({
            "id": game.get("id"),
            "name": game.get("name"),
            "active_version": active_version_id(game, versions),
            "available_versions": versions,
            "dlls": [
                {
                    "id": d.get("id"),
                    "assembly_name": d.get("assembly_name"),
                    "url": d.get("url"),
                    "is_shared": bool(d.get("is_shared", False)),
                    "depends_on": d.get("depends_on") or "",
                }
                for d in (game.get("dlls") or [])
            ],
        })
    return out


class Handler(BaseHTTPRequestHandler):
    def _send_json(self, payload, status=200):
        blob = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(blob)))
        self.end_headers()
        self.wfile.write(blob)

    def _send_html(self, payload, status=200):
        blob = payload.encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(blob)))
        self.end_headers()
        self.wfile.write(blob)

    def do_GET(self):
        if self.path == "/" or self.path.startswith("/?"):
            self._send_html(HTML)
            return

        if self.path.startswith("/api/manifest"):
            with _LOCK:
                self._send_json(api_manifest_view())
            return

        if self.path.startswith("/api/available"):
            self._send_json(api_available_view())
            return

        if self.path.startswith("/api/shared"):
            with _LOCK:
                manifest = load_manifest()
                shared = {}
                for game in manifest.get("games", []):
                    for d in (game.get("dlls") or []):
                        if d.get("is_shared") and d.get("assembly_name") not in shared:
                            shared[d["assembly_name"]] = {
                                "id": d.get("id"),
                                "assembly_name": d.get("assembly_name"),
                                "url": d.get("url"),
                                "used_by": [],
                            }
                        if d.get("is_shared"):
                            shared[d["assembly_name"]]["used_by"].append(game.get("id"))
                self._send_json({"shared_libs": list(shared.values())})
            return

        self._send_json({"ok": False, "error": "not found"}, status=404)

    def do_POST(self):
        if self.path not in ("/api/set-version", "/api/add-game", "/api/remove-game"):
            self._send_json({"ok": False, "error": "not found"}, status=404)
            return

        if self.path == "/api/add-game":
            try:
                length  = int(self.headers.get("Content-Length", "0"))
                payload = self.rfile.read(length).decode("utf-8") if length > 0 else "{}"
                body    = json.loads(payload)
                game_id = (body.get("game_id") or "").strip()
                if not game_id:
                    self._send_json({"ok": False, "error": "game_id required"}, status=400)
                    return
                self._send_json(api_add_game(game_id))
            except ValueError as ex:
                self._send_json({"ok": False, "error": str(ex)}, status=400)
            except Exception as ex:
                self._send_json({"ok": False, "error": f"server error: {ex}"}, status=500)
            return

        if self.path == "/api/remove-game":
            try:
                length  = int(self.headers.get("Content-Length", "0"))
                payload = self.rfile.read(length).decode("utf-8") if length > 0 else "{}"
                body    = json.loads(payload)
                game_id = (body.get("game_id") or "").strip()
                if not game_id:
                    self._send_json({"ok": False, "error": "game_id required"}, status=400)
                    return
                self._send_json(api_remove_game(game_id))
            except ValueError as ex:
                self._send_json({"ok": False, "error": str(ex)}, status=400)
            except Exception as ex:
                self._send_json({"ok": False, "error": f"server error: {ex}"}, status=500)
            return

        try:
            length = int(self.headers.get("Content-Length", "0"))
            payload = self.rfile.read(length).decode("utf-8") if length > 0 else "{}"
            body = json.loads(payload)
            game_id = (body.get("game_id") or "").strip()
            version_id = (body.get("version") or "").strip()

            if not game_id or not version_id:
                self._send_json({"ok": False, "error": "game_id and version are required"}, status=400)
                return

            with _LOCK:
                manifest = load_manifest()
                sync_versions_from_disk(manifest)  # ensure versions[] is current before switching
                games = manifest.get("games") or []
                game = next((g for g in games if g.get("id") == game_id), None)
                if not game:
                    self._send_json({"ok": False, "error": f"game '{game_id}' not found"}, status=404)
                    return

                apply_version(game, version_id)
                save_manifest(manifest)

                versions = get_versions_for_game(game)
                self._send_json({
                    "ok": True,
                    "game": {
                        "id": game.get("id"),
                        "active_version": active_version_id(game, versions),
                        "available_versions": versions,
                    },
                })
        except ValueError as ex:
            self._send_json({"ok": False, "error": str(ex)}, status=400)
        except Exception as ex:
            self._send_json({"ok": False, "error": f"server error: {ex}"}, status=500)


def main():
    server = ThreadingHTTPServer((ADMIN_HOST, ADMIN_PORT), Handler)
    print(f"[admin] Server management UI: http://{ADMIN_HOST}:{ADMIN_PORT}")
    print(f"[admin] Manifest path: {MANIFEST_PATH}")
    server.serve_forever()


if __name__ == "__main__":
    main()
