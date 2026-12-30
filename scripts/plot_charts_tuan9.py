"""
Sinh đủ 4 biểu đồ thực nghiệm bắt buộc Tuần 9 + biểu đồ thứ 5 Pareto (PNG 300 DPI, nhãn tiếng Việt sạch):
  1. chart1_tokens_stacked.png      — Cột chồng trung bình Input vs Output token qua v0 -> v5
  2. chart2_latency.png             — Cột độ trễ truy xuất (t_ret) và tổng phản hồi trung vị (t_total)
  3. chart3_accuracy_context.png    — Đường điểm chính xác & giữ ngữ cảnh + ngưỡng best - 5 điểm
  4. chart4_heatmap_30q.png         — Heatmap 30 câu hỏi × 6 phiên bản (chia nhóm Dễ / TB / Khó)
  5. chart5_pareto_token_accuracy.png — Scatter Token TB vs Độ chính xác (vùng tối ưu góc trên-trái)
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
from matplotlib.patches import Patch

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_INPUT = os.path.join(REPO_ROOT, "04_Benchmark", "cham_diem_final.csv")
DEFAULT_OUTDIR = os.path.join(REPO_ROOT, "04_Benchmark", "charts")

VERSIONS = ["v0", "v1", "v2", "v3", "v4", "v5"]

# Editorial palette aligned with ngoc-ly-design
BG = "#FFFFFF"
INK = "#1C2430"
MUTED = "#5A6577"
GRID = "#E2E8F0"
BURGUNDY = "#8C2D3F"   # Highlight selected winner (v5)
INDIGO = "#1F4E79"     # Input tokens / Accuracy line
ROSE = "#C45B7A"       # Output tokens
TEAL = "#2E6F5E"       # t_ret / Pareto optimal
SLATE = "#94A3B8"      # Non-selected versions (per Teacher PDF p.12)
SLATE_DARK = "#475569"
AMBER = "#B45309"      # Context line


def configure_style() -> None:
    plt.rcParams["font.family"] = ["Segoe UI", "DejaVu Sans", "Arial"]
    plt.rcParams["axes.unicode_minus"] = False
    plt.rcParams["axes.edgecolor"] = GRID
    plt.rcParams["axes.linewidth"] = 0.8
    plt.rcParams["figure.facecolor"] = BG
    plt.rcParams["axes.facecolor"] = BG


def plot_tokens_stacked(df: pd.DataFrame, out_path: str) -> None:
    grp = df.groupby("version")[["tin", "tout"]].mean().reindex(VERSIONS).dropna()
    totals = grp["tin"] + grp["tout"]
    v0_tot = float(totals.loc["v0"])
    v3_pct = (float(totals.loc["v3"]) - v0_tot) / v0_tot * 100.0
    v4_pct = (float(totals.loc["v4"]) - v0_tot) / v0_tot * 100.0
    v5_pct = (float(totals.loc["v5"]) - v0_tot) / v0_tot * 100.0

    x = np.arange(len(grp.index))
    fig, ax = plt.subplots(figsize=(9.0, 5.0))
    colors_in = [INDIGO if v in ("v4", "v5") else "#64748B" for v in grp.index]
    colors_out = [BURGUNDY if v in ("v4", "v5") else "#CBD5E1" for v in grp.index]

    ax.bar(x, grp["tin"], width=0.56, color=colors_in, edgecolor="white", linewidth=0.6, zorder=3)
    ax.bar(x, grp["tout"], width=0.56, bottom=grp["tin"], color=colors_out, edgecolor="white", linewidth=0.6, zorder=3)

    ymax = float(totals.max())
    for i, (v, tin, tout) in enumerate(zip(grp.index, grp["tin"], grp["tout"])):
        tot = tin + tout
        in_txt_color = "white"
        ax.text(i, tin / 2, f"{tin:.0f}", ha="center", va="center", color=in_txt_color, fontsize=9.2, fontweight="bold")
        if tout >= ymax * 0.055:
            ax.text(i, tin + tout / 2, f"{tout:.0f}", ha="center", va="center", color="white" if v in ("v4", "v5") else INK, fontsize=8.0, fontweight="bold")
        else:
            ax.text(i, tot + ymax * 0.012, f"out {tout:.0f}", ha="center", va="bottom", color=BURGUNDY if v in ("v4", "v5") else MUTED, fontsize=7.6, fontweight="bold")
        top_offset = ymax * (0.068 if tout < ymax * 0.055 else 0.025)
        ax.text(i, tot + top_offset, f"{tot:.0f} tok", ha="center", va="bottom", color=INK, fontsize=9.0, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels([f"{v}\n(chọn)" if v == "v4" else (f"{v}\n(tốt nhất)" if v == "v5" else v) for v in grp.index], fontsize=10.5, fontweight="bold", color=INK)
    ax.set_ylabel("Số token trung bình / lượt (30 câu baseline)", fontsize=10.5, color=INK)
    ax.set_title(
        f"v3 giảm {abs(v3_pct):.1f}% tổng token; v4 ({abs(v4_pct):.1f}%) & v5 ({abs(v5_pct):.1f}%) giữ tout ~110 tok",
        fontsize=12.0, fontweight="bold", color=INK, pad=14
    )
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_ylim(0, ymax * 1.24)
    legend_handles = [
        Patch(facecolor=INDIGO, label="Token đầu vào (tin) — v4/v5 nổi bật"),
        Patch(facecolor=BURGUNDY, label="Token đầu ra (tout) — v4/v5 nổi bật"),
        Patch(facecolor="#64748B", label="Các phiên bản đối chiếu (v0–v3)"),
    ]
    ax.legend(handles=legend_handles, frameon=False, loc="upper right", fontsize=8.8)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")


def plot_latency(df: pd.DataFrame, out_path: str) -> None:
    med = df.groupby("version")[["t_ret", "t_total"]].median().reindex(VERSIONS).dropna()
    mean = df.groupby("version")[["t_ret", "t_total"]].mean().reindex(VERSIONS).dropna()
    v0_med = float(med.loc["v0", "t_total"]) / 1000.0
    v4_med = float(med.loc["v4", "t_total"]) / 1000.0
    v5_med = float(med.loc["v5", "t_total"]) / 1000.0
    drop_pct = (v5_med - v0_med) / v0_med * 100.0

    x = np.arange(len(med.index))
    w = 0.36
    fig, ax = plt.subplots(figsize=(9.0, 5.0))
    colors_ret = [TEAL if v in ("v4", "v5") else "#94A3B8" for v in med.index]
    colors_tot = [BURGUNDY if v == "v5" else (INDIGO if v == "v4" else SLATE_DARK) for v in med.index]

    ax.bar(x - w / 2, med["t_ret"] / 1000.0, width=w, color=colors_ret, edgecolor="white", linewidth=0.6, label="Truy xuất SQL/RAG (t_ret trung vị)", zorder=3)
    ax.bar(x + w / 2, med["t_total"] / 1000.0, width=w, color=colors_tot, edgecolor="white", linewidth=0.6, label="Tổng phản hồi (t_total trung vị)", zorder=3)

    ymax = max((med["t_total"] / 1000.0).max(), 1.0)
    for i, (tr, tt) in enumerate(zip(med["t_ret"], med["t_total"])):
        ax.text(i - w / 2, tr / 1000.0 + ymax * 0.02, f"{tr:.0f} ms", ha="center", va="bottom", color=TEAL if med.index[i] in ("v4", "v5") else MUTED, fontsize=8.0, fontweight="bold")
        ax.text(i + w / 2, tt / 1000.0 + ymax * 0.02, f"{tt/1000.0:.2f} s", ha="center", va="bottom", color=INK, fontsize=8.8, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels(med.index, fontsize=11, fontweight="bold", color=INK)
    ax.set_ylabel("Thời gian phản hồi trung vị (giây · 30 câu baseline)", fontsize=10.5, color=INK)
    ax.set_title(
        f"Thời gian phản hồi trung vị giảm {abs(drop_pct):.1f}%: từ {v0_med:.2f} s (v0) → {v4_med:.2f} s (v4) / {v5_med:.2f} s (v5)",
        fontsize=11.8, fontweight="bold", color=INK, pad=14
    )
    ax.text(
        0.01, -0.13,
        f"Ghi chú: Dùng trung vị để loại nhiễu 4 lượt SQL khởi động chậm ở v0 (TB v0 = {mean.loc['v0','t_total']/1000:.2f} s; TB v5 = {mean.loc['v5','t_total']/1000:.2f} s).",
        transform=ax.transAxes, fontsize=8.2, color=MUTED, style="italic"
    )
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_ylim(0, ymax * 1.24)
    ax.legend(frameon=False, loc="upper right", fontsize=9.0)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")


def plot_accuracy_context(df: pd.DataFrame, out_path: str) -> bool:
    scored = df.copy()
    scored["score_num"] = pd.to_numeric(scored["score"], errors="coerce")
    scored["ctx_num"] = pd.to_numeric(scored["ctx"], errors="coerce")
    if scored["score_num"].notna().sum() == 0:
        print("Skipping chart3_accuracy_context.png (score empty).")
        return False

    acc_pts = scored.groupby("version")["score_num"].sum().reindex(VERSIONS).dropna() / 60.0 * 100.0
    ctx_pts = scored.groupby("version")["ctx_num"].sum().reindex(VERSIONS).dropna() / 20.0 * 100.0
    x = np.arange(len(acc_pts.index))

    fig, ax = plt.subplots(figsize=(9.0, 5.0))
    ax.plot(x, acc_pts.values, marker="o", linewidth=2.5, markersize=8, color=INDIGO, label="Độ chính xác Q1–Q30 (%)", zorder=4)
    ax.plot(x, ctx_pts.reindex(acc_pts.index).values, marker="s", linewidth=2.3, markersize=7, color=AMBER, label="Giữ ngữ cảnh Q21–Q30 (%)", zorder=4)

    best_acc = float(acc_pts.max())
    thresh = best_acc - 5.0
    ax.axhline(thresh, color=BURGUNDY, linestyle="--", linewidth=1.4, label=f"Ngưỡng chấp nhận (best − 5 = {thresh:.1f}%)", zorder=2)

    # Highlight v4 & v5 passing zone
    ax.axhspan(thresh, 106, xmin=0.66, xmax=1.0, color="#F3E8EA", alpha=0.55, zorder=1)

    for i, v in enumerate(acc_pts.index):
        aval = float(acc_pts.loc[v])
        cval = float(ctx_pts.loc[v])
        # Carefully avoid overlap between acc and ctx labels and the dashed threshold line
        if v == "v5":
            ax.text(i, aval + 3.2, f"{aval:.1f}%", ha="center", va="bottom", color=INDIGO, fontsize=8.8, fontweight="bold")
            ax.text(i, cval + 3.2, f"{cval:.1f}%", ha="center", va="bottom", color=AMBER, fontsize=8.5, fontweight="bold")
        elif aval > cval:
            ax.text(i, aval + 3.2, f"{aval:.1f}%", ha="center", va="bottom", color=INDIGO, fontsize=8.8, fontweight="bold")
            ax.text(i, cval - 4.0, f"{cval:.1f}%", ha="center", va="top", color=AMBER, fontsize=8.5, fontweight="bold")
        else:
            ax.text(i, cval + 3.2, f"{cval:.1f}%", ha="center", va="bottom", color=AMBER, fontsize=8.5, fontweight="bold")
            ax.text(i, aval - 4.0, f"{aval:.1f}%", ha="center", va="top", color=INDIGO, fontsize=8.8, fontweight="bold")

    ax.set_xticks(x)
    ax.set_xticklabels(acc_pts.index, fontsize=11, fontweight="bold", color=INK)
    ax.set_ylabel("Điểm quy đổi (% · 30 câu baseline)", fontsize=10.5, color=INK)
    ax.set_ylim(0, 110)
    ax.set_title(
        f"v5 đạt độ chính xác {best_acc:.1f}% (+{best_acc-float(acc_pts.loc['v0']):.1f} điểm vs v0); v4–v5 giữ ngữ cảnh 95,0%",
        fontsize=11.8, fontweight="bold", color=INK, pad=14
    )
    ax.grid(axis="y", color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.legend(frameon=False, loc="upper left", fontsize=8.9)

    fig.tight_layout()
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")
    return True


def plot_heatmap_30q(df: pd.DataFrame, out_path: str) -> bool:
    scored = df.copy()
    scored["score_num"] = pd.to_numeric(scored["score"], errors="coerce")
    if scored["score_num"].notna().sum() == 0:
        print("Skipping chart4_heatmap_30q.png (score empty).")
        return False

    q_order = [f"Q{i}" for i in range(1, 31)]
    piv = scored.pivot_table(index="q_id", columns="version", values="score_num", aggfunc="first")
    piv = piv.reindex(index=[q for q in q_order if q in piv.index], columns=[v for v in VERSIONS if v in piv.columns])

    cmap = ListedColormap(["#E5A9B0", "#F5DFA6", "#A7D4C5"])
    fig, ax = plt.subplots(figsize=(7.6, 9.2))
    im = ax.imshow(piv.values, cmap=cmap, vmin=0, vmax=2, aspect="auto")

    for r in range(piv.shape[0]):
        for c in range(piv.shape[1]):
            val = piv.values[r, c]
            if pd.notna(val):
                ax.text(c, r, f"{int(val)}", ha="center", va="center", color=INK, fontsize=8.4, fontweight="bold")

    # Group separator lines: Easy Q1-Q10, Medium Q11-Q20, Hard Q21-Q30
    ax.axhline(9.5, color=INK, linewidth=1.6)
    ax.axhline(19.5, color=INK, linewidth=1.6)
    ax.text(-1.02, 4.5, "Dễ", rotation=90, va="center", ha="center", fontsize=9.2, fontweight="bold", color=MUTED, clip_on=False)
    ax.text(-1.02, 14.5, "Trung bình", rotation=90, va="center", ha="center", fontsize=9.2, fontweight="bold", color=MUTED, clip_on=False)
    ax.text(-1.02, 24.5, "Khó (Đa lượt)", rotation=90, va="center", ha="center", fontsize=9.0, fontweight="bold", color=BURGUNDY, clip_on=False)

    ax.set_xticks(np.arange(piv.shape[1]))
    ax.set_xticklabels(piv.columns, fontsize=10.5, fontweight="bold", color=INK)
    ax.set_yticks(np.arange(piv.shape[0]))
    ax.set_yticklabels(piv.index, fontsize=8.6, color=INK)
    ax.set_title("Bản đồ nhiệt 30 câu baseline × 6 phiên bản (điểm 0 / 1 / 2)", fontsize=12.0, fontweight="bold", color=INK, pad=12)

    cbar = fig.colorbar(im, ax=ax, ticks=[0, 1, 2], fraction=0.036, pad=0.03)
    cbar.ax.set_yticklabels(["0: Sai", "1: Một phần", "2: Đúng đủ"], fontsize=9, color=INK)

    fig.subplots_adjust(left=0.19, right=0.88, top=0.93, bottom=0.05)
    fig.savefig(out_path, dpi=300, bbox_inches="tight")
    plt.close(fig)
    print(f"Saved {out_path}")
    return True


def plot_pareto(df: pd.DataFrame, out_path: str) -> bool:
    scored = df.copy()
    scored["score_num"] = pd.to_numeric(scored["score"], errors="coerce")
    if scored["score_num"].notna().sum() == 0:
        return False

    summary = scored.groupby("version").agg(
        tin=("tin", "mean"),
        tout=("tout", "mean"),
        score_sum=("score_num", "sum"),
        t_med=("t_total", "median"),
    ).reindex(VERSIONS).dropna()
    summary["tot_tok"] = summary["tin"] + summary["tout"]
    summary["acc"] = summary["score_sum"] / 60.0 * 100.0

    best_acc = float(summary["acc"].max())
    thresh = best_acc - 5.0

    fig, ax = plt.subplots(figsize=(8.6, 4.9))
    ax.axhline(thresh, color=BURGUNDY, linestyle="--", linewidth=1.2, alpha=0.85, label=f"Ngưỡng best − 5% ({thresh:.1f}%)")
    ax.axhspan(thresh, 84, xmin=0, xmax=0.58, color="#E8F3EF", alpha=0.6, zorder=0, label="Vùng tối ưu (ít token, đạt ngưỡng)")

    offsets = {
        "v0": (-14, -14),
        "v1": (-10, 12),
        "v2": (-10, -16),
        "v3": (10, -4),
        "v4": (-12, 12),
        "v5": (10, 8),
    }
    for v, row in summary.iterrows():
        is_pick = v in ("v4", "v5")
        color = BURGUNDY if v == "v5" else (TEAL if v == "v4" else SLATE_DARK)
        size = 210 if is_pick else 120
        ax.scatter(row["tot_tok"], row["acc"], s=size, color=color, edgecolors="white", linewidths=1.5, zorder=5)
        dx, dy = offsets.get(v, (8, 8))
        lbl = f"{v}\n({row['tot_tok']:.0f} tok · {row['acc']:.1f}%)" if is_pick else f"{v} ({row['acc']:.1f}%)"
        ax.annotate(lbl, (row["tot_tok"], row["acc"]), xytext=(dx, dy), textcoords="offset points",
                    fontsize=8.6 if is_pick else 8.4, fontweight="bold" if is_pick else "normal",
                    color=color, ha="center" if v in ("v0", "v2") else ("left" if dx > 0 else "right"))

    ax.set_xlabel("Tổng token trung bình / lượt (thấp hơn = rẻ hơn)", fontsize=10.5, color=INK)
    ax.set_ylabel("Độ chính xác Q1–Q30 (%)", fontsize=10.5, color=INK)
    ax.set_title("Biểu đồ 5 (Pareto): Đánh đổi giữa chi phí token và độ chính xác (v0 → v5)", fontsize=11.8, fontweight="bold", color=INK, pad=12)
    ax.set_xlim(1150, 3450)
    ax.set_ylim(30, 84)
    ax.grid(color=GRID, linestyle="--", linewidth=0.7, zorder=0)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.legend(frameon=False, loc="lower left", fontsize=8.8)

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
    assert df.groupby("version")["q_id"].nunique().eq(30).all(), "Each version must have 30 unique questions."

    plot_tokens_stacked(df, os.path.join(args.outdir, "chart1_tokens_stacked.png"))
    plot_latency(df, os.path.join(args.outdir, "chart2_latency.png"))
    plot_accuracy_context(df, os.path.join(args.outdir, "chart3_accuracy_context.png"))
    plot_heatmap_30q(df, os.path.join(args.outdir, "chart4_heatmap_30q.png"))
    plot_pareto(df, os.path.join(args.outdir, "chart5_pareto_token_accuracy.png"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
