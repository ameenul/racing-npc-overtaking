"""python kurva.py -> satu mobil sendirian di beberapa nilai c; menulis Hasil/kurva_c.csv: berapa persen lap lebih lambat dari c = 0 (rata-rata 4 sirkuit)."""
import csv, statistics as st
from jalankan import *
C = {"Arcade": [0, .3, .5, .64, .72, .79, .835, .86, .88, .90], "ArcadePro": [0, .1, .2, .3, .4, .45, .5, .55, .6, .65]}
if __name__ == "__main__":
    D = {(m, s, c): f"{A}/Data/kurva/{m}/{SIRKUIT[s]}/c{c:.3f}" for m in C for s in range(4) for c in C[m]}
    h = main([(d, ["-solo", "-versi", "usulan", "-mode", str(MODE[m]), "-kondisi", "Hard", "-c1", str(c), "-c2", "0", "-sirkuit", str(s), "-run", "1", "-lap", "3"]) for (m, s, c), d in D.items()], 3)
    if h.get("gagal"): sys.exit(1)
    L = {k: st.mean(float(r["value"]) for r in csv.DictReader(open(d + "/events.csv")) if r["type"] == "lap" and int(r["other"]) > 1) for k, d in D.items()}
    with open(A + "/Hasil/kurva_c.csv", "w", newline="") as f:
        w = csv.writer(f); w.writerow(["mode", "c", "persen_lebih_lambat", *SIRKUIT])
        for m in C:
            for c in C[m]: q = [100 * (L[m, s, c] / L[m, s, 0] - 1) for s in range(4)]; w.writerow([m, c, f"{st.mean(q):.3f}", *(f"{x:.2f}" for x in q)])
