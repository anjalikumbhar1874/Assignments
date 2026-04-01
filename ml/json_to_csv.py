#!/usr/bin/env python3
"""
Simple JSON -> CSV converter for SmartTask dataset.

Usage:
    python json_to_csv.py --input /path/to/tasks.json --output /path/to/dataset.csv

If --input is omitted the script will try to locate the console app tasks.json relative to this script.
"""
import argparse
import csv
import json
from datetime import datetime
from pathlib import Path
from typing import Any, Dict, List, Optional


def parse_args():
    parser = argparse.ArgumentParser(description="Convert SmartTask tasks.json to a CSV dataset for ML.")
    parser.add_argument("--input", "-i", type=str, default=None, help="Path to tasks.json (input)")
    parser.add_argument("--output", "-o", type=str, default=None, help="Path to output CSV file")
    return parser.parse_args()


def safe_get(d: Dict[str, Any], key: str) -> Optional[Any]:
    return d.get(key) if key in d else None


def to_day_of_week(dt_str: Optional[str]) -> Optional[str]:
    if not dt_str:
        return None
    try:
        # Try parsing ISO format
        dt = datetime.fromisoformat(dt_str.replace('Z', '+00:00'))
        return dt.strftime('%A')
    except Exception:
        return None


def normalize_bool(v: Optional[bool]) -> Optional[int]:
    if v is None:
        return None
    return 1 if v else 0


def convert(input_path: Path, output_path: Path):
    if not input_path.exists():
        raise FileNotFoundError(f"Input file not found: {input_path}")

    with input_path.open("r", encoding="utf-8") as f:
        data = json.load(f)

    if not isinstance(data, list):
        raise ValueError("Expected JSON array in tasks.json")

    rows: List[Dict[str, Any]] = []

    for item in data:
        # Extract fields
        category = safe_get(item, "Category") or safe_get(item, "category") or ""
        estimated = safe_get(item, "EstimatedDurationMinutes")
        actual = safe_get(item, "ActualDurationMinutes")
        completed = safe_get(item, "IsCompleted")
        priority = safe_get(item, "Priority")
        created = safe_get(item, "CreatedDate") or safe_get(item, "createdDate")
        delay = safe_get(item, "DelayDays")

        row = {
            "Id": safe_get(item, "Id"),
            "Title": safe_get(item, "Title"),
            "TaskCategory": category,
            "EstimatedDuration": estimated if estimated is not None else "",
            "ActualDuration": actual if actual is not None else "",
            "CompletionStatus": normalize_bool(completed) if completed is not None else "",
            "Priority": priority if priority is not None else "",
            "DayOfWeekCreated": to_day_of_week(created) or "",
            "Delay": delay if delay is not None else "",
        }
        rows.append(row)

    # Ensure output directory exists
    output_path.parent.mkdir(parents=True, exist_ok=True)

    fieldnames = [
        "Id",
        "Title",
        "TaskCategory",
        "EstimatedDuration",
        "ActualDuration",
        "CompletionStatus",
        "Priority",
        "DayOfWeekCreated",
        "Delay",
    ]

    with output_path.open("w", encoding="utf-8", newline="") as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames)
        writer.writeheader()
        for r in rows:
            writer.writerow(r)

    print(f"Wrote {len(rows)} rows to {output_path}")


def main():
    args = parse_args()

    # Default input: assume repo layout where ml/ sits next to SmartTask.ConsoleApp/
    script_dir = Path(__file__).resolve().parent
    default_input = script_dir.parent / "SmartTask.ConsoleApp" / "tasks.json"
    input_path = Path(args.input) if args.input else default_input

    default_output = script_dir / "dataset.csv"
    output_path = Path(args.output) if args.output else default_output

    try:
        convert(input_path, output_path)
    except Exception as e:
        print(f"Error: {e}")
        raise


if __name__ == "__main__":
    main()
