"""python hitung_padat.py FOLDER ... -> senggolan dan salipan di balapan padat. Peringkat = seberapa jauh urutan akhir sesuai kecepatan (1 = semua yang cepat di depan yang lambat)."""
import csv, glob, os, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
A = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")); from hitung import VERSI
def ukur(d):
    v, m, s, r = d.replace("\\", "/").split("/")[-4:]; ev = list(csv.DictReader(open(d + "/events.csv"))); sg = [(float(x["t"]), {x["car"], x["other"]}, float(x["value"]) * 3.6) for x in ev if x["type"] == "touch" and x["car"] < x["other"]]
    h = open(d + "/ticks.csv").readline().strip().split(","); X = np.loadtxt(d + "/ticks.csv", delimiter=",", skiprows=1); k = {n: X[:, i] for i, n in enumerate(h)}; N = [n[2:] for n in h if n.startswith("s_")]; c = {n: k["c_" + n][0] for n in N}
    salip = bersih = pas = pasang = setara = 0; t = k["t"]
    for a in N:
        for b in N:
            if a == b or c[a] > c[b]: continue
            z = k["s_" + a] - k["s_" + b]; i = np.where(abs(z) > 5)[0]; g = np.sign(z[i]); j = i[1:][(g[1:] > 0) & (g[:-1] < 0)]
            if c[a] == c[b]: setara += len(j); continue  # sesama tingkat
            salip += len(j); bersih += sum(not any(p == {a, b} and abs(ts - t[q]) <= 5 for ts, p, _ in sg) for q in j); pasang += 1; pas += z[-1] > 0
    S = np.array([k["s_" + n] for n in N]); kel = np.sort(S, axis=0); dekat = float((np.diff(kel, axis=0) < 20).mean())
    return dict(versi=v, mode=m, sirkuit=s, run=r, senggol=len(sg), keras=sum(x[2] >= 50 for x in sg), respawn=sum(x["type"] == "respawn" for x in ev), salip=salip, bersih=bersih, setara=setara, urut=pas / pasang if pasang else float('nan'), dekat=dekat, waktu=float(t[-1]))
def tabel(R, judul):
    print(f"\n{judul}\n{'versi':10} {'n':>4} {'senggol':>7} {'/balap':>7} {'balap kena':>10} {'keras':>5} {'respawn':>7} | {'salip':>6} {'setara':>6} {'bersih%':>7} {'urut':>5} {'<20m':>5} {'waktu':>5}")
    for v in VERSI:
        q = [r for r in R if r["versi"] == v]; f = lambda n: np.mean([r[n] for r in q if r[n] == r[n]] or [float('nan')]); S = lambda n: sum(r[n] for r in q)
        if q: print(f"{v:10} {len(q):4} {S('senggol'):7} {f('senggol'):7.3f} {sum(r['senggol'] > 0 for r in q):10} {S('keras'):5} {S('respawn'):7} | {f('salip'):6.2f} {f('setara'):6.2f} {100*S('bersih')/max(1,S('salip')):7.1f} {f('urut'):5.2f} {f('dekat'):5.2f} {f('waktu'):5.0f}")
def baca(nama):
    D = [os.path.dirname(f) for f in glob.glob(f"{A}/Data/{nama}/*/*/*/run*/info.txt")]
    with ProcessPoolExecutor(6) as ex: return list(ex.map(ukur, D, chunksize=4))
if __name__ == "__main__":
    for n in sys.argv[1:]:
        R = baca(n)
        with open(f"{A}/Hasil/{n}_ukuran.csv", "w", newline="") as f: w = csv.DictWriter(f, R[0].keys()); w.writeheader(); w.writerows(sorted(R, key=lambda r: (VERSI.index(r["versi"]), r["mode"], r["sirkuit"], r["run"])))
        tabel(R, n)
