"""Makes a numbered playtest build of the game.

    python tools/build.py            # next patch version: 0.1.0 -> 0.1.1
    python tools/build.py minor      # 0.1.1 -> 0.2.0
    python tools/build.py major      # 0.2.0 -> 1.0.0
    python tools/build.py 0.3.0      # an exact version

What it does, in order:
  1. Refuses to run if there are uncommitted changes to tracked files, so every build matches a commit.
  2. Writes the new version into project.godot (shown on the title screen) and the Windows preset
     (shown in the exe's file properties).
  3. Exports the "Windows Desktop" preset as a release build into Build/JRPGTour-v<version>/,
     with CHANGES.txt listing the commits since the last build.
  4. Commits the version bump as "Release v<version>", tags it v<version>, and zips the folder to
     Build/JRPGTour-v<version>.zip, ready to send to playtesters.
If the export fails, the version files are put back and nothing is committed or tagged.
Nothing is pushed: run `git push --follow-tags` to share the release commit and tag.

Set GODOT to the Godot console exe if it isn't at the default path below.
"""
import os
import re
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GODOT = os.environ.get(
    "GODOT", r"D:\Godot\Godot_v4.6.2-stable_mono_win64\Godot_v4.6.2-stable_mono_win64_console.exe")
PRESET = "Windows Desktop"
EXE_NAME = "JRPG Tour - Cracen's Bizarre Adventure.exe"
VERSIONED_FILES = ["project.godot", "export_presets.cfg"]


def git(*args, check=True):
    return subprocess.run(["git", *args], cwd=ROOT, check=check, capture_output=True, text=True).stdout.strip()


def read(path):
    with open(os.path.join(ROOT, path), encoding="utf-8") as f:
        return f.read()


def write(path, text):
    with open(os.path.join(ROOT, path), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def current_version():
    m = re.search(r'^config/version="([^"]*)"', read("project.godot"), re.M)
    return m.group(1) if m else "0.0.0"


def next_version(current, arg):
    if re.fullmatch(r"\d+\.\d+\.\d+", arg):
        return arg
    major, minor, patch = (int(n) for n in current.split("."))
    if current == "0.0.0":
        return "0.1.0"  # the first build
    if arg == "major":
        return f"{major + 1}.0.0"
    if arg == "minor":
        return f"{major}.{minor + 1}.0"
    if arg == "patch":
        return f"{major}.{minor}.{patch + 1}"
    sys.exit(f"Unknown version step '{arg}': use patch, minor, major or a number like 0.3.0")


def set_version(version):
    project = read("project.godot")
    if re.search(r"^config/version=", project, re.M):
        project = re.sub(r'^config/version="[^"]*"', f'config/version="{version}"', project, flags=re.M)
    else:
        project = re.sub(r'^(config/name="[^"]*")$', rf'\1\nconfig/version="{version}"', project, count=1, flags=re.M)
    write("project.godot", project)
    presets = read("export_presets.cfg")
    for key in ("file_version", "product_version"):  # Windows wants four parts
        presets = re.sub(rf'^application/{key}="[^"]*"', f'application/{key}="{version}.0"', presets, flags=re.M)
    write("export_presets.cfg", presets)


def changes_since_last_build():
    last = git("describe", "--tags", "--abbrev=0", "--match", "v*", check=False)
    span = f"{last}..HEAD" if last else "HEAD"
    log = git("log", span, "--no-merges", "--pretty=- %s")
    lines = [l for l in log.splitlines() if not l.startswith("- Release v")]
    return last, lines


def main():
    arg = sys.argv[1] if len(sys.argv) > 1 else "patch"
    if git("status", "--porcelain", "--untracked-files=no"):
        sys.exit("There are uncommitted changes. Commit or stash them first so the build matches a commit.")
    old = current_version()
    version = next_version(old, arg)
    tag = f"v{version}"
    if git("tag", "--list", tag):
        sys.exit(f"Tag {tag} already exists.")

    out_dir = os.path.join(ROOT, "Build", f"JRPGTour-{tag}")
    if os.path.exists(out_dir):
        shutil.rmtree(out_dir)
    os.makedirs(out_dir)
    last, changes = changes_since_last_build()

    print(f"Building {tag} (was {old})...")
    set_version(version)
    result = subprocess.run(
        [GODOT, "--headless", "--path", ROOT, "--export-release", PRESET, os.path.join(out_dir, EXE_NAME)],
        capture_output=True, text=True)
    if result.returncode != 0 or not os.path.exists(os.path.join(out_dir, EXE_NAME)):
        git("checkout", "--", *VERSIONED_FILES)
        print(result.stdout[-3000:], result.stderr[-3000:], sep="\n")
        sys.exit(f"Export failed (exit {result.returncode}). Version files put back; nothing committed.")

    with open(os.path.join(out_dir, "CHANGES.txt"), "w", encoding="utf-8") as f:
        f.write(f"JRPG Tour {tag}\n")
        f.write(f"Changes since {last}:\n" if last else "Everything so far:\n")
        f.write("\n".join(changes) + "\n")

    git("add", *VERSIONED_FILES)
    git("commit", "-m", f"Release {tag}")
    git("tag", "-a", tag, "-m", f"Playtest build {tag}")
    zip_path = shutil.make_archive(out_dir, "zip", os.path.dirname(out_dir), os.path.basename(out_dir))
    size = os.path.getsize(zip_path) / 1024 / 1024
    print(f"Built {tag}: {zip_path} ({size:.0f} MB)")
    print("Tagged locally. To share the release commit and tag: git push --follow-tags")


if __name__ == "__main__":
    main()
