"""Build a revisioned offline cache, limited to the game's own static files."""
import hashlib, json
from pathlib import Path

root = Path('docs')
files = ['index.html','game.js','world.js','game.css','lib/three.js','icon.svg','icon.png','game.webmanifest']
files += sorted(str(p.relative_to(root)) for p in (root/'_framework').iterdir() if p.is_file())
digest = hashlib.sha256()
for name in files:
    digest.update(name.encode())
    digest.update((root/name).read_bytes())
source = Path('Web/worker.js').read_text()
digest.update(source.encode())
(root/'offline.js').write_text('const revision="'+digest.hexdigest()[:16]+'"\nconst assets='+json.dumps(files)+'\n'+source)
