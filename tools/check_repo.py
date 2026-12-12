"""Checks the repository: no game files, working links in the docs, and valid Python.

usage: python tools/check_repo.py
"""
import ast
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GAME_FILES = {".apk", ".apks", ".xapk", ".obb", ".idsig", ".dll", ".so", ".dat", ".bundle", ".keystore", ".jks"}
LINK = re.compile(r"\]\(([^)\s]+)\)|(?:src|href)=\"([^\"]+)\"")


def anchors(path):
    """Heading anchors the way GitHub writes them."""
    found = set()
    for line in path.read_text(encoding="utf-8").splitlines():
        m = re.match(r"#{1,6}\s+(.*)", line)
        if m:
            text = re.sub(r"[^\w\- ]", "", m.group(1).strip().lower())
            found.add(text.replace(" ", "-"))
    return found


def main():
    names = subprocess.run(["git", "ls-files", "-co", "--exclude-standard"], cwd=ROOT, check=True,
                           capture_output=True, text=True).stdout.splitlines()
    files = [ROOT / n for n in names if (ROOT / n).is_file()]
    errors = []
    for f in files:
        name = f.relative_to(ROOT).as_posix()
        if f.suffix.lower() in GAME_FILES:
            errors.append(f"{name}: game or key files must not be committed")
        elif f.suffix == ".py":
            try:
                ast.parse(f.read_text(encoding="utf-8"), name)
            except SyntaxError as e:
                errors.append(f"{name}:{e.lineno}: {e.msg}")
        elif f.suffix == ".md":
            for m in LINK.finditer(f.read_text(encoding="utf-8")):
                link = m.group(1) or m.group(2)
                if re.match(r"[a-z]+:", link):
                    continue
                path, _, anchor = link.partition("#")
                target = (f.parent / path).resolve() if path else f
                if not target.exists():
                    errors.append(f"{name}: broken link {link}")
                elif anchor and target.suffix == ".md" and anchor not in anchors(target):
                    errors.append(f"{name}: missing section {link}")
    print("\n".join(errors) if errors else f"{len(files)} files checked, no problems")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
