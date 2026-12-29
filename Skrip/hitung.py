"""python hitung.py NAMA -> ukuran per balapan (Hasil/NAMA_ukuran.csv) dan ringkasan per versi.
Salip = mobil yang tingkatnya lebih cepat pindah dari >5 m di belakang ke >5 m di depan mobil yang lebih lambat (jarak balapan, jadi melewati mobil yang tertinggal satu lap tidak dihitung).
Bersih = pasangan itu tidak bersentuhan dari 5 detik sebelum sampai 5 detik sesudah. Senggolan dihitung sekali per pasangan."""
import csv, glob, os, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
A = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")); VERSI = ["dasar", "dasar2", "dasar5", "dasar6", "fuzzy", "fuzzy1", "fuzzy2", "fuzzy3", "fuzzy4", "fuzzy5", "fuzzy6", "tanpaJaga", "usulan", "mengalah", "lebar", "garis"]
T = dict(N1=0, N2=0, N3=1, N4=1, P1=2, P2=2); NAMA = ["Easy", "Medium", "Hard"]
def ukur(d):
    v, m, s, r = d.replace("\\", "/").split("/")[-4:]
    info = dict(l.split(": ", 1) for l in open(d + "/info.txt", encoding="utf-8").read().splitlines() if ": " in l); half, kerb = map(float, info["half width kerb"].split())
    assert info["version"] == v
    ev = list(csv.DictReader(open(d + "/events.csv"))); sg = [(float(x["t"]), {x["car"], x["other"]}, float(x["value"]) * 3.6) for x in ev if x["type"] == "touch" and x["car"] < x["other"]]
    h = open(d + "/ticks.csv").readline().strip().split(","); X = np.loadtxt(d + "/ticks.csv", delimiter=",", skiprows=1); k = {n: X[:, i] for i, n in enumerate(h)}; t = k["t"]
    o = dict(versi=v, mode=m, sirkuit=s, run=r, senggol=len(sg), keras=sum(x[2] >= 50 for x in sg), maks=max([x[2] for x in sg] or [0]), respawn=sum(x["type"] == "respawn" for x in ev), waktu=float(info["race time"]), habis=info["timeout"] == "True")
    salip = bersih = 0; akhir = dict(HM=0, HE=0, ME=0)
    for a in T:
        for b in T:
            if T[a] <= T[b]: continue
            z = k["s_" + a] - k["s_" + b]; i = np.where(abs(z) > 5)[0]; g = np.sign(z[i]); c = i[1:][(g[1:] > 0) & (g[:-1] < 0)]
            salip += len(c); bersih += sum(not any(p == {a, b} and abs(ts - t[j]) <= 5 for ts, p, _ in sg) for j in c)
            akhir[NAMA[T[a]][0] + NAMA[T[b]][0]] += z[-1] > 0
    o.update(salip=salip, bersih=bersih, **akhir, menang=int(info["positions"].split("P1=")[1][0] == "1" or info["positions"].split("P2=")[1][0] == "1"))
    lat = np.abs(np.array([k["lat_" + n] for n in T])); o["luar"] = 100 * float((lat > half + kerb).mean())
    H = np.min([k["s_P1"], k["s_P2"]], axis=0) > np.max([k["s_" + n] for n in ("N1", "N2", "N3", "N4")], axis=0); o["tuntas"] = float(t[np.argmax(H)]) if H.any() else float("nan")
    return o
def tabel(R, judul):
    print(f"\n{judul}\n{'versi':10} {'n':>3} {'senggol':>7} {'/balap':>6} {'keras':>5} {'maks':>4} {'respawn':>7} {'luar%':>5} | {'salip':>5} {'bersih%':>7} | {'H>M/4':>5} {'H>E/4':>5} {'M>E/4':>5} {'menang':>6} {'tuntas':>6} {'waktu':>5}")
    for v in VERSI:
        q = [r for r in R if r["versi"] == v]
        if not q: continue
        f = lambda n: np.mean([r[n] for r in q]); S = lambda n: sum(r[n] for r in q); tt = [r["tuntas"] for r in q if r["tuntas"] == r["tuntas"]]
        print(f"{v:10} {len(q):3} {S('senggol'):7} {f('senggol'):6.2f} {S('keras'):5} {max(r['maks'] for r in q):4.0f} {S('respawn'):7} {f('luar'):5.2f} | {f('salip'):5.2f} {100*S('bersih')/max(1,S('salip')):7.1f} | {f('HM'):5.2f} {f('HE'):5.2f} {f('ME'):5.2f} {100*f('menang'):5.0f}% {np.median(tt) if tt else float('nan'):4.0f}({len(tt)}) {f('waktu'):5.0f}")
if __name__ == "__main__":
    D = [os.path.dirname(f) for f in glob.glob(f"{A}/Data/{sys.argv[1]}/*/*/*/run*/info.txt")]
    with ProcessPoolExecutor(6) as ex: R = list(ex.map(ukur, D, chunksize=4))
    with open(f"{A}/Hasil/{sys.argv[1]}_ukuran.csv", "w", newline="") as f: w = csv.DictWriter(f, R[0].keys()); w.writeheader(); w.writerows(sorted(R, key=lambda r: (VERSI.index(r["versi"]), r["mode"], r["sirkuit"], r["run"])))
    tabel(R, "SEMUA"); [tabel([r for r in R if r["mode"] == m], m) for m in ("Arcade", "ArcadePro")]; [tabel([r for r in R if r["sirkuit"] == s], s) for s in ("Jerez", "Mandalika", "Mugello", "Sachsenring")]
