"""Saving and loading the model file.

The file holds the preprocessing, model, thresholds and metadata together, so they cannot drift apart.
Only load files that your own team trained: joblib files can run code when opened.
"""

from dataclasses import asdict, dataclass, field
from pathlib import Path

import joblib
import pandas as pd
from sklearn.pipeline import Pipeline

from app.features import FEATURE_NAMES, FEATURE_VERSION


@dataclass
class ModelArtifact:
    pipeline: Pipeline  # steps "preprocess" and "model"; must offer predict_proba
    model_version: str
    algorithm: str
    trained_on: str
    is_synthetic: bool
    trained_at: str
    flag_threshold: float
    high_threshold: float
    minimum_semesters: int
    supported_modules: list[str]
    feature_version: str = FEATURE_VERSION
    feature_names: list[str] = field(default_factory=lambda: list(FEATURE_NAMES))
    metrics: dict[str, dict[str, float]] = field(default_factory=dict)


def to_frame(rows: list[dict]) -> pd.DataFrame:
    """Turn feature dictionaries into the table the pipeline expects."""
    frame = pd.DataFrame(rows, columns=FEATURE_NAMES)
    numeric = [c for c in FEATURE_NAMES if c != "target_module"]
    return frame.astype(dict.fromkeys(numeric, float))


def save(artifact: ModelArtifact, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    # Written as a plain dictionary so that the file does not depend on this class.
    values = {**asdict(artifact), "pipeline": artifact.pipeline}
    joblib.dump(values, path)


def load(path: Path) -> ModelArtifact:
    artifact = ModelArtifact(**joblib.load(path))
    if artifact.feature_version != FEATURE_VERSION or artifact.feature_names != FEATURE_NAMES:
        raise RuntimeError(
            f"Model uses {artifact.feature_version}, code uses {FEATURE_VERSION}. "
            "Retrain with: python -m training.train"
        )
    return artifact
