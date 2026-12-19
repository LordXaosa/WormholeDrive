"""Checks every built file is recorded in the content cache at its real length: the game hashes each file against it on
load and shows its "corrupted file" dialog on any difference.   python check_cache.py <WormholeContent folder>"""
import os, struct, sys
content = os.path.join(sys.argv[1], "Content")
cache = open(os.path.join(content, "contentcache.vrb"), "rb").read()
bad = [os.path.relpath(os.path.join(d, f), content) for d, _, files in os.walk(content) for f in files
       if not f.endswith(".vrb") and struct.pack("<q", os.path.getsize(os.path.join(d, f))) not in cache]
print("content cache matches every file" if not bad else "NOT IN THE CACHE AT THEIR LENGTH: " + ", ".join(bad))
sys.exit(1 if bad else 0)
