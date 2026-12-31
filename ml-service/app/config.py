"""Paths and settings. Override with environment variables."""

import os
from pathlib import Path

SERVICE_DIR = Path(__file__).resolve().parents[1]
DATASETS_DIR = Path(os.getenv("DATASETS_DIR", SERVICE_DIR.parent / "datasets"))
MODEL_PATH = Path(os.getenv("MODEL_PATH", SERVICE_DIR / "artifacts" / "model.joblib"))
