import numpy as np
from sklearn.metrics import (
    average_precision_score,
    brier_score_loss,
    fbeta_score,
    precision_score,
    recall_score,
    roc_auc_score,
)


def best_threshold(labels, scores, beta: float) -> float:
    """Pick a threshold on VALIDATION data. A higher beta favours recall over precision."""
    candidates = np.unique(np.round(scores, 3))
    return float(max(candidates, key=lambda t: fbeta_score(labels, scores >= t, beta=beta, zero_division=0)))


def evaluate(labels, scores, threshold: float) -> dict[str, float]:
    flagged = scores >= threshold
    labels = np.asarray(labels)
    return {
        "rows": float(len(labels)),
        "failure_rate": float(labels.mean()),
        "recall": float(recall_score(labels, flagged, zero_division=0)),
        "precision": float(precision_score(labels, flagged, zero_division=0)),
        "f1": float(fbeta_score(labels, flagged, beta=1, zero_division=0)),
        "pr_auc": float(average_precision_score(labels, scores)),
        "roc_auc": float(roc_auc_score(labels, scores)),
        "brier": float(brier_score_loss(labels, np.clip(scores, 0, 1))),
        "false_alerts": float((flagged & (labels == 0)).sum()),
    }
