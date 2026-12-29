"""python jalankan.py NAMA [--run 1 2 3] [--versi ...]  Balapan tingkat: 2 Easy di depan, 2 Medium, 2 Hard di belakang, tanpa DDA. Yang sudah lengkap dilewati."""
import argparse, itertools, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
A = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")); SIRKUIT = ["Sachsenring", "Mugello", "Mandalika", "Jerez"]; MODE = {"Arcade": 0, "ArcadePro": 5}
VERSI = ["dasar", "dasar2", "dasar5", "dasar6", "fuzzy", "tanpaJaga", "usulan", "mengalah", "lebar", "garis"]
def main(tugas, paralel=10):
    def satu(x):
        d, arg = x
        if os.path.exists(d + "/info.txt"): return "ada"
        os.makedirs(d, exist_ok=True); log = d + "/log.txt"
        try: subprocess.run([A + "/Game/Menu.exe", "-simulasi", "-keluar", d, *arg, "-batchmode", "-nographics", "-logFile", log], timeout=300, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        except subprocess.TimeoutExpired: pass
        isi = open(log, encoding="utf-8", errors="ignore").read() if os.path.exists(log) else "Exception"
        if not os.path.exists(d + "/info.txt") or "Exception" in isi: print("GAGAL", d, flush=True); return "gagal"
        os.remove(log); return "baru"
    t0 = time.time(); h = {}
    with ThreadPoolExecutor(paralel) as ex:
        for i, r in enumerate(ex.map(satu, tugas), 1):
            h[r] = h.get(r, 0) + 1
            if i % 20 == 0 or i == len(tugas): print(f"{i}/{len(tugas)} {time.time()-t0:.0f} dtk {h}", flush=True)
    return h
def balapan(nama, v, m, s, r): return (f"{A}/Data/{nama}/{v}/{m}/{SIRKUIT[s]}/run{r:02d}", ["-tingkat", "-startBelakang", "-versi", v, "-mode", str(MODE[m]), "-kondisi", "Hard", "-c1", "0", "-c2", "0", "-sirkuit", str(s), "-run", str(r), "-lap", "5"])
if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("nama"); p.add_argument("--run", type=int, nargs="+", default=[1, 2, 3]); p.add_argument("--versi", nargs="+", default=VERSI)
    p.add_argument("--mode", nargs="+", default=list(MODE)); p.add_argument("--sirkuit", type=int, nargs="+", default=[0, 1, 2, 3]); p.add_argument("--paralel", type=int, default=10); o = p.parse_args()
    h = main([balapan(o.nama, v, m, s, r) for r, m, s, v in itertools.product(o.run, o.mode, o.sirkuit, o.versi)], o.paralel); sys.exit(1 if h.get("gagal") else 0)
