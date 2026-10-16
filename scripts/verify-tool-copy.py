"""Verify a stable, complete cache copy before switching a local tools junction."""
import hashlib
from pathlib import Path
import sys


def inventory(root):
    return {path.relative_to(root): (path.stat().st_size, path.stat().st_mtime_ns)
            for path in root.rglob("*") if path.is_file()}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").digest() if hasattr(hashlib, "file_digest") else fallback_digest(stream)


def fallback_digest(stream):
    value = hashlib.sha256()
    for chunk in iter(lambda: stream.read(1024 * 1024), b""):
        value.update(chunk)
    return value.digest()


if __name__ == "__main__":
    source, destination = map(lambda value: Path(value).resolve(strict=True), sys.argv[1:])
    source_before, copied_before = inventory(source), inventory(destination)
    if source_before.keys() != copied_before.keys():
        raise SystemExit("File sets differ; original tools retained. Stop installations and retry migration.")
    for relative, (size, _) in source_before.items():
        if copied_before[relative][0] != size or digest(source / relative) != digest(destination / relative):
            raise SystemExit(f"Copy mismatch: {relative}; original tools retained.")
    if inventory(source) != source_before or inventory(destination) != copied_before:
        raise SystemExit("Files changed during verification; original tools retained. Stop installations and retry.")
    print(f"SHA256 and stable file sets verified: {len(source_before)} files")
