"""Compute Tables II to V of the paper from the files in Hasil and compare them with the printed numbers. Needs only Python (no races, no numpy)."""
import collections, csv, math, os, sys
A = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")); salah = 0
def baca(*F): return [r for f in F for r in csv.DictReader(open(f"{A}/Hasil/{f}_ukuran.csv"))]
def cek(nama, kini, cetak):
    global salah; ok = kini == cetak; salah += not ok; print(("ok   " if ok else "DIFF ") + f"{nama:44} {kini}" + ("" if ok else f"   printed: {cetak}"))
def uji(D, E):
    a = sum(E[k] < D[k] for k in D); b = sum(E[k] > D[k] for k in D); n = a + b
    return a, b, f"{min(1, 2 * sum(math.comb(n, i) for i in range(min(a, b) + 1)) / 2 ** n):.0e}"
M = baca("urutan1", "urutan1_satuan", "urutan1_fuzzyasli"); K = ("Jerez", "Mandalika", "Mugello", "Sachsenring")
II = dict(dasar=("Base", 1473, 253, 84, "5.90", "0.957"), dasar6=("+B", 1337, 243, 77, "5.89", "0.952"), dasar5=("+L", 311, 141, 3, "3.93", "0.714"), dasar2=("+S", 104, 51, 24, "5.88", "1.000"), tanpaJaga=("+S+L", 0, 0, 0, "5.73", "0.999"), usulan=("+S+L+B", 0, 0, 0, "5.71", "0.998"),
    fuzzy=("Onieva, original", 1991, 263, 637, "6.29", "1.000"), fuzzy5=("Onieva, adapted", 104, 60, 18, "4.94", "0.922"), mengalah=("Yielding", 0, 0, 0, "2.96", "0.625"), lebar=("Wide", 0, 0, 0, "5.66", "0.986"), garis=("Dynamic line", 13, 11, 3, "5.65", "0.990"))
III = dict(dasar=(482, 375, 188, 428), dasar6=(403, 380, 150, 404), dasar5=(45, 90, 49, 127), dasar2=(77, 12, 0, 15), tanpaJaga=(0, 0, 0, 0), usulan=(0, 0, 0, 0), fuzzy=(546, 489, 580, 376), fuzzy5=(75, 19, 6, 4))
print("Table II: contacts, races with contact, hard contacts, overtakes per race, correct order")
for v, (n, *c) in II.items():
    q = [r for r in M if r["versi"] == v]; u = [float(r["urut"]) for r in q if r["urut"] != "nan"]; assert len(q) == 264
    cek(n, [sum(int(r["senggol"]) for r in q), sum(int(r["senggol"]) > 0 for r in q), sum(int(r["keras"]) for r in q), f"{sum(int(r['salip']) for r in q) / 264:.2f}", f"{sum(u) / len(u):.3f}"], c)
print("Table III: contacts by circuit"); [cek(II[v][0], tuple(sum(int(r["senggol"]) for r in M if r["versi"] == v and r["sirkuit"] == s) for s in K), c) for v, c in III.items()]
IIIb = dict(dasar="5.85 5.80 6.56 5.39", dasar6="5.70 5.62 6.82 5.41", dasar5="4.62 2.94 5.03 3.14", dasar2="6.14 5.64 6.06 5.70", tanpaJaga="6.32 5.33 6.03 5.26", usulan="6.29 5.29 6.00 5.27", fuzzy="6.52 6.02 6.67 5.95", fuzzy5="4.88 4.74 5.32 4.80")
print("Table III: overtakes per race by circuit"); [cek(II[v][0], " ".join(f"{sum(int(r['salip']) for r in M if r['versi'] == v and r['sirkuit'] == s) / 66:.2f}" for s in K), c) for v, c in IIIb.items()]
print("Table IV: races fewer / more, p; settings fewer / more, p")
def nilai(v, setelan):
    D = collections.Counter()
    for r in M:
        if r["versi"] == v: D[(r["urutan"], r["mode"], r["sirkuit"]) + (() if setelan else (r["run"],))] += int(r["senggol"])
    return D
IV = [("dasar", "dasar2", 249, 3, "7e-70", 87, 0, "1e-26"), ("dasar", "dasar5", 227, 12, "1e-52", 84, 2, "1e-22"), ("dasar", "dasar6", 106, 82, "9e-02", 42, 31, "2e-01"), ("dasar2", "tanpaJaga", 51, 0, "9e-16", 35, 0, "6e-11"), ("dasar5", "tanpaJaga", 141, 0, "7e-43", 75, 0, "5e-23"), ("fuzzy", "tanpaJaga", 263, 0, "1e-79", 88, 0, "6e-27"), ("fuzzy5", "tanpaJaga", 60, 0, "2e-18", 33, 0, "2e-10")]
for a, b, *c in IV: cek(II[a][0] + " -> " + II[b][0], [*uji(nilai(a, 0), nilai(b, 0)), *uji(nilai(a, 1), nilai(b, 1))], c)
print("Table V: contacts +S+L, contacts +S+L+B, hard, races fewer / more, p")
for f, n, c in (("acak1", "Large", [14, 8, 5, 1, 12, 7, "4e-01"]), ("kecil1", "Small", [8, 3, 4, 1, 7, 2, "2e-01"])):
    R = baca(f); D, E = ({(r["mode"], r["sirkuit"], r["run"]): r for r in R if r["versi"] == v} for v in ("tanpaJaga", "usulan")); assert len(D) == 1280 and D.keys() == E.keys(); S = lambda X, u: {k: int(r[u]) for k, r in X.items()}
    cek(n, [sum(S(D, "senggol").values()), sum(S(E, "senggol").values()), sum(S(D, "keras").values()), sum(S(E, "keras").values()), *uji(S(D, "senggol"), S(E, "senggol"))], c)
print("\nAll printed numbers match." if not salah else f"\n{salah} rows differ."); sys.exit(1 if salah else 0)
