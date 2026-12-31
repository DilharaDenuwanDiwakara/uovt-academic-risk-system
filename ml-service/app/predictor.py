"""Objective 1: turn a student's earlier results into a failure probability."""

from app.features import build_features
from app.model_store import ModelArtifact, to_frame
from app.schemas import PredictionItem, PredictionResult, PredictionStatus, RiskLevel


def insufficient_evidence_reasons(features: dict, artifact: ModelArtifact) -> list[str]:
    reasons = []
    if features["previous_cgpa"] is None:
        reasons.append("No earlier graded results.")
    elif features["semesters_completed"] < artifact.minimum_semesters:
        reasons.append(f"Fewer than {artifact.minimum_semesters} completed semesters.")
    if features["target_module"] not in artifact.supported_modules:
        reasons.append("Not enough past results for this module.")
    return reasons


def risk_level(probability: float, artifact: ModelArtifact) -> RiskLevel:
    if probability >= artifact.high_threshold:
        return RiskLevel.HIGH
    return RiskLevel.MEDIUM if probability >= artifact.flag_threshold else RiskLevel.LOW


def predict(items: list[PredictionItem], artifact: ModelArtifact) -> list[PredictionResult]:
    rows = [build_features(item.target, item.history) for item in items]
    reasons = [insufficient_evidence_reasons(row, artifact) for row in rows]
    eligible = [i for i, r in enumerate(reasons) if not r]
    probabilities = {}
    if eligible:
        scores = artifact.pipeline.predict_proba(to_frame([rows[i] for i in eligible]))[:, 1]
        probabilities = dict(zip(eligible, map(float, scores), strict=True))

    results = []
    for i, item in enumerate(items):
        p = probabilities.get(i)
        status = PredictionStatus.INSUFFICIENT_EVIDENCE if p is None else PredictionStatus.PREDICTED
        results.append(
            PredictionResult(
                student_key=item.student_key,
                module_code=item.target.code,
                status=status,
                probability=p,
                risk_level=None if p is None else risk_level(p, artifact),
                reasons=reasons[i],
                features=rows[i],
            )
        )
    return results
