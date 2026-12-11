"""
Font Awesome Free 메타데이터(icons.json)에서 아이콘 이름표(fa-icons.txt)를 만든다.

사용: python tools/gen-fa-icons.py <압축 푼 fontawesome-free-*-desktop 폴더> <출력 fa-icons.txt>

출력 형식(한 줄에 아이콘 하나, 탭 구분):
    이름<TAB>유니코드(16진수)<TAB>스타일(s=solid, r=regular, b=brands)<TAB>별칭(쉼표 구분, 없으면 빈칸)
첫 줄은 '#' 으로 시작하는 버전 주석.
"""
import json
import os
import sys

STYLE_CODE = {"solid": "s", "regular": "r", "brands": "b"}


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    root, out_path = sys.argv[1], sys.argv[2]

    with open(os.path.join(root, "metadata", "icons.json"), encoding="utf-8") as f:
        icons = json.load(f)

    lines = [f"# Font Awesome Free — {os.path.basename(os.path.normpath(root))} — {len(icons)} icons"]
    for name in sorted(icons):
        info = icons[name]
        styles = "".join(STYLE_CODE[s] for s in ("solid", "regular", "brands") if s in info.get("free", []))
        if not styles:
            continue
        aliases = ",".join((info.get("aliases") or {}).get("names", []))
        lines.append(f"{name}\t{info['unicode']}\t{styles}\t{aliases}")

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(f"{out_path}: {len(lines) - 1} icons")


if __name__ == "__main__":
    main()
