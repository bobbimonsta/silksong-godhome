"""[es] Imprime las novedades de una versión para el texto de la Release.

Usa la sección «## <versión>» de CHANGELOG.es.md. Si aún no está traducida, usa la del CHANGELOG.md original
(inglés y chino) con un aviso. Sin sección en ninguno, no imprime nada.

Uso: python -I tools/release_notes.py <versión> [raíz del repo]
     python -I tools/release_notes.py --check <versión> [raíz]   (código 1 si falta la sección en español)
"""
import re
import sys
from pathlib import Path


def section(path: Path, version: str) -> str | None:
    if not path.exists():
        return None
    text = path.read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    m = re.search(rf"^## {re.escape(version)}\b[^\n]*\n(.*?)(?=^## |\Z)", text, re.S | re.M)
    return m.group(1).strip() if m else None


def main() -> int:
    args = sys.argv[1:]
    check = bool(args) and args[0] == "--check"
    if check:
        args = args[1:]
    if not args:
        print(__doc__, file=sys.stderr)
        return 2
    version = args[0]
    root = Path(args[1]) if len(args) > 1 else Path(__file__).resolve().parent.parent
    es = section(root / "CHANGELOG.es.md", version)
    if check:
        return 0 if es else 1
    sys.stdout.reconfigure(encoding="utf-8")
    if es:
        print(es)
    else:
        orig = section(root / "CHANGELOG.md", version)
        if orig:
            print("_Aún sin traducir: novedades del mod original._\n\n" + orig)
    return 0


if __name__ == "__main__":
    sys.exit(main())
