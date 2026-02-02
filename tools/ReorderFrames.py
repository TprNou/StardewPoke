import argparse
import os
from pathlib import Path
from PIL import Image

def process_image(src_path, out_path, overwrite):
    img = Image.open(src_path)
    w, h = img.size
    row_h = h // 4
    if h % 4 != 0 or row_h <= 0:
        return False
    if img.mode not in ("RGBA", "RGB"):
        img = img.convert("RGBA")
    dest = Image.new(img.mode, (w, h))
    rows = [
        img.crop((0, 0, w, row_h)),
        img.crop((0, row_h, w, row_h * 2)),
        img.crop((0, row_h * 2, w, row_h * 3)),
        img.crop((0, row_h * 3, w, h)),
    ]
    order = [0, 2, 3, 1]
    for i, idx in enumerate(order):
        dest.paste(rows[idx], (0, i * row_h))
    out_dir = Path(out_path).parent
    out_dir.mkdir(parents=True, exist_ok=True)
    dest.save(out_path, format="PNG")
    return True

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-dir", required=True)
    parser.add_argument("--dest-dir", default=None)
    parser.add_argument("--overwrite", action="store_true")
    args = parser.parse_args()
    source_dir = Path(args.source_dir)
    if not source_dir.exists() or not source_dir.is_dir():
        raise SystemExit(f"SourceDir not found: {source_dir}")
    dest_dir = Path(args.dest_dir) if args.dest_dir else (source_dir if args.overwrite else source_dir / "_reordered")
    dest_dir.mkdir(parents=True, exist_ok=True)
    count_total = 0
    count_done = 0
    for root, _, files in os.walk(source_dir):
        for name in files:
            if name.lower().endswith(".png"):
                count_total += 1
                src_path = Path(root) / name
                rel = src_path.parent.relative_to(source_dir)
                if args.overwrite:
                    out_path = src_path
                else:
                    out_path = dest_dir / rel / name
                ok = process_image(src_path, out_path, args.overwrite)
                if ok:
                    count_done += 1
    print(f"Processed {count_done}/{count_total} PNGs into: {dest_dir}")

if __name__ == "__main__":
    main()
