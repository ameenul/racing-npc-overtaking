"""python goyang.py NAMA -> variasi waktu lap mobil yang sama (CV persen, lap 2 dst.), median semua mobil, versi usulan."""
import csv, glob, os, statistics as st, sys, collections
A = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
for n in sys.argv[1:]:
    V = []
    for f in glob.glob(f"{A}/Data/{n}/**/usulan/*/*/run*/events.csv", recursive=True):
        L = collections.defaultdict(list)
        for r in csv.DictReader(open(f)):
            if r["type"] == "lap" and int(r["other"]) > 1: L[r["car"]].append(float(r["value"]))
        V += [100 * st.stdev(x) / st.mean(x) for x in L.values() if len(x) >= 3]
    print(n, "mobil", len(V), f"CV median {st.median(V):.2f}% (kuartil {st.quantiles(V, n=4)[0]:.2f}-{st.quantiles(V, n=4)[2]:.2f})")
