#!/usr/bin/env python3
"""Audit all real Canifa product image URLs in 02_Data/products_canifa_sample.csv."""

import concurrent.futures
import csv
import os
import sys
import urllib.request
from collections import Counter


def check_row(row: dict) -> tuple[str, str, str, str, int | str, str]:
    pid = (row.get("Id") or "").strip()
    gender = (row.get("Gender") or "Unisex").strip()
    category = (row.get("Category") or "").strip()
    url = (row.get("ImageUrl") or "").strip()
    if not url:
        return (pid, gender, category, url, "EMPTY", "")
    try:
        req = urllib.request.Request(url, method="HEAD", headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req, timeout=10) as resp:
            ctype = resp.headers.get("Content-Type", "")
            return (pid, gender, category, url, resp.status, ctype)
    except Exception as exc:
        return (pid, gender, category, url, f"ERR: {exc}", "")


def main() -> int:
    repo_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    csv_path = os.path.join(repo_root, "02_Data", "products_canifa_sample.csv")
    with open(csv_path, encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))

    with concurrent.futures.ThreadPoolExecutor(max_workers=20) as ex:
        results = list(ex.map(check_row, rows))

    ok = [r for r in results if r[4] == 200 and r[5].lower().startswith("image/")]
    broken = [r for r in results if r not in ok]

    gender_counts = Counter(r[1] for r in ok)
    cat_counts = Counter(r[2] for r in ok)

    print(f"Total Canifa products checked: {len(results)}")
    print(f"Valid images (HTTP 200 & image/*): {len(ok)}")
    print(f"Broken images: {len(broken)}")
    print("By Gender:", dict(gender_counts))
    print("By Category:", dict(cat_counts))

    if broken:
        for b in broken[:20]:
            print("BROKEN:", b)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
