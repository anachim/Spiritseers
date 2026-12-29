"""Mechanical checks of the wiki. Run from anywhere; exit code 1 if there is a problem."""
import pathlib
import re
import sys

sys.stdout.reconfigure(encoding="utf-8")
ROOT = pathlib.Path(__file__).resolve().parents[3]
DOCS = ROOT / "docs"
LONGEST = 120
NO_SEE_ALSO = {"index.md", "log.md", "wiki.md"}
problems = []


def read(path):
    return path.read_text(encoding="utf-8")


def without_code(text):
    return re.sub(r"```.*?```|`[^`\n]*`", "", text, flags=re.S)


def anchors(path):
    found = set()
    for title in re.findall(r"^#+ (.+)$", read(path), flags=re.M):
        slug = re.sub(r"[^\w\- ]", "", title.lower()).strip().replace(" ", "-")
        found.add(slug)
    return found


pages = sorted(DOCS.rglob("*.md"))
others = [ROOT / name for name in ("CLAUDE.md", "CONTRIBUTING.md", "README.md")]
others += sorted((ROOT / ".claude").rglob("*.md"))

links = 0
for file in pages + others:
    name = file.relative_to(ROOT).as_posix()
    for target in re.findall(r"\]\(([^)\s]+)\)", without_code(read(file))):
        if re.match(r"[a-z]+:", target):
            continue
        links += 1
        path, _, anchor = target.partition("#")
        goal = (file.parent / path) if path else file
        if not goal.exists():
            problems.append(f"{name}: broken link {target}")
        elif anchor and goal.suffix == ".md" and anchor not in anchors(goal):
            problems.append(f"{name}: no such heading {target}")

index = read(DOCS / "index.md")
for page in pages:
    name = page.relative_to(DOCS).as_posix()
    text = read(page)
    lines = text.rstrip().split("\n")
    if name != "index.md" and f"({name})" not in index:
        problems.append(f"{name}: not in index.md")
    if not lines[0].startswith("# ") or len(lines) < 3 or not lines[2].strip() or lines[2].startswith("#"):
        problems.append(f"{name}: must start with a title and a sentence")
    if name not in NO_SEE_ALSO and "**See also:**" not in "\n".join(lines[-3:]):
        problems.append(f"{name}: must end with See also")
    if len(lines) > LONGEST and name != "log.md":
        problems.append(f"{name}: {len(lines)} lines, consider splitting it")

last = ""
for heading in re.findall(r"^## .*$", read(DOCS / "log.md"), flags=re.M):
    match = re.fullmatch(r"## \[(\d{4}-\d{2}-\d{2})\] (decision|stage|check) \| .+", heading)
    if not match:
        problems.append(f"log.md: wrong format: {heading}")
    elif match[1] < last:
        problems.append(f"log.md: out of order: {heading}")
    else:
        last = match[1]

print("\n".join(problems))
print(f"{len(pages)} pages, {links} local links, {len(problems)} problems")
sys.exit(1 if problems else 0)
