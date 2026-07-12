from __future__ import annotations

import subprocess
import tempfile
import unittest
from pathlib import Path

from validate_asset_policy import (
    EXPECTED_LEGACY_POINTER,
    LEGACY_LFS_PATH,
    MAX_BLOB_SIZE,
    validate_tree,
)


class AssetPolicyTest(unittest.TestCase):
    def create_repo(
        self,
        *,
        files: dict[str, bytes] | None = None,
        legacy_pointer: bytes = EXPECTED_LEGACY_POINTER,
        extra_attributes: str = "",
    ) -> tuple[tempfile.TemporaryDirectory[str], Path]:
        temporary_directory = tempfile.TemporaryDirectory()
        repo = Path(temporary_directory.name)
        self.run_git(repo, "init", "--quiet")
        self.run_git(repo, "config", "user.email", "asset-policy@example.invalid")
        self.run_git(repo, "config", "user.name", "Asset Policy Test")

        attributes = (
            "[attr]lfs filter=lfs diff=lfs merge=lfs -text\n"
            f"{LEGACY_LFS_PATH} lfs\n"
            f"{extra_attributes}"
        )
        self.write(repo, ".gitattributes", attributes.encode("utf-8"))
        self.write(repo, LEGACY_LFS_PATH, legacy_pointer)
        for path, content in (files or {}).items():
            self.write(repo, path, content)

        self.run_git(repo, "add", "--all")
        self.run_git(repo, "commit", "--quiet", "-m", "fixture")
        return temporary_directory, repo

    @staticmethod
    def run_git(repo: Path, *args: str) -> None:
        subprocess.run(
            ["git", "-C", str(repo), *args],
            check=True,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
        )

    @staticmethod
    def write(repo: Path, relative_path: str, content: bytes) -> None:
        path = repo / relative_path
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)

    def test_exactly_five_mib_is_allowed(self) -> None:
        temporary_directory, repo = self.create_repo(files={"exact.bin": b"x" * MAX_BLOB_SIZE})
        self.addCleanup(temporary_directory.cleanup)
        errors, _ = validate_tree(repo)
        self.assertEqual([], errors)

    def test_one_byte_over_five_mib_is_rejected(self) -> None:
        temporary_directory, repo = self.create_repo(
            files={"too-large.bin": b"x" * (MAX_BLOB_SIZE + 1)}
        )
        self.addCleanup(temporary_directory.cleanup)
        errors, _ = validate_tree(repo)
        self.assertTrue(any("too-large.bin: Git blob is" in error for error in errors))

    def test_unexpected_lfs_pointer_is_rejected(self) -> None:
        temporary_directory, repo = self.create_repo(
            files={"small.fbx": EXPECTED_LEGACY_POINTER}
        )
        self.addCleanup(temporary_directory.cleanup)
        errors, _ = validate_tree(repo)
        self.assertIn("small.fbx: new Git LFS pointers are prohibited", errors)

    def test_modified_legacy_pointer_is_rejected(self) -> None:
        temporary_directory, repo = self.create_repo(
            legacy_pointer=EXPECTED_LEGACY_POINTER.replace(b"size 134676766", b"size 134676767")
        )
        self.addCleanup(temporary_directory.cleanup)
        errors, _ = validate_tree(repo)
        self.assertTrue(any("does not match the approved OID and size" in error for error in errors))

    def test_extension_wide_lfs_rule_is_rejected(self) -> None:
        temporary_directory, repo = self.create_repo(extra_attributes="*.fbx lfs\n")
        self.addCleanup(temporary_directory.cleanup)
        errors, _ = validate_tree(repo)
        self.assertTrue(any("unsupported Git LFS attribute rule" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
