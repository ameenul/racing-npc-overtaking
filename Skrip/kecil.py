"""python kecil.py NAMA --run A B  Perubahan c kecil, tanpa DDA. Tiap mobil diberi tingkat acak (Easy, Medium, Hard); saat start dan tiap 20-60 detik kelambatan lap-nya diacak merata
dalam +-GOYANG persen di sekitar tingkat itu (simpangan baku 1,6 persen), lalu diubah menjadi c dengan Hasil/kurva_c.csv. Rencananya dibuat sebelum balapan dan sama untuk semua versi."""
import argparse, csv, itertools, os, random, sys
from jalankan import *
TINGKAT = {"Arcade": [0.88, 0.835, 0.0], "ArcadePro": [0.60, 0.45, 0.0]}; GOYANG = 1.6 * 3 ** 0.5
K = {m: [(float(r["c"]), float(r["persen_lebih_lambat"])) for r in csv.DictReader(open(A + "/Hasil/kurva_c.csv")) if r["mode"] == m] for m in MODE}
def antar(x, P):
    for (a, p), (b, q) in zip(P, P[1:]):
        if x <= b: return p + (q - p) * max(0.0, x - a) / (b - a)
    return P[-1][1]
lambat = lambda m, c: antar(c, K[m]); nilai_c = lambda m, l: antar(max(0.0, l), [(p, c) for c, p in K[m]])
def rencana(m, s, r):
    g = random.Random(f"kecil-{m}-{s}-{r}"); awal, J = [], []
    for i in range(6):
        d = lambat(m, g.choice(TINGKAT[m])); baru = lambda: nilai_c(m, d + g.uniform(-GOYANG, GOYANG)); awal.append(baru()); t = g.uniform(20, 60)
        while t < 700: J.append((t, i, baru())); t += g.uniform(20, 60)
    return ",".join(f"{c:.4f}" for c in awal), sorted(J)
def tugas(nama, run, versi):
    os.makedirs(f"{A}/Data/{nama}_rencana", exist_ok=True)
    for r, m, s in itertools.product(run, MODE, range(4)):
        c, J = rencana(m, s, r); f = f"{A}/Data/{nama}_rencana/{m}_{SIRKUIT[s]}_run{r}.csv"; open(f, "w").write("\n".join(f"{t:.2f},{i},{x:.4f}" for t, i, x in J))
        for v in versi: d, arg = balapan(nama, v, m, s, r); yield d, arg + ["-daftarC", c, "-cJadwal", f]
def cek(nama, r):
    """c tiap mobil mengikuti rencana (nilai akhirnya cocok) dan sama persis untuk semua versi."""
    T = {}
    for d, a in tugas(nama, [r], ["tanpaJaga", "usulan"]):
        R = list(csv.reader(open(d + "/ticks.csv"))); k = [i for i, x in enumerate(R[0]) if x.startswith("c_")]; T.setdefault(a[-1], []).append([(float(x[0]), [float(x[i]) for i in k]) for x in R[1:]])
    for f, (a, b) in T.items():
        p = min(len(a), len(b))
        if a[:p] != b[:p]: sys.exit("c beda antar versi " + f)
        J = [x.split(",") for x in open(f).read().split()]; akhir = {}
        for t, i, x in J:
            if float(t) < a[-1][0] - 10: akhir[i] = float(x)
        lewat = {i for t, i, x in J if a[-1][0] - 10 <= float(t) <= a[-1][0]}
        for i, x in akhir.items():
            if i not in lewat and min(abs(x - z) for z in a[-1][1]) > 0.002: sys.exit(f"c tidak mengikuti rencana {f} {i} {x} {a[-1][1]}")
        if min(len({y[1][i] for y in a}) for i in range(6)) < 3: sys.exit("c tidak berubah " + f)
    print("c mengikuti rencana dan sama untuk kedua versi:", len(T), "susunan")
if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("nama"); p.add_argument("--run", type=int, nargs=2, required=True); p.add_argument("--versi", nargs="+", default=["tanpaJaga", "usulan"]); p.add_argument("--paralel", type=int, default=11); p.add_argument("--cek", action="store_true"); o = p.parse_args()
    if o.cek: cek(o.nama, o.run[0]); sys.exit()
    h = main(list(tugas(o.nama, range(o.run[0], o.run[1] + 1), o.versi)), o.paralel); sys.exit(1 if h.get("gagal") else 0)
