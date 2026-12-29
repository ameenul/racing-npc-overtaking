"""python hitung_urutan.py NAMA -> ringkasan per versi dan per urutan start (ukuran sama dengan hitung_padat.py; urut = bagian pasangan beda tingkat yang akhirnya benar)."""
import sys, csv, numpy as np
from hitung_padat import *
MODE_ = ("Arcade", "ArcadePro")
if __name__ == "__main__":
    n = sys.argv[1]; semua = []
    for u in sorted(os.listdir(f"{A}/Data/{n}")):
        R = baca(f"{n}/{u}"); [r.update(urutan=u) for r in R]; semua += R
    with open(f"{A}/Hasil/{n}_ukuran.csv", "w", newline="") as f: w = csv.DictWriter(f, semua[0].keys()); w.writeheader(); w.writerows(semua)
    tabel(semua, "SEMUA")
    for u in sorted({r["urutan"] for r in semua}): tabel([r for r in semua if r["urutan"] == u], u)
    for m in MODE_: tabel([r for r in semua if r["mode"] == m], m)
