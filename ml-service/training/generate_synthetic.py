"""Create made-up exam results so the team can work before the university dataset arrives.

Run from ml-service:  python -m training.generate_synthetic
The module codes are real. Every student and grade is invented, so nothing here describes how hard a real
module is. The pattern (weak past results raise the chance of failing) is built in by this script, so a
model that finds it proves nothing about real students.
"""

import numpy as np
import pandas as pd

from app.config import DATASETS_DIR
from training.dataset import RESULT_COLUMNS, load_relationships

FIRST_INTAKE, LAST_INTAKE, LAST_PERIOD = 2019, 2025, "2025-1"
STUDENTS_PER_BATCH = 60
NEVER_TAUGHT = "IT604090"  # left without results on purpose, to show what happens with a new module


def generate(seed: int = 42) -> pd.DataFrame:
    rng = np.random.default_rng(seed)
    modules = pd.read_csv(DATASETS_DIR / "reference" / "modules.csv")
    scale = pd.read_csv(DATASETS_DIR / "reference" / "grades.csv", keep_default_na=False)
    scale = scale[(scale["sample_grade_point"] != "") & (scale["outcome"] == "Pass")]
    points = scale["sample_grade_point"].astype(float).to_numpy()
    grades = scale["grade"].to_numpy()
    relationships = load_relationships()
    difficulty = {code: rng.normal(0, 0.25) for code in modules["module_code"]}
    taught = modules[modules["module_code"] != NEVER_TAUGHT]
    rows = []

    for intake in range(FIRST_INTAKE, LAST_INTAKE + 1):
        for number in range(1, STUDENTS_PER_BATCH + 1):
            key = f"SYN-{intake}-{number:03d}"
            ability, drift = rng.normal(2.3, 0.75), rng.normal(0, 0.08)
            earned = {}
            for semester in range(1, 7):
                year, term = intake + (semester - 1) // 2, (semester - 1) % 2 + 1
                if f"{year}-{term}" > LAST_PERIOD:
                    break
                for module in taught[taught["semester"] == semester].itertuples():
                    if module.type != "Compulsory" and rng.random() < 0.5:
                        continue  # students choose their electives
                    code = module.module_code
                    prior = [earned[c] for c in relationships.get(code, []) if c in earned]
                    pull = 0.45 * (np.mean(prior) - 2.3) if prior else 0
                    level = ability + drift * semester + pull - difficulty[code]
                    # Fails are repeated a year later. The database has six semesters, so later repeats
                    # are left out.
                    for attempt in (1, 2):
                        period = f"{year + attempt - 1}-{term}"
                        if period > LAST_PERIOD or semester + 2 * (attempt - 1) > 6:
                            break
                        point = level + rng.normal(0.3 * (attempt - 1), 0.7)
                        failed = point < 0.9
                        if rng.random() < 0.015:
                            grade = "I(ET)"
                        elif failed:
                            grade = "F(CA)" if rng.random() < 0.25 else "F(ET)"
                        else:
                            grade = "Pass" if attempt == 2 else grades[np.abs(points - point).argmin()]
                        earned[code] = point
                        rows.append([key, f"SYN{intake % 100}", intake, period, code, grade, attempt])
                        if not failed and grade != "I(ET)":
                            break
    return pd.DataFrame(rows, columns=RESULT_COLUMNS)


if __name__ == "__main__":
    target = DATASETS_DIR / "synthetic" / "results.csv"
    target.parent.mkdir(parents=True, exist_ok=True)
    data = generate()
    data.to_csv(target, index=False, lineterminator="\n")
    print(f"Wrote {len(data)} made-up results for {data['student_key'].nunique()} students to {target}")
