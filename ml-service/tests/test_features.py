import pytest

from app.features import FEATURE_NAMES, build_features
from app.schemas import HistoryItem, TargetModule

TARGET = TargetModule(
    code="M3", semester=3, credits=3, period="2025-1", related_module_codes=["M1", "NEVER_TAKEN"]
)


def result(module, period, point, outcome="Pass", attempt=1, credits=3, gpa=True):
    return HistoryItem(
        module_code=module,
        period=period,
        grade_point=point,
        outcome=outcome,
        attempt=attempt,
        credits=credits,
        counts_in_gpa=gpa,
    )


def test_results_from_the_target_period_or_later_are_never_used():
    past = [result("M1", "2024-1", 3.0)]
    leak = [result("M3", "2025-1", 0.0, "Fail"), result("M4", "2025-2", 0.0, "Fail")]
    assert build_features(TARGET, past + leak) == build_features(TARGET, past)


def test_values_with_a_repeat_attempt():
    f = build_features(
        TARGET,
        [
            result("M1", "2023-1", 1.0, "Fail"),
            result("M2", "2023-2", 4.0, credits=1),
            result("M1", "2024-1", 2.0, attempt=2),
        ],
    )
    assert f["previous_cgpa"] == pytest.approx((2.0 * 3 + 4.0) / 4)
    assert f["last_semester_gpa"] == 2.0
    assert f["gpa_trend"] == 1.0
    assert f["failed_module_count"] == 1
    assert f["pass_rate"] == pytest.approx(2 / 3)
    assert f["credits_completed"] == 4
    assert f["related_grade_mean"] == 2.0


def test_non_gpa_modules_and_grades_without_a_point_still_count_as_passed():
    f = build_features(
        TARGET,
        [
            result("M1", "2023-1", 0.0, "Fail"),
            result("M1", "2024-1", None, attempt=2),
            result("M2", "2024-1", 3.0),
            result("LANG", "2024-1", 1.0, gpa=False),
        ],
    )
    assert f["previous_cgpa"] == 3.0
    assert f["credits_completed"] == 9
    assert f["related_grade_mean"] is None


def test_absent_is_not_a_failure():
    f = build_features(TARGET, [result("M1", "2024-1", None, "Absent")])
    assert f["failed_module_count"] == 0
    assert f["previous_cgpa"] is None


def test_feature_names_match():
    assert set(build_features(TARGET, [])) == set(FEATURE_NAMES)
