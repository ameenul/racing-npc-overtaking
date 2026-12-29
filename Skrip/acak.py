"""python acak.py NAMA --run A B --versi ...  Enam mobil sama, tanpa DDA. c tiap mobil acak saat start, lalu sesekali (tiap 20-60 detik) bergerak 0,1 per detik ke nilai acak baru, tanpa melihat posisi; perubahannya sama persis untuk semua versi (benih = mode, sirkuit, run)."""
import argparse, itertools, random, sys
from jalankan import *
MAKS = {"Arcade": 0.88, "ArcadePro": 0.60}  # dari Hard (0) sampai Easy
def daftar(m, s, r): g = random.Random(f"{m}-{s}-{r}"); return ",".join(f"{g.uniform(0, MAKS[m]):.4f}" for _ in range(6))
def tugas(nama, run, versi):
    for r, m, s, v in itertools.product(run, MODE, range(4), versi):
        d, arg = balapan(nama, v, m, s, r); yield d, arg + ["-daftarC", daftar(m, s, r), "-cUbah", str(MAKS[m])]
if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("nama"); p.add_argument("--run", type=int, nargs=2, required=True); p.add_argument("--versi", nargs="+", default=["tanpaJaga", "usulan"]); p.add_argument("--paralel", type=int, default=11); o = p.parse_args()
    h = main(list(tugas(o.nama, range(o.run[0], o.run[1] + 1), o.versi)), o.paralel); sys.exit(1 if h.get("gagal") else 0)
