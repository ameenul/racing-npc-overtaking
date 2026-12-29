"""python pasangan.py HASIL.csv A B  -> bandingkan versi A dan B di balapan yang sama (uji tanda dua sisi per balapan)."""
import csv, math, sys
def uji(D, E, n):
    a = sum(E[q] < D[q] for q in D); b = sum(E[q] > D[q] for q in D); k = a + b; p = min(1, 2 * sum(math.comb(k, i) for i in range(min(a, b) + 1)) / 2 ** k) if k else 1
    print(f"  {n:22} {len(D)} pasang | total {sum(D.values())} -> {sum(E.values())} | membaik {a}, memburuk {b}, p = {p:.3g}")
f, A, B = sys.argv[1:]; R = list(csv.DictReader(open(f)))
for u in ("senggol", "keras"):
    print(u, A, "->", B); K = lambda r: (r.get("urutan"), r["mode"], r["sirkuit"], r["run"]); X = {v: {K(r): int(r[u]) for r in R if r["versi"] == v} for v in (A, B)}
    assert X[A] and X[A].keys() == X[B].keys(), "pasangan tidak lengkap"; uji(X[A], X[B], "SEMUA")
    for i, daftar in ((1, sorted({k[1] for k in X[A]})), (2, sorted({k[2] for k in X[A]}))):
        for z in daftar: uji({k: v for k, v in X[A].items() if k[i] == z}, {k: v for k, v in X[B].items() if k[i] == z}, z)
