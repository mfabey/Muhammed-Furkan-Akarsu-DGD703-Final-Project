#!/usr/bin/env python3
"""Checks the course naming rules for the Unity project. Prints every violation and exits with 1 if there is any.

Rules checked under Assets/ (third-party plugin folders are skipped):
  1. File and folder names: ASCII only, no spaces, PascalCase (underscore-separated parts like UI_Button_Play are fine).
  2. C# files: exactly one top-level type per file, and the file name equals the type name.
  3. Scenes and UI prefabs: no default object names such as "GameObject", "Button (3)" or "Image (1)", no spaces.
"""
import os
import re
import sys

# Usage: python3 Tools/check_naming.py [path to an Assets folder]
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets")
SKIP_FOLDERS = ("Plugins", "TextMesh Pro")
NAME_PART = re.compile(r"^[A-Z0-9][A-Za-z0-9]*$")
TYPE_DECLARATION = re.compile(r"^    (?:\[[^\]]*\]\s*)*(?:(?:public|internal|static|abstract|sealed|partial)\s+)*(class|struct|enum|interface)\s+([A-Za-z_]\w*)", re.M)
DEFAULT_OBJECT = re.compile(
    r"^(GameObject|Button|Image|RawImage|Text|Panel|Slider|Toggle|Canvas|Scrollbar|Dropdown|InputField|Cube|Sphere|Capsule|Cylinder|Plane|Quad|Empty|New .*)( \(\d+\))?$|.* \(\d+\)$")
OBJECT_NAME = re.compile(r"^\s*m_Name: (.+)$")
OVERRIDE_NAME = re.compile(r"propertyPath: m_Name\s*\n\s*value: (.+)")


def check_file_name(path, problems):
    name = os.path.basename(path)
    stem = name[:-5] if name.endswith(".meta") else name
    stem = stem.split(".")[0]
    if not name.isascii():
        problems.append(f"non-ASCII name: {path}")
    elif " " in name:
        problems.append(f"space in name: {path}")
    elif not all(NAME_PART.match(part) for part in stem.split("_")):
        problems.append(f"not PascalCase: {path}")


def check_script(path, problems):
    with open(path, encoding="utf-8") as handle:
        text = handle.read()
    types = [match.group(2) for match in TYPE_DECLARATION.finditer(text)]
    if "namespace" not in text:
        types = re.findall(r"^(?:public\s+|static\s+|abstract\s+|sealed\s+|partial\s+)*(?:class|struct|enum|interface)\s+(\w+)", text, re.M)
    expected = os.path.splitext(os.path.basename(path))[0]
    if len(types) != 1:
        problems.append(f"{len(types)} top-level types in {path}: {', '.join(types)}")
    elif types[0] != expected:
        problems.append(f"file name and type name differ: {path} declares {types[0]}")


def check_hierarchy(path, problems, strict):
    with open(path, encoding="utf-8") as handle:
        text = handle.read()
    names = [match.group(1).strip() for match in map(OBJECT_NAME.match, text.split("\n")) if match]
    names += [name.strip() for name in OVERRIDE_NAME.findall(text)]
    for name in sorted(set(names)):
        if DEFAULT_OBJECT.match(name):
            problems.append(f"default object name '{name}' in {path}")
        elif strict and (" " in name or not name.isascii()):
            problems.append(f"object name with space or non-ASCII character '{name}' in {path}")


def main():
    problems = []
    counts = {"names": 0, "scripts": 0, "hierarchies": 0}
    for folder, subfolders, files in os.walk(ROOT):
        subfolders[:] = [sub for sub in subfolders if not (folder == ROOT and sub in SKIP_FOLDERS)]
        relative = os.path.relpath(folder, os.path.dirname(ROOT))
        for name in subfolders + files:
            if name == ".DS_Store" or (folder == ROOT and name[:-5] in SKIP_FOLDERS):
                continue
            path = os.path.join(relative, name)
            counts["names"] += 1
            check_file_name(path, problems)
            full = os.path.join(folder, name)
            if name.endswith(".cs"):
                counts["scripts"] += 1
                check_script(full, problems)
            elif name.endswith(".unity") or name.endswith(".prefab"):
                counts["hierarchies"] += 1
                check_hierarchy(full, problems, strict=name.endswith(".unity") or "UI" in relative.split(os.sep))
    for problem in problems:
        print("VIOLATION  " + problem)
    print(f"checked {counts['names']} names, {counts['scripts']} scripts, {counts['hierarchies']} scenes/prefabs: {len(problems)} violation(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
