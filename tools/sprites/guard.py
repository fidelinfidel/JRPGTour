"""Never overwrite a file someone edited by hand.

Every file the sprite tools write is recorded with its SHA-256 in
art/sprites/generated.json. Before writing again, the file on disk must still
match that record. If it was edited (or was never written by these tools) the
write is refused, so hand edits in Aseprite or on an exported PNG are safe.
"""
import hashlib
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RECORD = os.path.join(ROOT, "art", "sprites", "generated.json")


def _key(path):
    return os.path.relpath(os.path.abspath(path), ROOT).replace("\\", "/")


def _sha(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def _load():
    if os.path.exists(RECORD):
        with open(RECORD) as f:
            return json.load(f)
    return {}


def check_writable(path):
    """Exit with a message if path exists and isn't the file these tools last wrote."""
    if not os.path.exists(path):
        return
    rec = _load().get(_key(path))
    if rec != _sha(path):
        why = "was edited since it was generated" if rec else "was not written by these tools"
        sys.exit(f"Refusing to overwrite {_key(path)}: it {why}. "
                 f"Write to a new file (--out) or move it aside first.")


def record(path):
    data = _load()
    data[_key(path)] = _sha(path)
    os.makedirs(os.path.dirname(RECORD), exist_ok=True)
    with open(RECORD, "w") as f:
        json.dump(data, f, indent=1, sort_keys=True)
