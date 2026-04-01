#!/usr/bin/env python3
"""
Train regression and classification models for SmartTask dataset.

Usage:
    python ml/train_models.py --input ml/dataset.csv --outdir ml/models

Produces:
 - ml/models/regression_pipeline.joblib
 - ml/models/classification_pipeline.joblib
 - ml/models/metrics.json

Dependencies: pandas scikit-learn joblib
"""
import argparse
import json
from pathlib import Path

import numpy as np
import pandas as pd
from sklearn.compose import ColumnTransformer
from sklearn.ensemble import RandomForestClassifier, RandomForestRegressor
from sklearn.linear_model import LinearRegression, LogisticRegression
from sklearn.metrics import (accuracy_score, f1_score, mean_absolute_error,
                             mean_squared_error, precision_score, recall_score)
from sklearn.model_selection import train_test_split
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import OneHotEncoder, StandardScaler
import joblib


def parse_args():
    p = argparse.ArgumentParser(description="Train regression and classification models for SmartTask dataset")
    p.add_argument("--input", "-i", type=str, default="ml/dataset.csv", help="Path to dataset CSV")
    p.add_argument("--outdir", "-o", type=str, default="ml/models", help="Output directory for models/metrics")
    return p.parse_args()


def prepare_features(df: pd.DataFrame):
    # Features we'll use
    features = ["TaskCategory", "EstimatedDuration", "Priority"]
    X = df[features].copy()
    # Fill missing numeric with median
    X["EstimatedDuration"] = pd.to_numeric(X["EstimatedDuration"], errors="coerce")
    X["Priority"] = pd.to_numeric(X["Priority"], errors="coerce")
    X["EstimatedDuration"] = X["EstimatedDuration"].fillna(X["EstimatedDuration"].median())
    X["Priority"] = X["Priority"].fillna(X["Priority"].median())
    return X


def train_regression(df: pd.DataFrame, outdir: Path):
    # Use rows where ActualDuration is present
    df_reg = df[df["ActualDuration"].notnull()].copy()
    if df_reg.shape[0] < 10:
        print("Warning: small training set for regression")

    X = prepare_features(df_reg)
    y = pd.to_numeric(df_reg["ActualDuration"], errors="coerce")

    X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.2, random_state=42)

    # Preprocessing: One-hot encode category, scale numeric
    numeric_features = ["EstimatedDuration", "Priority"]
    categorical_features = ["TaskCategory"]

    preprocessor = ColumnTransformer([
        ("num", StandardScaler(), numeric_features),
        ("cat", OneHotEncoder(handle_unknown="ignore"), categorical_features),
    ])

    # Baseline linear model
    lr_pipeline = Pipeline([
        ("pre", preprocessor),
        ("lr", LinearRegression()),
    ])
    lr_pipeline.fit(X_train, y_train)
    y_pred_lr = lr_pipeline.predict(X_test)

    # Random forest
    rf_pipeline = Pipeline([
        ("pre", preprocessor),
        ("rf", RandomForestRegressor(n_estimators=100, random_state=42)),
    ])
    rf_pipeline.fit(X_train, y_train)
    y_pred_rf = rf_pipeline.predict(X_test)

    # Metrics
    def regression_metrics(y_true, y_pred):
        mae = mean_absolute_error(y_true, y_pred)
        mse = mean_squared_error(y_true, y_pred)
        rmse = float(np.sqrt(mse))
        return {"MAE": float(mae), "RMSE": rmse}

    metrics = {
        "regression": {
            "linear": regression_metrics(y_test, y_pred_lr),
            "random_forest": regression_metrics(y_test, y_pred_rf),
            "n_train": int(X_train.shape[0]),
            "n_test": int(X_test.shape[0]),
        }
    }

    # Save best model (choose RF)
    outdir.mkdir(parents=True, exist_ok=True)
    joblib.dump(rf_pipeline, outdir / "regression_pipeline.joblib")
    joblib.dump(lr_pipeline, outdir / "regression_linear_pipeline.joblib")

    return metrics


def train_classification(df: pd.DataFrame, outdir: Path):
    # Train on completed tasks where Delay is available
    df_clf = df[(df["CompletionStatus"] != "") & (pd.notnull(df["Delay"]))].copy()
    # Normalize types
    df_clf["CompletionStatus"] = pd.to_numeric(df_clf["CompletionStatus"], errors="coerce")
    df_clf["Delay"] = pd.to_numeric(df_clf["Delay"], errors="coerce")

    # Only use rows where CompletionStatus==1 (completed tasks) to infer on-time label
    df_clf = df_clf[df_clf["CompletionStatus"] == 1]

    if df_clf.shape[0] < 10:
        print("Warning: small training set for classification")

    # Label: on-time if Delay <= 0
    df_clf["OnTime"] = (df_clf["Delay"] <= 0).astype(int)

    X = prepare_features(df_clf)
    y = df_clf["OnTime"]

    X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.2, random_state=42)

    numeric_features = ["EstimatedDuration", "Priority"]
    categorical_features = ["TaskCategory"]

    preprocessor = ColumnTransformer([
        ("num", StandardScaler(), numeric_features),
        ("cat", OneHotEncoder(handle_unknown="ignore"), categorical_features),
    ])

    # Baseline logistic
    log_pipeline = Pipeline([
        ("pre", preprocessor),
        ("log", LogisticRegression(max_iter=1000)),
    ])
    log_pipeline.fit(X_train, y_train)
    y_pred_log = log_pipeline.predict(X_test)

    # Random forest classifier
    rf_pipeline = Pipeline([
        ("pre", preprocessor),
        ("rf", RandomForestClassifier(n_estimators=100, random_state=42)),
    ])
    rf_pipeline.fit(X_train, y_train)
    y_pred_rf = rf_pipeline.predict(X_test)

    def classification_metrics(y_true, y_pred):
        acc = accuracy_score(y_true, y_pred)
        prec = precision_score(y_true, y_pred, zero_division=0)
        rec = recall_score(y_true, y_pred, zero_division=0)
        f1 = f1_score(y_true, y_pred, zero_division=0)
        return {"Accuracy": float(acc), "Precision": float(prec), "Recall": float(rec), "F1": float(f1)}

    metrics = {
        "classification": {
            "logistic": classification_metrics(y_test, y_pred_log),
            "random_forest": classification_metrics(y_test, y_pred_rf),
            "n_train": int(X_train.shape[0]),
            "n_test": int(X_test.shape[0]),
        }
    }

    outdir.mkdir(parents=True, exist_ok=True)
    joblib.dump(rf_pipeline, outdir / "classification_pipeline.joblib")
    joblib.dump(log_pipeline, outdir / "classification_logistic_pipeline.joblib")

    return metrics


def main():
    args = parse_args()
    input_path = Path(args.input)
    outdir = Path(args.outdir)

    if not input_path.exists():
        print(f"Input not found: {input_path}")
        return

    df = pd.read_csv(input_path)
    # Normalize column names (some files may have different casing)
    df.columns = [c.strip() for c in df.columns]

    results = {}
    reg_metrics = train_regression(df, outdir)
    clf_metrics = train_classification(df, outdir)

    results.update(reg_metrics)
    results.update(clf_metrics)

    with open(outdir / "metrics.json", "w", encoding="utf-8") as f:
        json.dump(results, f, indent=2)

    print("Training complete. Metrics:")
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
