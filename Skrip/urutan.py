"""python urutan.py NAMA --run ... --versi ... [--urutan ...]  Enam mobil sama, tanpa DDA, hanya urutan start yang beda. 3 = Easy, 2 = Medium, 1 = Hard; angka paling kiri start paling depan."""
import argparse, itertools, sys
from jalankan import *
URUTAN = ["321321", "332211", "333311", "222211", "212121", "313131", "323232", "333222", "111111", "222222", "333333"]
C = {"Arcade": {"3": 0.88, "2": 0.835, "1": 0.0}, "ArcadePro": {"3": 0.60, "2": 0.45, "1": 0.0}}  # sama dengan Easy, Medium, Hard di game
def tugas(nama, run, versi, urutan=URUTAN):
    for r, u, m, s, v in itertools.product(run, urutan, MODE, range(4), versi):
        d, arg = balapan(f"{nama}/{u}", v, m, s, r); yield d, arg + ["-daftarC", ",".join(str(C[m][x]) for x in u)]
if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("nama"); p.add_argument("--run", type=int, nargs="+", required=True); p.add_argument("--versi", nargs="+", required=True); p.add_argument("--urutan", nargs="+", default=URUTAN); p.add_argument("--paralel", type=int, default=11); o = p.parse_args()
    h = main(list(tugas(o.nama, o.run, o.versi, o.urutan)), o.paralel); sys.exit(1 if h.get("gagal") else 0)
