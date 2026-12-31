"""Train and save the model. Run from ml-service:  python -m training.train

STARTER VERSION: one logistic regression and one GPA baseline. Objective 1 adds Random Forest, XGBoost,
the module failure-rate baseline, tuning, calibration and the evaluation report.
"""

import argparse
import json
from datetime import UTC, datetime
from pathlib import Path

import numpy as np
from sklearn.compose import ColumnTransformer
from sklearn.impute import SimpleImputer
from sklearn.linear_model import LogisticRegression
from sklearn.pipeline import Pipeline, make_pipeline
from sklearn.preprocessing import OneHotEncoder, StandardScaler

from app import model_store
from app.config import DATASETS_DIR, MODEL_PATH
from app.features import CATEGORICAL_FEATURES, FEATURE_NAMES, NUMERIC_FEATURES
from training.dataset import build_training_rows, chronological_split, load_relationships, load_results
from training.evaluate import best_threshold, evaluate

SYNTHETIC_RESULTS = DATASETS_DIR / "synthetic" / "results.csv"


def build_preprocessor() -> ColumnTransformer:
    # keep_empty_features keeps the columns stable when a feature is missing in all training rows.
    numeric = make_pipeline(
        SimpleImputer(strategy="median", add_indicator=True, keep_empty_features=True), StandardScaler()
    )
    return ColumnTransformer(
        [
            ("numeric", numeric, list(NUMERIC_FEATURES)),
            (
                "category",
                OneHotEncoder(handle_unknown="ignore", sparse_output=False),
                list(CATEGORICAL_FEATURES),
            ),
        ],
        verbose_feature_names_out=False,
    )


def train(results_path: Path, minimum_module_rows: int = 20) -> model_store.ModelArtifact:
    rows = build_training_rows(load_results(results_path), load_relationships())
    training, validation, test = chronological_split(rows)

    pipeline = Pipeline([("preprocess", build_preprocessor()), ("model", LogisticRegression(max_iter=2000))])
    pipeline.fit(training[FEATURE_NAMES], training["failed"])
    # Reference point used by the starter explainer.
    encoded = np.asarray(pipeline.named_steps["preprocess"].transform(training[FEATURE_NAMES]))
    pipeline.named_steps["model"].training_mean_ = encoded.mean(axis=0)

    def score(part):
        return pipeline.predict_proba(part[FEATURE_NAMES])[:, 1]

    def gpa_score(part):  # baseline: a lower GPA means a higher risk
        return (1 - part["previous_cgpa"] / 4).to_numpy()

    flag = best_threshold(validation["failed"], score(validation), beta=2)
    high = max(flag, best_threshold(validation["failed"], score(validation), beta=0.5))
    gpa_flag = best_threshold(validation["failed"], gpa_score(validation), beta=2)
    counts = training["target_module"].value_counts()
    synthetic = results_path.resolve() == SYNTHETIC_RESULTS.resolve()
    now = datetime.now(UTC)
    return model_store.ModelArtifact(
        pipeline=pipeline,
        model_version=f"{'synthetic' if synthetic else 'real'}-logreg-{now:%Y%m%d%H%M%S}",
        algorithm="LogisticRegression",
        trained_on=results_path.name,
        is_synthetic=synthetic,
        trained_at=now.isoformat(timespec="seconds"),
        flag_threshold=flag,
        high_threshold=high,
        minimum_semesters=1,
        supported_modules=sorted(counts[counts >= minimum_module_rows].index),
        metrics={
            "test": evaluate(test["failed"], score(test), flag),
            "gpaBaselineTest": evaluate(test["failed"], gpa_score(test), gpa_flag),
        },
    )


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, default=SYNTHETIC_RESULTS, help="results CSV")
    parser.add_argument("--output", type=Path, default=MODEL_PATH)
    parser.add_argument("--if-missing", action="store_true", help="do nothing if a model already exists")
    args = parser.parse_args()
    if args.if_missing and args.output.exists():
        return
    artifact = train(args.data)
    model_store.save(artifact, args.output)
    print(f"Saved {artifact.model_version} to {args.output}")
    if artifact.is_synthetic:
        print("SYNTHETIC DATA: these scores say nothing about real students. Do not put them in the report.")
    print(json.dumps(artifact.metrics, indent=2))


if __name__ == "__main__":
    main()
