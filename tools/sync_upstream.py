#!/usr/bin/env python3
"""Comprueba el repo original (upstream) y prepara la sincronización del fork.

Uso (desde la raíz del repo):
    python tools/sync_upstream.py            # solo informa
    python tools/sync_upstream.py --merge    # además crea una rama local sync/upstream-<sha> con el merge
    python tools/sync_upstream.py --report informe.md   # guarda el informe en Markdown

Nunca hace push. Código de salida: 1 si hay textos que traducir o revisar, 0 si no.
El workflow .github/workflows/sync-upstream.yml lo usa para actualizar main en cuanto upstream cambia. Qué revisa:
  1. Cuántos commits va el fork por detrás/delante de upstream/main y qué etiquetas nuevas hay.
  2. Textos que faltan en es.json: claves de en.json, y BOSS_/REGION_/STATUE_/PAN_NAME_/PAN_DESC_
     de los jefes, estatuas y panteones de data/*.json.
  3. Textos en inglés que upstream ha cambiado desde el último merge (la traducción puede estar vieja).
  4. Jefes/panteones de data/*.json sin campo "es" en name/variant/region/desc.
  5. READMEs que upstream ha cambiado (para actualizar README.es.md).
  6. Notas de la versión nueva que faltan en CHANGELOG.es.md.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

UPSTREAM_URL = "https://github.com/passionsugar/silksong-godhome"
UPSTREAM_BRANCH = "main"
LANG = "src/Godhome/languages"
BOSSES = "data/bosses.json"
PANTHEONS = "data/pantheons.json"


def git(*args: str, check: bool = True) -> str:
    r = subprocess.run(["git", *args], capture_output=True, text=True, encoding="utf-8")
    if check and r.returncode != 0:
        raise SystemExit(f"git {' '.join(args)} falló:\n{r.stderr.strip()}")
    return r.stdout.strip()


def load_json(rev: str | None, path: str) -> dict:
    """Lee un JSON del árbol de trabajo (rev=None) o de un commit."""
    if rev is None:
        try:
            with open(path, encoding="utf-8-sig") as f:
                return json.load(f)
        except FileNotFoundError:
            return {}
    text = git("show", f"{rev}:{path}", check=False)
    if not text:
        return {}
    return json.loads(text.lstrip("﻿"))


def required_es_keys(bosses: dict, pantheons: dict) -> dict[str, str]:
    """Claves que es.json debe tener para los datos, con el texto inglés de referencia."""
    need: dict[str, str] = {}
    for b in bosses.get("bosses", []):
        bid = b["id"]
        need["BOSS_" + bid] = b.get("name", {}).get("en", "")
        need["REGION_" + bid] = (b.get("region") or {}).get("en", "")
    # Igual que StatueCatalog.Load: los grupos de "statues" y una estatua propia por cada jefe sin grupo.
    by_id = {b["id"]: b for b in bosses.get("bosses", [])}
    grouped: set[str] = set()
    for s in bosses.get("statues", []):
        variants = [v for v in s.get("variants", []) if v in by_id and v not in grouped]
        if not variants:
            continue
        grouped.update(variants)
        need["STATUE_" + s["id"]] = by_id[variants[0]].get("name", {}).get("en", "")
    for bid, b in by_id.items():
        if bid not in grouped:
            sid = bid if "STATUE_" + bid not in need else "boss_" + bid
            need["STATUE_" + sid] = b.get("name", {}).get("en", "")
    for p in pantheons.get("pantheons", []):
        need["PAN_NAME_" + p["id"]] = p.get("name", {}).get("en", "")
        need["PAN_DESC_" + p["id"]] = p.get("desc", {}).get("en", "")
    return need


def data_en_texts(bosses: dict, pantheons: dict) -> dict[str, str]:
    """Textos ingleses de data/*.json, por clave equivalente, para detectar cambios."""
    out: dict[str, str] = {}
    for b in bosses.get("bosses", []):
        for field in ("name", "variant", "region"):
            v = b.get(field) or {}
            if isinstance(v, dict) and v.get("en"):
                out[f"{b['id']}.{field}"] = v["en"]
    for p in pantheons.get("pantheons", []):
        for field in ("name", "desc"):
            v = p.get(field) or {}
            if v.get("en"):
                out[f"{p['id']}.{field}"] = v["en"]
    return out


def missing_es_fields(bosses: dict, pantheons: dict) -> list[str]:
    out = []
    for b in bosses.get("bosses", []):
        for field in ("name", "variant", "region"):
            v = b.get(field)
            if isinstance(v, dict) and v.get("en") and not v.get("es"):
                out.append(f"{b['id']}.{field}: {v['en']}")
    for p in pantheons.get("pantheons", []):
        for field in ("name", "desc"):
            v = p.get(field)
            if isinstance(v, dict) and v.get("en") and not v.get("es"):
                out.append(f"{p['id']}.{field}: {v['en']}")
    return out


def changed(old: dict[str, str], new: dict[str, str]) -> list[tuple[str, str, str]]:
    return [(k, old[k], new[k]) for k in new if k in old and old[k] != new[k]]


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--merge", action="store_true", help="crear rama local sync/upstream-<sha> con el merge")
    ap.add_argument("--report", help="guardar el informe en este fichero Markdown")
    args = ap.parse_args()

    git("fetch", "--quiet", "--tags", UPSTREAM_URL, UPSTREAM_BRANCH)
    up = git("rev-parse", "FETCH_HEAD")
    up_short = up[:7]
    base = git("merge-base", "HEAD", up)
    ahead, behind = git("rev-list", "--left-right", "--count", f"HEAD...{up}").split()
    lines: list[str] = []
    w = lines.append

    w(f"# Sincronización con upstream ({up_short})\n")
    w(f"- Upstream: {UPSTREAM_URL} ({UPSTREAM_BRANCH})")
    w(f"- Fork: {behind} commits por detrás, {ahead} por delante")
    new_tags = git("tag", "--merged", up, "--no-merged", "HEAD", "--sort=-creatordate").split()
    w(f"- Versiones nuevas: {', '.join(new_tags) if new_tags else 'ninguna'}")

    if behind != "0":
        w("\n## Commits nuevos en upstream\n")
        for line in git("log", "--oneline", "--no-merges", f"HEAD..{up}").splitlines():
            w(f"- {line}")
        w("\n## Ficheros que cambian\n")
        w("```\n" + git("diff", "--stat", base, up) + "\n```")

    merged_ok = None
    if args.merge and behind != "0":
        branch = f"sync/upstream-{up_short}"
        git("checkout", "-B", branch)
        r = subprocess.run(["git", "merge", "--no-edit", "-m", f"Merge upstream/main ({up_short})", up],
                           capture_output=True, text=True)
        merged_ok = r.returncode == 0
        w(f"\n## Merge\n\n- Rama local: `{branch}` (sin push)")
        if merged_ok:
            w("- Merge limpio.")
        else:
            conflicts = git("diff", "--name-only", "--diff-filter=U", check=False)
            w("- **Conflictos** (resolver a mano y hacer commit):")
            for c in conflicts.splitlines():
                w(f"  - {c}")

    # Qué versión de los textos revisar: el árbol de trabajo tras un merge limpio; si no, upstream.
    rev = None if merged_ok or behind == "0" else up
    en = load_json(rev, f"{LANG}/en.json")
    es = load_json(None, f"{LANG}/es.json")  # es.json solo existe en el fork
    bosses = load_json(rev, BOSSES)
    pans = load_json(rev, PANTHEONS)

    need = {k: v for k, v in en.items()}
    need.update(required_es_keys(bosses, pans))
    missing = [(k, v) for k, v in need.items() if k not in es]
    extra = [k for k in es if k not in need]

    w("\n## Textos por traducir en es.json\n")
    if missing:
        w("| Clave | Inglés |\n|---|---|")
        for k, v in missing:
            w(f"| `{k}` | {v.replace('|', '/')} |")
    else:
        w("Ninguno: es.json tiene todas las claves.")

    old_en = load_json(base, f"{LANG}/en.json")
    new_en = load_json(up, f"{LANG}/en.json")
    ch = changed(old_en, new_en)
    ch += changed(data_en_texts(load_json(base, BOSSES), load_json(base, PANTHEONS)),
                  data_en_texts(load_json(up, BOSSES), load_json(up, PANTHEONS)))
    w("\n## Textos ingleses cambiados por upstream (revisar la traducción)\n")
    if ch:
        for k, a, b in ch:
            w(f"- `{k}`: «{a}» → «{b}»")
    else:
        w("Ninguno.")

    mf = missing_es_fields(bosses, pans)
    w("\n## Campos \"es\" que faltan en data/*.json\n")
    w("\n".join(f"- {m}" for m in mf) if mf else "Ninguno.")

    docs = {"README.md": "README.es.md", "README.en.md": "README.es.md",
            "src/Godhome/thunderstore/README.md": "README.es.md (y la página de Thunderstore)"}
    touched = set(git("diff", "--name-only", base, up).splitlines()) if behind != "0" else set()
    stale = sorted({f"{k} → revisar {v}" for k, v in docs.items() if k in touched})
    if stale:
        w("\n## Documentación cambiada en upstream\n")
        w("\n".join(f"- {d}" for d in stale))

    # Notas de la versión: la Release en español copia la sección de CHANGELOG.es.md.
    cl = (Path("CHANGELOG.md").read_text(encoding="utf-8-sig") if rev is None
          else git("show", f"{up}:CHANGELOG.md", check=False))
    vm = re.search(r"^## (\d+\.\d+\.\d+)", cl, re.M)
    notes = []
    if vm:
        es_cl = Path("CHANGELOG.es.md")
        es_text = es_cl.read_text(encoding="utf-8-sig") if es_cl.exists() else ""
        if not re.search(rf"^## {re.escape(vm.group(1))}\b", es_text, re.M):
            notes = [vm.group(1)]
    w("\n## Notas de versión por traducir (CHANGELOG.es.md)\n")
    w(f"- Falta la sección `## {notes[0]}`: tradúcela de CHANGELOG.md." if notes else "Ninguna.")

    if extra:
        w("\n## Claves de es.json que ya no se usan\n")
        w("\n".join(f"- `{k}`" for k in extra))

    report = "\n".join(lines) + "\n"
    if args.report:
        with open(args.report, "w", encoding="utf-8") as f:
            f.write(report)
    sys.stdout.reconfigure(encoding="utf-8")
    print(report)
    # 0: no hay nada que traducir ni revisar. 1: hay textos que traducir o revisar (ver el informe).
    return 1 if (missing or mf or ch or stale or notes) else 0


if __name__ == "__main__":
    raise SystemExit(main())
