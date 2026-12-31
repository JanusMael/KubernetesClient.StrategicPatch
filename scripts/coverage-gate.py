#!/usr/bin/env python3
"""Fails when the tests cover less of the code than the gate asks for.

Each test project writes a coverage report of its own, and `dotnet test` may leave the same report in two places.
All of them count together: a line is covered when any test project ran it.

    python3 scripts/coverage-gate.py <results folder> <percent>
"""
import pathlib
import sys
import xml.etree.ElementTree as ET


def main() -> int:
    results, gate = pathlib.Path(sys.argv[1]), float(sys.argv[2])
    lines: dict[tuple[str, str, str], bool] = {}
    reports = sorted(results.rglob("coverage.cobertura.xml"))
    for report in reports:
        for package in ET.parse(report).getroot().iter("package"):
            for cls in package.iter("class"):
                # A file's path may be cut at a different folder in each report; its name and package are the same.
                file = cls.get("filename", "").replace("\\", "/").rsplit("/", 1)[-1]
                for line in cls.iterfind("lines/line"):
                    key = (package.get("name", ""), file, line.get("number", ""))
                    lines[key] = lines.get(key, False) or int(line.get("hits", "0")) > 0

    if not lines:
        print(f"::error::No coverage report with lines in it under '{results}'.")
        return 1

    by_package: dict[str, list[bool]] = {}
    for (package, _, _), covered in lines.items():
        by_package.setdefault(package, []).append(covered)
    for package, covered in sorted(by_package.items()):
        print(f"  {package}: {sum(covered)} of {len(covered)} lines, {100 * sum(covered) / len(covered):.2f}%")

    percent = 100 * sum(lines.values()) / len(lines)
    print(f"Line coverage over {len(reports)} reports: {percent:.2f}%")
    if percent < gate:
        print(f"::error::Coverage {percent:.2f}% is below the {gate:.2f}% gate.")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
