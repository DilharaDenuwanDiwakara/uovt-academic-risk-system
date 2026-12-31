"""Load results and turn them into training rows (one row per student and first-attempt module)."""

from pathlib import Path

import pandas as pd

from app.config import DATASETS_DIR
from app.features import FEATURE_NAMES, build_features
from app.schemas import HistoryItem, TargetModule

RESULT_COLUMNS = ["student_key", "batch_code", "intake_year", "period", "module_code", "grade", "attempt"]


def load_results(path: Path, reference_dir: Path = DATASETS_DIR / "reference") -> pd.DataFrame:
    # "N/A" is a real grade code here, so pandas must not read it as an empty value.
    results = pd.read_csv(path, dtype=str, keep_default_na=False)
    if missing := set(RESULT_COLUMNS) - set(results.columns):
        raise ValueError(f"{path.name} is missing columns: {sorted(missing)}")
    if results.duplicated(["student_key", "module_code", "attempt"]).any():
        raise ValueError(f"{path.name} has duplicate student, module and attempt rows")

    results["attempt"] = results["attempt"].astype(int)
    scale = pd.read_csv(reference_dir / "grades.csv", keep_default_na=False)
    scale["grade_point"] = pd.to_numeric(scale.pop("sample_grade_point"))  # empty means no grade point
    modules = pd.read_csv(reference_dir / "modules.csv")[["module_code", "semester", "credits", "gpa"]]
    for column, known in (("grade", scale["grade"]), ("module_code", modules["module_code"])):
        if unknown := set(results[column]) - set(known):
            raise ValueError(f"Unknown {column} values: {sorted(unknown)}")
    return results.merge(scale, on="grade").merge(modules, on="module_code")


def load_relationships(reference_dir: Path = DATASETS_DIR / "reference") -> dict[str, list[str]]:
    """Approved relationships only. Similar module names are not evidence of a relationship."""
    rows = pd.read_csv(reference_dir / "module_relationships.csv", keep_default_na=False)
    rows = rows[rows["approved_by"] != ""]
    return rows.groupby("module_code")["related_module_code"].apply(list).to_dict()


def build_training_rows(results: pd.DataFrame, relationships: dict[str, list[str]]) -> pd.DataFrame:
    rows = []
    for student_key, group in results.groupby("student_key"):
        history = [
            HistoryItem(
                module_code=r.module_code,
                period=r.period,
                credits=r.credits,
                counts_in_gpa=r.gpa == "Gpa",
                grade_point=None if pd.isna(r.grade_point) else r.grade_point,
                outcome=r.outcome,
                attempt=r.attempt,
            )
            for r in group.itertuples()
        ]
        for r in group.itertuples():
            # Only first attempts with a real pass or fail can be a label.
            if r.attempt != 1 or r.outcome not in ("Pass", "Fail"):
                continue
            target = TargetModule(
                code=r.module_code,
                semester=r.semester,
                credits=r.credits,
                period=r.period,
                related_module_codes=relationships.get(r.module_code, []),
            )
            features = build_features(target, history)
            if features["previous_cgpa"] is None:
                continue  # no earlier results, for example first-semester modules
            label = int(r.outcome == "Fail")
            rows.append({"student_key": student_key, "period": r.period, "failed": label, **features})
    return pd.DataFrame(rows, columns=["student_key", "period", "failed", *FEATURE_NAMES])


def chronological_split(rows: pd.DataFrame, validation_periods: int = 2, test_periods: int = 2):
    """Oldest periods train, later periods validate, newest periods test."""
    periods = sorted(rows["period"].unique())
    if len(periods) < validation_periods + test_periods + 1:
        raise ValueError(f"Only {len(periods)} usable periods; not enough for a chronological split")
    test = periods[-test_periods:]
    validation = periods[-(test_periods + validation_periods) : -test_periods]
    held_out = [*validation, *test]
    return (
        rows[~rows["period"].isin(held_out)],
        rows[rows["period"].isin(validation)],
        rows[rows["period"].isin(test)],
    )
