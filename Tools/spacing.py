"""Measure live neighbor spacing and consecutive direction reversals in a 2,500-unit trace."""
import struct, sys
import numpy as np
from scipy.spatial import cKDTree

with open(sys.argv[1], 'rb') as f:
    f.read(96**2)
    if '--legacy' not in sys.argv:
        f.read(97**2*4)
    close = reversals = samples = 0
    minimum = 10
    for tick in range(300):
        f.read(96)
        alive, shots = struct.unpack('ii', f.read(8))
        f.read(shots*16)
        rows = np.frombuffer(f.read(50000), dtype='f4').reshape(-1, 5)
        live = rows[:,4].view('i4') == 0
        p = rows[:,:2]
        nearest = cKDTree(p[live]).query(p[live], k=2)[0][:,1]
        minimum = min(minimum, nearest.min())
        samples += alive
        close += (nearest < .8).sum()
        if tick:
            step = p - previous
            if tick > 1:
                reversals += (live & ((step * last).sum(axis=1) < -.0004)).sum()
            last = step
        previous = p
    print('live samples',samples,'minimum',round(minimum,5),'under .8',close,'reversals',reversals)
