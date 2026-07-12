#!/usr/bin/env python3
"""Validate repository-wide file-size and Git LFS policy for a Git tree."""

from __future__ import annotations

import argparse
import subprocess
import sys
from dataclasses import dataclass
from pathlib import Path


MAX_BLOB_SIZE = 5 * 1024 * 1024
LEGACY_LFS_PATH = "Assets/Project/Resources/PauseAudio/pause_bgm.wav"
LEGACY_LFS_OID = "b62730d671dbd018103ff6bc1cd2938505d33a73366c43536f0449ed906f3920"
LEGACY_LFS_SIZE = 134676766
LFS_VERSION_LINE = b"version https://git-lfs.github.com/spec/v1\n"
EXPECTED_LEGACY_POINTER = (
    LFS_VERSION_LINE
    + f"oid sha256:{LEGACY_LFS_OID}\n".encode("ascii")
    + f"size {LEGACY_LFS_SIZE}\n".encode("ascii")
)
ALLOWED_LFS_MACRO = ("[attr]lfs", "filter=lfs", "diff=lfs", "merge=lfs", "-text")
ALLOWED_LFS_RULE = (LEGACY_LFS_PATH, "lfs")


@dataclass(frozen=True)
class Blob:
    oid: str
    size: int
    path: str


def run_git(repo: Path, *args: str) -> bytes:
    result = subprocess.run(
        ["git", "-C", str(repo), *args],
        check=False,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
    )
    if result.returncode != 0:
        stderr = result.stderr.decode("utf-8", errors="replace").strip()
        raise RuntimeError(f"git {' '.join(args)} failed: {stderr}")
    return result.stdout


def list_blobs(repo: Path, tree: str) -> list[Blob]:
    output = run_git(repo, "ls-tree", "-r", "-l", "-z", "--full-tree", tree)
    blobs: list[Blob] = []
    for record in output.split(b"\0"):
        if not record:
            continue
        metadata, raw_path = record.split(b"\t", 1)
        _mode, object_type, raw_oid, raw_size = metadata.split(maxsplit=3)
        if object_type != b"blob":
            continue
        blobs.append(
            Blob(
                oid=raw_oid.decode("ascii"),
                size=int(raw_size),
                path=raw_path.decode("utf-8", errors="surrogateescape"),
            )
        )
    return blobs


def read_blob(repo: Path, oid: str) -> bytes:
    return run_git(repo, "cat-file", "blob", oid)


def validate_attributes(path: str, content: bytes) -> list[str]:
    errors: list[str] = []
    text = content.decode("utf-8", errors="replace")
    for line_number, raw_line in enumerate(text.splitlines(), start=1):
        line = raw_line.strip()
        if not line or line.startswith("#"):
            continue
        tokens = tuple(line.split())
        attributes = tokens[1:]
        uses_lfs = any(
            token == "lfs" or token in {"filter=lfs", "diff=lfs", "merge=lfs"}
            for token in attributes
        )
        if not uses_lfs:
            continue
        if path == ".gitattributes" and tokens in {ALLOWED_LFS_MACRO, ALLOWED_LFS_RULE}:
            continue
        errors.append(f"{path}:{line_number}: unsupported Git LFS attribute rule: {line}")
    return errors


def validate_tree(repo: Path, tree: str = "HEAD") -> tuple[list[str], int]:
    errors: list[str] = []
    blobs = list_blobs(repo, tree)
    legacy_found = False

    for blob in blobs:
        if blob.size > MAX_BLOB_SIZE:
            errors.append(
                f"{blob.path}: Git blob is {blob.size} bytes; maximum is {MAX_BLOB_SIZE} bytes"
            )
            continue

        content = read_blob(repo, blob.oid)

        if blob.path == LEGACY_LFS_PATH:
            legacy_found = True
            if content != EXPECTED_LEGACY_POINTER:
                errors.append(
                    f"{blob.path}: legacy Git LFS pointer does not match the approved OID and size"
                )
        elif content.startswith(LFS_VERSION_LINE):
            errors.append(f"{blob.path}: new Git LFS pointers are prohibited")

        if blob.path == ".gitattributes" or blob.path.endswith("/.gitattributes"):
            errors.extend(validate_attributes(blob.path, content))

    if not legacy_found:
        errors.append(f"{LEGACY_LFS_PATH}: approved legacy Git LFS pointer is missing")

    return errors, len(blobs)


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=Path.cwd(), help="Git repository path")
    parser.add_argument("--tree", default="HEAD", help="Git tree-ish to validate")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    try:
        errors, blob_count = validate_tree(args.repo.resolve(), args.tree)
    except (OSError, RuntimeError, ValueError) as exc:
        print(f"Asset policy validation failed to run: {exc}", file=sys.stderr)
        return 2

    if errors:
        print("Asset policy validation failed:", file=sys.stderr)
        for error in errors:
            print(f"  - {error}", file=sys.stderr)
        return 1

    print(
        f"Asset policy validation passed: {blob_count} blobs, "
        f"maximum {MAX_BLOB_SIZE} bytes, one pinned legacy LFS pointer."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
