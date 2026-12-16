"""[es] Comprueba que la traducción al español está completa.

Falla (código de salida 1) si src/Godhome/languages/es.json:
  - no tiene alguna clave de en.json;
  - tiene algún texto vacío;
  - no usa los mismos marcadores {0}, {1}... que en.json en una clave (string.Format fallaría o perdería datos);
  - no tiene el nombre de algún jefe, zona, estatua o panteón de data/*.json
    (BOSS_<id>, REGION_<id>, STATUE_<id>, PAN_NAME_<id>, PAN_DESC_<id>).

Avisa (sin fallar) de claves de nombres en es.json que ya no corresponden a nada en data/*.json.

Las estatuas se calculan igual que StatueCatalog.Load: cada grupo de "statues" en bosses.json
es una estatua, y cada jefe que no está en ningún grupo tiene la suya (con id "boss_<id>" si choca).

Uso: python -I tools/check_es.py [raíz del repo]
"""
import json
import re
import sys
from pathlib import Path

PLACEHOLDER = re.compile(r"\{(\d+)(?:[,:][^}]*)?\}")
NAME_PREFIXES = ("BOSS_", "REGION_", "STATUE_", "PAN_NAME_", "PAN_DESC_")


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def statue_ids(bosses):
    ids, used, grouped = [], set(), set()
    boss_ids = [b["id"] for b in bosses.get("bosses", []) if isinstance(b, dict) and b.get("id")]
    known = set(boss_ids)
    for row in bosses.get("statues", []):
        sid = str(row.get("id", "")).strip()
        if not sid or sid in used:
            continue
        variants = [v for v in row.get("variants", []) if v in known and v not in grouped]
        if not variants:
            continue
        grouped.update(variants)
        used.add(sid)
        ids.append(sid)
    for bid in boss_ids:
        if bid in grouped:
            continue
        sid = bid if bid not in used else "boss_" + bid
        used.add(sid)
        ids.append(sid)
    return ids


def main():
    root = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent)
    lang = root / "src" / "Godhome" / "languages"
    en = load(lang / "en.json")
    es = load(lang / "es.json")
    bosses = load(root / "data" / "bosses.json")
    pantheons = load(root / "data" / "pantheons.json")

    errors = []

    for key in en:
        if key not in es:
            errors.append(f"falta la clave de en.json: {key}  (en: {en[key]!r})")

    for key, value in es.items():
        if not isinstance(value, str) or not value.strip():
            errors.append(f"texto vacío o no válido: {key}")

    for key in en:
        if key in es and isinstance(en[key], str) and isinstance(es[key], str):
            want = sorted(set(PLACEHOLDER.findall(en[key])))
            got = sorted(set(PLACEHOLDER.findall(es[key])))
            if want != got:
                errors.append(f"marcadores distintos en {key}: en.json {want}, es.json {got}")

    expected = []
    boss_ids = [b["id"] for b in bosses.get("bosses", []) if isinstance(b, dict) and b.get("id")]
    for bid in boss_ids:
        expected += [("BOSS_" + bid, "jefe"), ("REGION_" + bid, "zona del jefe")]
    for sid in statue_ids(bosses):
        expected.append(("STATUE_" + sid, "estatua"))
    for p in pantheons.get("pantheons", []):
        pid = str(p.get("id", "")).strip()
        if pid:
            expected += [("PAN_NAME_" + pid, "nombre de panteón"), ("PAN_DESC_" + pid, "descripción de panteón")]

    for key, what in expected:
        if key not in es:
            errors.append(f"falta {what}: {key}")

    # Claves de nombres que no corresponden a nada. Las STATUE_ de versiones agrupadas se toleran
    # (son nombres de jefe que se pueden usar como estatua si el grupo cambia).
    valid = {k for k, _ in expected} | {"STATUE_" + b for b in boss_ids}
    stale = sorted(k for k in es if k.startswith(NAME_PREFIXES) and k not in valid)

    names = sum(1 for k, _ in expected)
    print(f"en.json: {len(en)} claves · data/*.json: {len(boss_ids)} jefes, "
          f"{len(statue_ids(bosses))} estatuas, {len(pantheons.get('pantheons', []))} panteones ({names} nombres)")
    for key in stale:
        print(f"aviso: {key} está en es.json pero ya no aparece en data/*.json")
    if errors:
        print(f"\n{len(errors)} problema(s) en es.json:")
        for e in errors:
            print("  - " + e)
        return 1
    print("es.json está completo.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
