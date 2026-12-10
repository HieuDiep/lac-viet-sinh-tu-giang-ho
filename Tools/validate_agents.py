"""Validate .claude/agents/*.md: frontmatter + required sections. Exit 1 on failure."""
import pathlib, re, sys
root = pathlib.Path(__file__).resolve().parent.parent
expected = ["director","architect","gameplay","combat","world","character","bot","mobile-ui","network","qa","optimization","reviewer"]
sections = ["## Vai trò","## Đọc trước khi làm","## Phạm vi công việc","## Công cụ được phép","## Tiêu chuẩn hoàn thành","## Tránh xung đột với agent khác","## Quy trình báo cáo"]
docs = ["CLAUDE.md","AGENTS.md","README.md"] + [f"Docs/{d}.md" for d in "GAME_DESIGN ARCHITECTURE ROADMAP TASKS BUGS PROGRESS ART_STYLE DECISIONS TEST_PLAN ASSET_REGISTER".split()]
errors = []
for name in expected:
    p = root/".claude"/"agents"/f"{name}.md"
    if not p.exists(): errors.append(f"missing {p}"); continue
    t = p.read_text(encoding="utf-8")
    m = re.match(r"^---\n(.*?)\n---\n", t, re.S)
    if not m: errors.append(f"{name}: no frontmatter"); continue
    fm = dict(l.split(":",1) for l in m.group(1).splitlines() if ":" in l)
    if fm.get("name","").strip() != name: errors.append(f"{name}: name mismatch")
    for k in ("description","tools"):
        if not fm.get(k,"").strip(): errors.append(f"{name}: empty {k}")
    for s in sections:
        if s not in t: errors.append(f"{name}: missing section {s}")
for d in docs:
    if not (root/d).exists(): errors.append(f"missing {d}")
print(f"agents checked: {len(expected)}, docs checked: {len(docs)}")
if errors:
    print("FAIL"); print("\n".join(errors)); sys.exit(1)
print("PASS")
