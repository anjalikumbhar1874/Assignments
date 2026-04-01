#!/usr/bin/env python3
import argparse
import json
from pathlib import Path
import joblib
import sys
import numpy as np
import pandas as pd


def load_models(models_dir: Path):
    reg = None
    clf = None
    reg_path = models_dir / "regression_pipeline.joblib"
    clf_path = models_dir / "classification_pipeline.joblib"
    if reg_path.exists():
        reg = joblib.load(reg_path)
    if clf_path.exists():
        clf = joblib.load(clf_path)
    return reg, clf


def read_input(input_path: Path):
    data = json.loads(input_path.read_text())
    # if single object, wrap in list
    if isinstance(data, dict):
        return [data]
    return data


def predict_duration(input_path: Path, models_dir: Path):
    reg, _ = load_models(models_dir)
    if reg is None:
        print(json.dumps({"error": "regression model not found"}))
        return 2

    items = read_input(input_path)
    rows = []
    for it in items:
        rows.append({
            "TaskCategory": it.get("TaskCategory") or it.get("Category") or "",
            "EstimatedDuration": it.get("EstimatedDuration") or it.get("EstimatedDurationMinutes") or 0,
            "Priority": it.get("Priority") or 0,
        })
    df = pd.DataFrame(rows)
    preds = reg.predict(df)
    out = []
    for p in preds:
        out.append({"predicted_actual_duration": float(p)})
    print(json.dumps(out))
    return 0


def risk_score(input_path: Path, models_dir: Path):
    _, clf = load_models(models_dir)
    if clf is None:
        print(json.dumps({"error": "classification model not found"}))
        return 2

    items = read_input(input_path)
    rows = []
    for it in items:
        rows.append({
            "TaskCategory": it.get("TaskCategory") or it.get("Category") or "",
            "EstimatedDuration": it.get("EstimatedDuration") or it.get("EstimatedDurationMinutes") or 0,
            "Priority": it.get("Priority") or 0,
        })
    df = pd.DataFrame(rows)
    # predict_proba: probability of class 1 (OnTime)
    if hasattr(clf, "predict_proba"):
        probs = clf.predict_proba(df)
        # find index of class 1
        classes = clf.named_steps.get('rf').classes_ if hasattr(clf, 'named_steps') and 'rf' in clf.named_steps else None
        # simpler: assume column order is [prob_class0, prob_class1]
        proba_on_time = probs[:, 1] if probs.shape[1] > 1 else probs[:, 0]
    else:
        # fallback: use predict and map to 0/1
        preds = clf.predict(df)
        proba_on_time = preds
    out = []
    for p in proba_on_time:
        risk = (1.0 - float(p)) * 100.0
        out.append({"risk_score_percent": risk})
    print(json.dumps(out))
    return 0


def main():
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest='cmd')

    p1 = sub.add_parser('predict-duration')
    p1.add_argument('--input', type=Path, required=True)
    p1.add_argument('--models', type=Path, default=Path('ml') / 'models')

    p2 = sub.add_parser('risk-score')
    p2.add_argument('--input', type=Path, required=True)
    p2.add_argument('--models', type=Path, default=Path('ml') / 'models')

    args = parser.parse_args()
    models_dir = Path(args.models)
    if args.cmd == 'predict-duration':
        rc = predict_duration(args.input, models_dir)
        sys.exit(rc)
    elif args.cmd == 'risk-score':
        rc = risk_score(args.input, models_dir)
        sys.exit(rc)
    else:
        parser.print_help()
        sys.exit(1)
