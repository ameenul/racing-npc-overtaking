"""Repeat the races of the paper and compare them with the published results.

python Skrip/rerun.py quick    30 races (about 2 minutes)
python Skrip/rerun.py main     2,904 races, 11 starting orders, Tables II to IV (about 2 hours on 16 threads)
python Skrip/rerun.py large    2,560 races, large variation of pace, Table V (about 2 hours)
python Skrip/rerun.py small    2,560 races, small variation of pace, Table V (about 1.5 hours)
Options: --game PATH (test another build, for example Unity_Project/Build/Menu.exe; its races go to Data/build_*), --parallel N (races at the same time). Finished races are skipped, so an interrupted run can be continued.
New races are written to Data/rerun_*; the published files are never changed."""
import argparse, csv, os, sys
import jalankan, urutan, acak, kecil
from jalankan import A
from concurrent.futures import ProcessPoolExecutor
from hitung_padat import ukur
SEMUA = ["dasar", "dasar6", "dasar5", "dasar2", "tanpaJaga", "usulan", "fuzzy", "fuzzy5", "mengalah", "lebar", "garis"]
UKURAN = ("senggol", "keras", "respawn", "salip")
def terbit():
    T = {}
    for f in ("urutan1", "urutan1_satuan", "urutan1_fuzzyasli", "acak1", "kecil1"):
        for r in csv.DictReader(open(f"{A}/Hasil/{f}_ukuran.csv")):
            jenis = "main" if f.startswith("urutan1") else f; T[jenis, r.get("urutan") or "", r["versi"], r["mode"], r["sirkuit"], r["run"]] = tuple(int(r[u]) for u in UKURAN)
    return T
def kunci(d):
    p = os.path.relpath(d, A + "/Data").replace("\\", "/").split("/"); j = p[0].replace("rerun_", "").replace("build_", ""); return (j, p[1] if j == "main" else "", *p[-4:])
if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter); p.add_argument("what", choices=["quick", "main", "large", "small"], nargs="?", default="quick")
    p.add_argument("--parallel", type=int, default=max(1, min(11, (os.cpu_count() or 4) - 3))); p.add_argument("--game"); o = p.parse_args(); N = "rerun"
    if o.game: N = "build"; jalankan.GAME = os.path.abspath(o.game); os.path.isfile(o.game) or sys.exit("No such game: " + o.game)
    V2 = ["tanpaJaga", "usulan"]; t = []
    if o.what == "main": t = list(urutan.tugas(N + "_main", [1, 2, 3], SEMUA))
    if o.what == "large": t = list(acak.tugas(N + "_acak1", range(101, 261), V2))
    if o.what == "small": t = list(kecil.tugas(N + "_kecil1", range(301, 461), V2))
    if o.what == "quick":
        t = [x for x in urutan.tugas(N + "_main", [1], SEMUA, ["332211"]) if "/Jerez/" in x[0]]
        t += [x for x in acak.tugas(N + "_acak1", [101], V2) if "/Mugello/" in x[0]] + [x for x in kecil.tugas(N + "_kecil1", [301], V2) if "/Mandalika/" in x[0]]
    h = jalankan.main(t, o.parallel)
    if h.get("gagal"): sys.exit(f"{h['gagal']} races failed. Run the same command again to repeat only those.")
    with ProcessPoolExecutor(o.parallel) as ex: R = list(ex.map(ukur, [d for d, _ in t], chunksize=2))
    T = terbit(); baru = [(kunci(d), tuple(int(r[u]) for u in UKURAN)) for (d, _), r in zip(t, R)]; sama = [T[k] == u for k, u in baru]
    print(f"\n{'version':10} {'races':>5} {'contacts now':>12} {'published':>9} {'identical races':>15}")
    for v in SEMUA:
        q = [(k, u, s) for (k, u), s in zip(baru, sama) if k[2] == v]
        if q: print(f"{v:10} {len(q):5} {sum(u[0] for _, u, _ in q):12} {sum(T[k][0] for k, _, _ in q):9} {sum(s for *_, s in q):15}")
    print(f"\n{sum(sama)} of {len(sama)} races are identical to the published ones (contacts, hard contacts, respawns, and overtakes).")
    for (k, u), s in zip(baru, sama):
        if not s: print("different:", *k, "now", u, "published", T[k])
    sys.exit(0 if all(sama) else 1)
