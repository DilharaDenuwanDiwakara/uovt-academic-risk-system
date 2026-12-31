"""The only place where features are calculated. Training and live predictions both use it.

Rule that must never be broken: a feature may only use results from periods BEFORE the target
period. build_features enforces this even if the caller sends later results.

If you add, remove or redefine a feature, bump FEATURE_VERSION and retrain.
"""

from collections import defaultdict

from app.schemas import HistoryItem, Outcome, TargetModule

FEATURE_VERSION = "features-v1"

NUMERIC_FEATURES = {
    "previous_cgpa": "Previous cumulative GPA",
    "last_semester_gpa": "Most recent semester GPA",
    "gpa_trend": "GPA change from first to latest semester",
    "failed_module_count": "Modules failed so far",
    "pass_rate": "Share of attempts passed",
    "credits_completed": "Credits completed",
    "semesters_completed": "Semesters completed",
    "related_grade_mean": "Average grade point in related modules",
    "target_semester": "Semester of the upcoming module",
}
CATEGORICAL_FEATURES = {"target_module": "Upcoming module"}
FEATURE_LABELS = NUMERIC_FEATURES | CATEGORICAL_FEATURES
FEATURE_NAMES = list(FEATURE_LABELS)


def _gpa(results: list[HistoryItem]) -> float | None:
    """Non-GPA modules and grades without a grade point, such as "Pass" after a repeat, are left out."""
    counted = [r for r in results if r.counts_in_gpa and r.grade_point is not None]
    credits = sum(r.credits for r in counted)
    return sum(r.grade_point * r.credits for r in counted) / credits if credits else None


def build_features(target: TargetModule, history: list[HistoryItem]) -> dict[str, float | str | None]:
    # Absent, incomplete, deferred and exempted results are not failures, so they are left out here.
    graded = [r for r in history if r.period < target.period and r.outcome in (Outcome.PASS, Outcome.FAIL)]
    graded.sort(key=lambda r: (r.period, r.attempt))

    # Assumption to confirm with the department: the latest attempt replaces earlier ones in the GPA.
    latest = {r.module_code: r for r in graded}
    by_period = defaultdict(list)
    for r in graded:
        by_period[r.period].append(r)
    period_gpas = [g for p in sorted(by_period) if (g := _gpa(by_period[p])) is not None]
    related = [
        latest[c].grade_point
        for c in target.related_module_codes
        if c in latest and latest[c].grade_point is not None
    ]
    passed = [r for r in graded if r.outcome == Outcome.PASS]

    return {
        "previous_cgpa": _gpa(list(latest.values())),
        "last_semester_gpa": period_gpas[-1] if period_gpas else None,
        "gpa_trend": period_gpas[-1] - period_gpas[0] if len(period_gpas) > 1 else None,
        "failed_module_count": float(len({r.module_code for r in graded if r.outcome == Outcome.FAIL})),
        "pass_rate": len(passed) / len(graded) if graded else None,
        "credits_completed": float(sum({r.module_code: r.credits for r in passed}.values())),
        "semesters_completed": float(len(by_period)),
        "related_grade_mean": sum(related) / len(related) if related else None,
        "target_semester": float(target.semester),
        "target_module": target.code,
    }
