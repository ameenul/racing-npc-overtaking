"""Compute the additional tests in the text of the paper (Shapiro-Wilk, Friedman, Wilcoxon) and the intervals in Fig. 2 from the files in Hasil,
and compare them with the printed numbers. Needs numpy and scipy (python -m pip install numpy scipy). The sign tests are in check_tables.py."""
import csv, os, sys
from collections import defaultdict
import numpy as np
from scipy import stats
A = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")); wrong = 0
def check(name, now, printed):
    global wrong; ok = now == printed; wrong += not ok; print(("ok   " if ok else "DIFF ") + f"{name:58} {now}" + ("" if ok else f"   printed: {printed}"))
def read(*files, keys): 
    D = defaultdict(dict)
    for f in files:
        for r in csv.DictReader(open(f"{A}/Hasil/{f}_ukuran.csv")): D[r["versi"]][tuple(r[k] for k in keys)] = (int(r["senggol"]), float(r["salip"]))
    return D
D = read("urutan1", "urutan1_satuan", "urutan1_fuzzyasli", keys=("mode", "sirkuit", "urutan", "run"))
RACES = sorted(D["dasar"]); SETTINGS = sorted({k[:3] for k in RACES})
if len(RACES) != 264 or len(SETTINGS) != 88 or any(sorted(v) != RACES for v in D.values()): sys.exit("The races are not complete or not paired.")
NAME = dict(dasar="Base", dasar6="+B", dasar5="+L", dasar2="+S", tanpaJaga="+S+L", usulan="+S+L+B", fuzzy="Onieva, original", fuzzy5="Onieva, adapted", mengalah="Yielding", lebar="Wide", garis="Dynamic line")
C, O = 0, 1  # contacts, overtakes
race = lambda v, m: np.array([D[v][k][m] for k in RACES], float)
setting = lambda v, m: np.array([np.mean([D[v][k][m] for k in RACES if k[:3] == s]) for s in SETTINGS])
p1 = lambda p: f"{p:.0e}"
PAIRS = [("dasar", "dasar2"), ("dasar", "dasar5"), ("dasar", "dasar6"), ("dasar2", "tanpaJaga"), ("dasar5", "tanpaJaga"), ("fuzzy", "tanpaJaga"), ("fuzzy5", "tanpaJaga")]

print("Shapiro-Wilk: the paired differences in contacts are not normal (p < 1e-8)")
for a, b in PAIRS: w, p = stats.shapiro(race(b, C) - race(a, C)); check(f"{NAME[a]} -> {NAME[b]}, W = {w:.3f}, p = {p:.0e}", bool(p < 1e-8), True)
print("Friedman test on the setting means of the six versions built from the proposed rules")
SIX = ("dasar", "dasar6", "dasar5", "dasar2", "tanpaJaga", "usulan")
for m, n, printed in ((C, "contacts", ["385.4", "4e-81"]), (O, "overtakes", ["64.1", "2e-12"])): x, p = stats.friedmanchisquare(*[setting(v, m) for v in SIX]); check(n + ": chi2(5), p", [f"{x:.1f}", p1(p)], printed)
print("Wilcoxon signed-rank test on contacts")
for a, b in PAIRS:
    if b == "dasar6": continue
    p, q = stats.wilcoxon(race(b, C) - race(a, C)).pvalue, stats.wilcoxon(setting(b, C) - setting(a, C)).pvalue; check(f"{NAME[a]} -> {NAME[b]}, p = {p:.0e} (races), {q:.0e} (settings)", bool(max(p, q) < .05 / 3), True)
d, e = race("dasar6", C) - race("dasar", C), setting("dasar6", C) - setting("dasar", C)
check("Base -> +B: mean difference, p (races), p (settings)", [f"{d.mean():.2f}", f"{stats.wilcoxon(d).pvalue:.3f}", f"{stats.wilcoxon(e).pvalue:.3f}"], ["-0.52", "0.006", "0.055"])
print("Wilcoxon signed-rank test on overtakes (races)")
for b, printed in (("dasar5", "6e-22"), ("dasar2", "0.60"), ("tanpaJaga", "0.018")):
    p = stats.wilcoxon(race(b, O) - race("dasar", O)).pvalue; check(f"Base -> {NAME[b]}", p1(p) if p < .001 else f"{p:.{len(printed) - 2}f}", printed)
print("Wilcoxon signed-rank test on contacts with varying pace, +S+L -> +S+L+B: not significant (p > 0.05/2)")
for f in ("acak1", "kecil1"):
    V = read(f, keys=("mode", "sirkuit", "run")); k = sorted(V["usulan"]); p = stats.wilcoxon([V["usulan"][x][C] - V["tanpaJaga"][x][C] for x in k]).pvalue; check(f"{f}, {len(k)} pairs, p = {p:.2f}", bool(p > .025), True)
print("Fig. 2: mean per race and 95% bootstrap interval over the 88 settings")
FIG = dict(dasar="5.58 5.90", dasar6="5.06 5.89", dasar5="1.18 3.93", dasar2="0.39 5.88", tanpaJaga="0.00 5.73", usulan="0.00 5.71", fuzzy="7.54 6.29", fuzzy5="0.39 4.94", mengalah="0.00 2.96", lebar="0.00 5.66", garis="0.05 5.65")
g = np.random.default_rng(1)
for v, printed in FIG.items():
    t = [np.percentile(setting(v, m)[g.integers(0, 88, (10000, 88))].mean(1), [2.5, 97.5]) for m in (C, O)]
    check(f"{NAME[v]}, contacts {t[0][0]:.2f}-{t[0][1]:.2f}, overtakes {t[1][0]:.2f}-{t[1][1]:.2f}", f"{race(v, C).mean():.2f} {race(v, O).mean():.2f}", printed)
print("\nAll numbers agree with the paper." if not wrong else f"\n{wrong} numbers differ from the paper."); sys.exit(bool(wrong))
