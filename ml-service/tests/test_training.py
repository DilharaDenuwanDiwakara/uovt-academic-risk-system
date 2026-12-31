import pandas as pd

from app import model_store
from training.dataset import build_training_rows, chronological_split, load_relationships, load_results
from training.generate_synthetic import generate
from training.train import SYNTHETIC_RESULTS


def test_split_is_chronological():
    rows = build_training_rows(load_results(SYNTHETIC_RESULTS), load_relationships())
    training, validation, test = chronological_split(rows)
    assert training["period"].max() < validation["period"].min()
    assert validation["period"].max() < test["period"].min()
    assert not rows.duplicated(["student_key", "target_module"]).any()


def test_committed_synthetic_file_matches_the_generator():
    committed = pd.read_csv(SYNTHETIC_RESULTS, keep_default_na=False)
    pd.testing.assert_frame_equal(generate(), committed, check_dtype=False)


def test_model_survives_saving(artifact, tmp_path):
    model_store.save(artifact, tmp_path / "model.joblib")
    loaded = model_store.load(tmp_path / "model.joblib")
    assert loaded.model_version == artifact.model_version
    assert loaded.is_synthetic
