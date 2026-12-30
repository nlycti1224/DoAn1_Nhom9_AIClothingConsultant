"""
Sinh đủ 4 biểu đồ thực nghiệm Tuần 9 (PNG 300 DPI, nhãn tiếng Việt sạch):
  1. chart1_tokens_stacked.png   — Cột chồng trung bình Input vs Output token qua v0 -> v5
  2. chart2_latency.png          — Cột thời gian truy xuất (t_ret) và tổng phản hồi (t_total)
  3. chart3_accuracy_context.png — Đường điểm chính xác & giữ ngữ cảnh + ngưỡng best - 5 (khi có score/ctx)
  4. chart4_heatmap_30q.png      — Heatmap 30 câu hỏi × 6 phiên bản (khi có score)
"""

import argparse
import os
import sys
import numpy as np
import pandas as pd
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.colors import ListedColormap

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_INPUT = os.path.join(REPO_ROOT, "04_Benchmark", "log.csv")
DEFAULT_OUTDIR = os.path.join(REPO_ROOT, "04_Benchmark", "charts")

VERSIONS = ["v0", "v1", "v2", "v3", "v4", "v5"]

# Clean editorial palette aligned with ngoc-ly-design
BG = "#FFFFFF"
INK = "#1E293B"
MUTED = "#64748B"
GRID = "#E2E8F0"
C_INPUT = "#1F4E79"   # Indigo ink
C_OUTPUT = "#C45B7A"  # Muted rose
C_RET = "#3B8276"     # Sage teal
C_TOT = "#334155"     # Slate dark
C_ACC = "#1F4E79"
C_CTX = "#B45309"


def configure_style() -> None:
    plt.rcParams["font.family"] = ["Segoe UI", "DejaVu Sans", "Arial"]
    plt.rcParams["axes.unicode_minus"] = False
    plt.rcParams["axes.edgecolor"] = GRID
    plt.rcParams["axes.linewidth"] = 0.8
    plt.rcParams["figure.facecolor"] = BG
    plt.rcParams["axes.facecolor"] = BG


def plot_tokens_stacked(df: pd.DataFrame, out_path: str) -> None:
    grp = df.groupby("version")[["tin", "tout"]].mean().reindex(VERSIONS).dropna()
    x = np.arange(len(grp.index))
    fig, ax = plt.subplots(figsize=(8.6, 4.9))
    b1 = ax.bar(x, grp["tin"], width=0.56, color=C_INPUT, label="Token đầu vào (tin)", zorder=3)
    b2 = ax.bar(x, grp["tout"], width=0.56, bottom=grp["tin"], color=C_OUTPUT, label="Token đầu ra (tout)", zorder=3)

    for i, (tin, tout) in enumerate(zip(grp["tin"], grp["tout"])):
        total = tin + tout
        ax.text(i, tin / 2, f"{tin:.0f}", ha="center", va="center", color="white", fontsize=9.5, fontweight="bold")
        if tout >= total * 0.08:
            ax.text(i, tin + tout / 2, f"{tout:.0f}", ha="center", va="center", color="white", fontsize=8.5, fontweight="bold")
        ax.text(i, total + max(grp.sum(axis=1)) * 0.02, f"Tổng: {total:.0f}", ha="center", va="bottom", color=INK, fontsize=9, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels(grp.index, fontsize=11, fontweight="bold", color=INK)
    ax.set_ylabel("Số token trung bình / lượt", fontsize=10.5, color=INK)
    ax.set_title("Biểu đồ 1: Token đầu vào & đầu ra trung bình qua các phiên bản (v0 → v5)", fontsize=12.5, fontweight="bold", color=INK, pad=14)
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_ylim(0, max(grp.sum(axis=1)) * 1.18)
    ax.legend(frameon=False, loc="upper right", fontsize=9.5)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")


def plot_latency(df: pd.DataFrame, out_path: str) -> None:
    grp = df.groupby("version")[["t_ret", "t_total"]].mean().reindex(VERSIONS).dropna()
    x = np.arange(len(grp.index))
    w = 0.36
    fig, ax = plt.subplots(figsize=(8.6, 4.9))
    ax.bar(x - w / 2, grp["t_ret"] / 1000.0, width=w, color=C_RET, label="Truy xuất SQL/RAG (t_ret)", zorder=3)
    ax.bar(x + w / 2, grp["t_total"] / 1000.0, width=w, color=C_TOT, label="Tổng phản hồi (t_total)", zorder=3)

    ymax = max((grp["t_total"] / 1000.0).max(), 0.5)
    for i, (tr, tt) in enumerate(zip(grp["t_ret"], grp["t_total"])):
        ax.text(i - w / 2, tr / 1000.0 + ymax * 0.02, f"{tr:.0f} ms", ha="center", va="bottom", color=C_RET, fontsize=8, fontweight="bold")
        ax.text(i + w / 2, tt / 1000.0 + ymax * 0.02, f"{tt/1000.0:.2f} s", ha="center", va="bottom", color=INK, fontsize=8.5, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels(grp.index, fontsize=11, fontweight="bold", color=INK)
    ax.set_ylabel("Thời gian trung bình (giây)", fontsize=10.5, color=INK)
    ax.set_title("Biểu đồ 2: Độ trễ truy xuất (t_ret) và tổng thời gian phản hồi (t_total)", fontsize=12.5, fontweight="bold", color=INK, pad=14)
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_ylim(0, ymax * 1.2)
    ax.legend(frameon=False, loc="upper right", fontsize=9.5)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")


def plot_accuracy_context(df: pd.DataFrame, out_path: str) -> bool:
    scored = df.copy()
    scored["score_num"] = pd.to_numeric(scored["score"], errors="coerce")
    scored["ctx_num"] = pd.to_numeric(scored["ctx"], errors="coerce")
    if scored["score_num"].notna().sum() == 0:
        print("Skipping chart3_accuracy_context.png (column 'score' is empty — will be populated in Q-61/Q-63).")
        return False

    acc_pts = scored.groupby("version")["score_num"].sum().reindex(VERSIONS).dropna() / 60.0 * 100.0
    ctx_pts = scored.groupby("version")["ctx_num"].sum().reindex(VERSIONS).dropna() / 20.0 * 100.0
    x = np.arange(len(acc_pts.index))

    fig, ax = plt.subplots(figsize=(8.6, 4.9))
    ax.plot(x, acc_pts.values, marker="o", linewidth=2.4, markersize=7, color=C_ACC, label="Độ chính xác Q1–Q30 (%)", zorder=4)
    if ctx_pts.notna().sum() > 0:
        ax.plot(x, ctx_pts.reindex(acc_pts.index).values, marker="s", linewidth=2.2, markersize=6.5, color=C_CTX, label="Giữ ngữ cảnh Q21–Q30 (%)", zorder=4)

    best_acc = float(acc_pts.max())
    thresh = best_acc - 5.0
    ax.axhline(thresh, color="#DC2626", linestyle="--", linewidth=1.3, label=f"Ngưỡng chấp nhận (best - 5% = {thresh:.1f}%)", zorder=2)

    for i, val in enumerate(acc_pts.values):
        ax.text(i, val + 2.5, f"{val:.1f}%", ha="center", va="bottom", color=C_ACC, fontsize=8.8, fontweight="bold")
    for i, val in enumerate(ctx_pts.reindex(acc_pts.index).values):
        if pd.notna(val):
            ax.text(i, val - 4.5, f"{val:.1f}%", ha="center", va="top", color=C_CTX, fontsize=8.4, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels(acc_pts.index, fontsize=11, fontweight="bold", color=INK)
    ax.set_ylabel("Điểm quy đổi (%)", fontsize=10.5, color=INK)
    ax.set_ylim(0, 108)
    ax.set_title("Biểu đồ 3: Điểm chính xác và giữ ngữ cảnh qua các phiên bản (v0 → v5)", fontsize=12.5, fontweight="bold", color=INK, pad=14)
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.legend(frameon=False, loc="lower right", fontsize=9)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")
    return True


def plot_heatmap_30q(df: pd.DataFrame, out_path: str) -> bool:
    scored = df.copy()
    scored["score_num"] = pd.to_numeric(scored["score"], errors="coerce")
    if scored["score_num"].notna().sum() == 0:
        print("Skipping chart4_heatmap_30q.png (column 'score' is empty — will be populated in Q-61/Q-63).")
        return False

    q_order = [f"Q{i}" for i in range(1, 31)]
    piv = scored.pivot_table(index="q_id", columns="version", values="score_num", aggfunc="first")
    piv = piv.reindex(index=[q for q in q_order if q in piv.index], columns=[v for v in VERSIONS if v in piv.columns])

    cmap = ListedColormap(["#FCA5A5", "#FDE68A", "#86EFAC"])
    fig, ax = plt.subplots(figsize=(8.0, 9.6))
    im = ax.imshow(piv.values, cmap=cmap, vmin=0, vmax=2, aspect="auto")

    for r in range(piv.shape[0]):
        for c in range(piv.shape[1]):
            val = piv.values[r, c]
            if pd.notna(val):
                ax.text(c, r, f"{int(val)}", ha="center", va="center", color=INK, fontsize=8.5, fontweight="bold")

    ax.set_xticks(np.arange(piv.shape[1]))
    ax.set_xticklabels(piv.columns, fontsize=10.5, fontweight="bold", color=INK)
    ax.set_yticks(np.arange(piv.shape[0]))
    ax.set_yticklabels(piv.index, fontsize=9, color=INK)
    ax.set_title("Biểu đồ 4: Bản đồ nhiệt (Heatmap) điểm 30 câu hỏi × 6 phiên bản", fontsize=12.5, fontweight="bold", color=INK, pad=12)

    cbar = fig.colorbar(im, ax=ax, ticks=[0, 1, 2], fraction=0.035, pad=0.03)
    cbar.ax.set_yticklabels(["0: Sai", "1: Một phần", "2: Đúng đủ"], fontsize=9, color=INK)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")
    return True


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", default=DEFAULT_INPUT)
    parser.add_argument("--outdir", default=DEFAULT_OUTDIR)
    args = parser.parse_args()

    configure_style()
    os.makedirs(args.outdir, exist_ok=True)
    df = pd.read_csv(args.input, encoding="utf-8-sig")

    plot_tokens_stacked(df, os.path.join(args.outdir, "chart1_tokens_stacked.png"))
    plot_latency(df, os.path.join(args.outdir, "chart2_latency.png"))
    plot_accuracy_context(df, os.path.join(args.outdir, "chart3_accuracy_context.png"))
    plot_heatmap_30q(df, os.path.join(args.outdir, "chart4_heatmap_30q.png"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
