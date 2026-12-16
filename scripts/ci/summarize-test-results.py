#!/usr/bin/env python3
"""Summarize TRX results and fail on missing result files or failed tests."""
from __future__ import annotations

import os
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RESULTS = ROOT / "test-results"
REQUIRED = {
    "Unit": RESULTS / "unit-tests" / "unit-tests.trx",
    "Integration": RESULTS / "integration-tests" / "integration-tests.trx",
    "API automation": RESULTS / "api-tests" / "api-tests.trx",
    "Playwright UI": RESULTS / "playwright" / "playwright-tests.trx",
}


def read_counts(path: Path) -> dict[str, int]:
    root = ET.parse(path).getroot()
    outcomes = [node.attrib.get("outcome", "Unknown") for node in root.iter() if node.tag.rsplit("}", 1)[-1] == "UnitTestResult"]
    if not outcomes:
        raise ValueError(f"No test outcomes were found in {path.relative_to(ROOT)}")
    counts = {"passed": 0, "failed": 0, "skipped": 0, "other": 0}
    for outcome in outcomes:
        normalized = outcome.casefold()
        if normalized == "passed":
            counts["passed"] += 1
        elif normalized in {"failed", "error", "timeout", "aborted"}:
            counts["failed"] += 1
        elif normalized in {"notexecuted", "skipped", "inconclusive", "warning", "notrunnable"}:
            counts["skipped"] += 1
        else:
            counts["other"] += 1
    return counts


def main() -> int:
    rows: list[tuple[str, dict[str, int], Path]] = []
    errors: list[str] = []
    for category, path in REQUIRED.items():
        if not path.is_file():
            errors.append(f"Missing required {category} TRX: {path.relative_to(ROOT)}")
            continue
        try:
            rows.append((category, read_counts(path), path))
        except (ET.ParseError, OSError, ValueError) as exc:
            errors.append(f"Could not read {path.relative_to(ROOT)}: {exc}")

    lines = ["# CI test results", "", "| Category | Passed | Failed | Skipped | Other |", "|---|---:|---:|---:|---:|"]
    totals = {key: 0 for key in ("passed", "failed", "skipped", "other")}
    for category, counts, _ in rows:
        lines.append(f"| {category} | {counts['passed']} | {counts['failed']} | {counts['skipped']} | {counts['other']} |")
        for key in totals:
            totals[key] += counts[key]
    lines.extend([
        "",
        f"**Total:** {totals['passed']} passed, {totals['failed']} failed, {totals['skipped']} skipped, {totals['other']} other.",
        "",
        "Skipped tests are reported separately and are not counted as passed.",
    ])
    summary = "\n".join(lines) + "\n"
    RESULTS.mkdir(parents=True, exist_ok=True)
    (RESULTS / "summary.md").write_text(summary, encoding="utf-8")
    github_summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if github_summary:
        with open(github_summary, "a", encoding="utf-8") as stream:
            stream.write(summary)
    print(summary, end="")
    for error in errors:
        print(f"ERROR: {error}", file=sys.stderr)
    if totals["failed"] or totals["other"]:
        errors.append("One or more test cases did not pass.")
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
