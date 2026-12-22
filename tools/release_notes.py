"""[es] Imprime las novedades de una versión para el texto de la Release.

Usa la sección «## <versión>» de CHANGELOG.es.md. Si aún no está traducida, usa la del CHANGELOG.md original
(inglés y chino) con un aviso. Sin sección en ninguno, no imprime nada.

Con --since <versión anterior> incluye también las versiones intermedias que no tuvieron Release propia
(por ejemplo, si el original saca 0.25.0 y 0.25.1 seguidas), cada una con su título «### x.y.z».

Uso: python -I tools/release_notes.py [--since <anterior>] <versión> [raíz del repo]
     python -I tools/release_notes.py --check [--since <anterior>] <versión> [raíz]   (código 1 si falta alguna sección en español)
"""
import re
import sys
from pathlib import Path


def parse(v: str) -> tuple[int, ...]:
    return tuple(int(x) for x in re.findall(r"\d+", v)[:3])


def sections(path: Path) -> dict[str, str]:
    if not path.exists():
        return {}
    text = path.read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    out = {}
    for m in re.finditer(r"^## (\d+\.\d+\.\d+)\b[^\n]*\n(.*?)(?=^## |\Z)", text, re.S | re.M):
        out.setdefault(m.group(1), m.group(2).strip())
    return out


def main() -> int:
    args = sys.argv[1:]
    check = "--check" in args
    if check:
        args.remove("--check")
    since = None
    if "--since" in args:
        i = args.index("--since")
        since = args[i + 1] if i + 1 < len(args) else None
        del args[i:i + 2]
    if not args:
        print(__doc__, file=sys.stderr)
        return 2
    version = args[0]
    root = Path(args[1]) if len(args) > 1 else Path(__file__).resolve().parent.parent
    es = sections(root / "CHANGELOG.es.md")
    orig = sections(root / "CHANGELOG.md")

    versions = [version]
    if since and parse(since) < parse(version):
        lo, hi = parse(since), parse(version)
        versions = sorted({v for v in list(es) + list(orig) if lo < parse(v) <= hi} | {version},
                          key=parse, reverse=True)

    if check:
        return 0 if all(v in es for v in versions) else 1

    sys.stdout.reconfigure(encoding="utf-8")
    parts = []
    for v in versions:
        if v in es:
            body = es[v]
        elif v in orig:
            body = "_Aún sin traducir: novedades del mod original._\n\n" + orig[v]
        else:
            continue
        parts.append(f"### {v}\n\n{body}" if len(versions) > 1 else body)
    print("\n\n".join(parts))
    return 0


if __name__ == "__main__":
    sys.exit(main())
