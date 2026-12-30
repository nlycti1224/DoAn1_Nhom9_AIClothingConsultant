"""
Benchmark thực nghiệm có kiểm soát v0 -> v5 & đối chiếu Chương 4 (Q-60 · Tuần 9).
Chỉ dùng thư viện chuẩn Python (urllib, json, csv, time, argparse).

Định dạng đầu ra bắt buộc 04_Benchmark/log.csv (UTF-8-SIG, đúng 9 cột, 180 dòng):
    version,q_id,tin,tout,t_ret,t_total,answer,score,ctx
Cột score và ctx để trống phục vụ chấm điểm độc lập Q-61 (Mạnh Linh) & Q-63 (Ngọc Ly).
"""

import argparse
import csv
import json
import os
import sys
import time
import urllib.error
import urllib.request

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TESTSET_PATH = os.path.join(REPO_ROOT, "02_Data", "testset_v1.json")
OUT_DIR = os.path.join(REPO_ROOT, "04_Benchmark")
LOG_CSV_PATH = os.path.join(OUT_DIR, "log.csv")
CH4_JSON_PATH = os.path.join(OUT_DIR, "ch4_raw.json")

VERSIONS = ["v0", "v1", "v2", "v3", "v4", "v5"]
CSV_FIELDS = ["version", "q_id", "tin", "tout", "t_ret", "t_total", "answer", "score", "ctx"]

CH4_METHOD_QIDS = ["Q1", "Q5", "Q8", "Q12", "Q13", "Q16", "Q17", "Q19", "Q20", "Q21"]
CH4_MODEL_QIDS = ["Q1", "Q5", "Q13", "Q20", "Q21"]


def post_json(url: str, payload: dict, timeout: int = 90) -> dict:
    data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        headers={"Content-Type": "application/json; charset=utf-8"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def reset_session(base_url: str, session_id: str) -> None:
    try:
        post_json(f"{base_url}/api/chat/reset", {"sessionId": session_id}, timeout=15)
    except Exception:
        pass


def call_chat(
    base_url: str,
    message: str,
    session_id: str,
    version: str,
    provider: str,
    temperature: float = 0.0,
    retrieval_mode: str | None = None,
    retries: int = 5,
) -> dict:
    payload = {
        "message": message,
        "sessionId": session_id,
        "version": version,
        "temperature": temperature,
        "provider": provider,
    }
    if retrieval_mode:
        payload["retrievalMode"] = retrieval_mode

    last_err = None
    for attempt in range(retries):
        try:
            res = post_json(f"{base_url}/api/chat", payload, timeout=120)
            if (res.get("provider") or "").lower() == "fallback":
                raise RuntimeError(f"LLM returned fallback ({res.get('model','')}), retrying...")
            return res
        except Exception as e:
            last_err = e
            wait = 4.0 * (attempt + 1)
            print(f"    [retry {attempt+1}/{retries}] {e} -> sleep {wait:.1f}s", flush=True)
            time.sleep(wait)
    raise RuntimeError(f"Failed after {retries} retries: {last_err}")


def save_rows_csv(rows: list[dict], path: str) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8-sig", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=CSV_FIELDS)
        writer.writeheader()
        for r in rows:
            writer.writerow(r)


def run_v0_v5(base_url: str, provider: str, versions: list[str], delay_sec: float) -> None:
    with open(TESTSET_PATH, encoding="utf-8") as f:
        questions = json.load(f)
    print(f"Loaded {len(questions)} questions from {TESTSET_PATH}", flush=True)

    # Load existing rows if resuming partial versions
    existing_by_key: dict[tuple[str, str], dict] = {}
    if os.path.exists(LOG_CSV_PATH) and set(versions) != set(VERSIONS):
        with open(LOG_CSV_PATH, encoding="utf-8-sig", newline="") as f:
            for r in csv.DictReader(f):
                existing_by_key[(r["version"], r["q_id"])] = r

    for ver in versions:
        print(f"\n=== RUNNING {ver} (provider={provider}, temp=0.0) ===", flush=True)
        conv_sid = f"bench-{ver}-conv"
        reset_session(base_url, conv_sid)

        for q in questions:
            qid = q["q_id"]
            text = q["question"]
            is_multiturn = q["group"] == "hard"
            sid = conv_sid if is_multiturn else f"bench-{ver}-{qid}"
            if not is_multiturn:
                reset_session(base_url, sid)

            res = call_chat(base_url, text, sid, ver, provider, temperature=0.0)
            row = {
                "version": ver,
                "q_id": qid,
                "tin": int(res.get("tin", 0)),
                "tout": int(res.get("tout", 0)),
                "t_ret": round(float(res.get("t_ret", 0.0)), 2),
                "t_total": round(float(res.get("t_total", 0.0)), 2),
                "answer": (res.get("reply") or "").replace("\r", " ").strip(),
                "score": "",
                "ctx": "",
            }
            existing_by_key[(ver, qid)] = row
            print(
                f"  {ver} {qid:3s} | {res.get('mode','?'):6s} | {res.get('provider','')}/{res.get('model','')} "
                f"| tin={row['tin']:4d} tout={row['tout']:3d} t_ret={row['t_ret']:6.1f}ms t_tot={row['t_total']:7.1f}ms",
                flush=True,
            )
            if delay_sec > 0:
                time.sleep(delay_sec)

        # Checkpoint after each version
        ordered = []
        for v in VERSIONS:
            for q in questions:
                k = (v, q["q_id"])
                if k in existing_by_key:
                    ordered.append(existing_by_key[k])
        save_rows_csv(ordered, LOG_CSV_PATH)
        print(f"  -> Checkpoint saved ({len(ordered)} rows) to {LOG_CSV_PATH}", flush=True)


def run_ch4(base_url: str, primary_provider: str, delay_sec: float) -> None:
    with open(TESTSET_PATH, encoding="utf-8") as f:
        questions = {q["q_id"]: q for q in json.load(f)}

    result = {"methods": [], "models": []}

    print("\n=== CH.4.2 COMPARISON: SQL vs RAG vs HYBRID (v5, temp=0.0) ===", flush=True)
    for rmode in ["sql", "rag", "hybrid"]:
        for qid in CH4_METHOD_QIDS:
            q = questions[qid]
            sid = f"ch4-method-{rmode}-{qid}"
            reset_session(base_url, sid)
            res = call_chat(
                base_url,
                q["question"],
                sid,
                "v5",
                primary_provider,
                temperature=0.0,
                retrieval_mode=rmode,
            )
            item = {
                "method": rmode,
                "q_id": qid,
                "question": q["question"],
                "expected": q["expected_answer"],
                "mode_actual": res.get("mode", ""),
                "tin": int(res.get("tin", 0)),
                "tout": int(res.get("tout", 0)),
                "t_ret": round(float(res.get("t_ret", 0.0)), 2),
                "t_total": round(float(res.get("t_total", 0.0)), 2),
                "answer": (res.get("reply") or "").strip(),
                "citations": res.get("citations", []),
            }
            result["methods"].append(item)
            print(
                f"  [{rmode:6s}] {qid:3s} | tin={item['tin']:4d} tout={item['tout']:3d} t_tot={item['t_total']:7.1f}ms",
                flush=True,
            )
            if delay_sec > 0:
                time.sleep(delay_sec)

    print("\n=== CH.4.3 COMPARISON: PROVIDERS (gemini vs groq) ===", flush=True)
    for prov in ["gemini", "groq"]:
        for qid in CH4_MODEL_QIDS:
            q = questions[qid]
            sid = f"ch4-model-{prov}-{qid}"
            reset_session(base_url, sid)
            res = call_chat(base_url, q["question"], sid, "v5", prov, temperature=0.0)
            item = {
                "provider_requested": prov,
                "provider_actual": res.get("provider", ""),
                "model_actual": res.get("model", ""),
                "q_id": qid,
                "question": q["question"],
                "tin": int(res.get("tin", 0)),
                "tout": int(res.get("tout", 0)),
                "t_ret": round(float(res.get("t_ret", 0.0)), 2),
                "t_total": round(float(res.get("t_total", 0.0)), 2),
                "answer": (res.get("reply") or "").strip(),
            }
            result["models"].append(item)
            print(
                f"  [{prov:6s} -> {item['provider_actual']}/{item['model_actual']}] {qid:3s} | "
                f"tin={item['tin']:4d} tout={item['tout']:3d} t_tot={item['t_total']:7.1f}ms",
                flush=True,
            )
            if prov == "groq":
                time.sleep(2.5)
            elif delay_sec > 0:
                time.sleep(delay_sec)

    os.makedirs(OUT_DIR, exist_ok=True)
    with open(CH4_JSON_PATH, "w", encoding="utf-8") as f:
        json.dump(result, f, ensure_ascii=False, indent=2)
    print(f"Saved Chapter 4 raw results to {CH4_JSON_PATH}", flush=True)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--base-url", default="http://127.0.0.1:5099")
    parser.add_argument("--provider", default="gemini", choices=["gemini", "groq", "ollama", "auto"])
    parser.add_argument("--versions", nargs="*", default=VERSIONS)
    parser.add_argument("--delay", type=float, default=0.35)
    parser.add_argument("--ch4", action="store_true", help="Run Chapter 4 comparisons only")
    args = parser.parse_args()

    if args.ch4:
        run_ch4(args.base_url.rstrip("/"), args.provider, args.delay)
    else:
        run_v0_v5(args.base_url.rstrip("/"), args.provider, args.versions, args.delay)
    return 0


if __name__ == "__main__":
    sys.exit(main())
