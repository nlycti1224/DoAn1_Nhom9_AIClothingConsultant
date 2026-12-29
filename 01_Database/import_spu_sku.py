import argparse
import csv
import os
from datetime import datetime
from pathlib import Path
import pyodbc

# Cấu hình kết nối qua biến môi trường (KHÔNG hardcode mật khẩu sa lên Git)
DEFAULT_CONN_STR = os.getenv(
    "SQL_SERVER_CONN_STR",
    "DRIVER={ODBC Driver 17 for SQL Server};"
    "SERVER=localhost;"
    "DATABASE=ClothingDB;"
    "Trusted_Connection=yes;"
)

SPU_COLS = [
    "ProductId", "Name", "Category", "Gender", "BasePrice",
    "FitType", "SuitableBody", "Style", "Occasion",
    "Description", "ImageUrl", "SourceUrl", "UpdatedAt"
]

SKU_COLS = ["SKU", "ProductId", "Color", "Size", "Price", "Stock"]


def parse_decimal(val: str) -> float:
    cleaned = (val or "0").strip().replace(",", "").replace("₫", "")
    return float(cleaned) if cleaned else 0.0


def parse_int(val: str) -> int:
    cleaned = (val or "0").strip().replace(",", "")
    return int(float(cleaned)) if cleaned else 0


def parse_datetime(val: str):
    v = (val or "").strip()
    if not v:
        return datetime.utcnow()
    for fmt in ("%Y-%m-%d %H:%M:%S", "%Y-%m-%dT%H:%M:%S", "%Y-%m-%d"):
        try:
            return datetime.strptime(v[:19], fmt)
        except ValueError:
            continue
    return datetime.utcnow()


def read_csv_utf8(path: Path, required_cols: list[str]) -> list[dict]:
    with path.open("r", encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f)
        missing = [c for c in required_cols if c not in (reader.fieldnames or [])]
        if missing:
            raise ValueError(f"File {path} thiếu cột bắt buộc: {missing}")
        return list(reader)


def import_data(spu_path: Path, sku_path: Path, conn_str: str, mode: str) -> None:
    spu_rows = read_csv_utf8(spu_path, SPU_COLS)
    sku_rows = read_csv_utf8(sku_path, SKU_COLS)

    with pyodbc.connect(conn_str, autocommit=False) as conn:
        cur = conn.cursor()
        try:
            if mode == "truncate":
                cur.execute("DELETE FROM dbo.ProductVariants;")
                cur.execute("DELETE FROM dbo.Products;")

            # Upsert Products (SPU) bằng MERGE parameterized
            spu_sql = """
                MERGE dbo.Products AS target
                USING (SELECT ? AS ProductId) AS src
                    ON target.ProductId = src.ProductId
                WHEN MATCHED THEN UPDATE SET
                    Name = ?, Category = ?, Gender = ?, BasePrice = ?,
                    FitType = ?, SuitableBody = ?, Style = ?, Occasion = ?,
                    Description = ?, ImageUrl = ?, SourceUrl = ?, UpdatedAt = ?
                WHEN NOT MATCHED THEN INSERT (
                    ProductId, Name, Category, Gender, BasePrice,
                    FitType, SuitableBody, Style, Occasion,
                    Description, ImageUrl, SourceUrl, UpdatedAt
                ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);
            """
            valid_product_ids = set()
            for r in spu_rows:
                pid = (r["ProductId"] or "").strip()
                if not pid:
                    continue
                valid_product_ids.add(pid)
                base_price = parse_decimal(r["BasePrice"])
                updated_at = parse_datetime(r["UpdatedAt"])
                vals_update = (
                    r["Name"].strip(), r["Category"].strip(), r["Gender"].strip(), base_price,
                    r["FitType"].strip() or None, r["SuitableBody"].strip() or None,
                    r["Style"].strip() or None, r["Occasion"].strip() or None,
                    r["Description"].strip() or None, r["ImageUrl"].strip() or None,
                    r["SourceUrl"].strip() or None, updated_at
                )
                cur.execute(spu_sql, (pid, *vals_update, pid, *vals_update))

            # Upsert ProductVariants (SKU) — kiểm tra FK trước khi nạp
            sku_sql = """
                MERGE dbo.ProductVariants AS target
                USING (SELECT ? AS SKU) AS src
                    ON target.SKU = src.SKU
                WHEN MATCHED THEN UPDATE SET
                    ProductId = ?, Color = ?, Size = ?, Price = ?, Stock = ?
                WHEN NOT MATCHED THEN INSERT (
                    SKU, ProductId, Color, Size, Price, Stock
                ) VALUES (?, ?, ?, ?, ?, ?);
            """
            skipped_fk = 0
            for r in sku_rows:
                sku = (r["SKU"] or "").strip()
                pid = (r["ProductId"] or "").strip()
                if not sku or not pid:
                    continue
                if pid not in valid_product_ids:
                    skipped_fk += 1
                    print(f"[CẢNH BÁO FK] Bỏ qua SKU={sku} vì ProductId={pid} không tồn tại trong Products.")
                    continue
                price = parse_decimal(r["Price"])
                stock = parse_int(r["Stock"])
                vals_update = (pid, r["Color"].strip(), r["Size"].strip(), price, stock)
                cur.execute(sku_sql, (sku, *vals_update, sku, *vals_update))

            conn.commit()
            print(f"[OK] Đã import {len(valid_product_ids)} SPU và {len(sku_rows) - skipped_fk} SKU (bỏ qua lỗi FK: {skipped_fk}).")
        except Exception:
            conn.rollback()
            raise


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Import CSV SPU-SKU vào SQL Server (UTF-8, Parameterized).")
    parser.add_argument("--spu", default="02_Data/clean/products_spu.csv")
    parser.add_argument("--sku", default="02_Data/clean/product_variants_sku.csv")
    parser.add_argument("--mode", choices=["upsert", "truncate"], default="upsert")
    parser.add_argument("--conn", default=DEFAULT_CONN_STR)
    args = parser.parse_args()

    import_data(Path(args.spu), Path(args.sku), args.conn, args.mode)