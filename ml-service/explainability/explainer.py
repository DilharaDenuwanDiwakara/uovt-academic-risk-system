"""Objective 2 starts here.

STARTER VERSION: exact contributions for logistic regression only, calculated as
coefficient x (value - training average). It exists so that the API, database and page work today.

Member 2 replaces the body of explain() with SHAP so that it also covers Random Forest and XGBoost.
Keep the function signature and ExplanationResponse, and nothing else has to change. The tests in
tests/test_explainability.py must still pass, especially the one that checks that the contributions
add up to the model's own output.
"""

import numpy as np
from sklearn.linear_model import LogisticRegression

from app.features import CATEGORICAL_FEATURES, FEATURE_LABELS
from app.model_store import ModelArtifact, to_frame
from app.schemas import Contribution, ExplanationResponse


class UnsupportedModelError(Exception):
    pass


def source_feature(encoded_name: str) -> str:
    """Map an encoded column such as target_module_IT304021 back to its original feature."""
    for name in CATEGORICAL_FEATURES:
        if encoded_name.startswith(f"{name}_"):
            return name
    return encoded_name.removeprefix("missingindicator_")


def explain(features: dict, artifact: ModelArtifact) -> ExplanationResponse:
    model = artifact.pipeline.named_steps["model"]
    if not isinstance(model, LogisticRegression):
        raise UnsupportedModelError(f"The starter explainer does not support {type(model).__name__}.")

    preprocess = artifact.pipeline.named_steps["preprocess"]
    encoded = np.asarray(preprocess.transform(to_frame([features])))[0]
    # training_mean_ is stored by training/train.py and is the reference point for the explanation.
    contributions = model.coef_[0] * (encoded - model.training_mean_)

    totals = dict.fromkeys(FEATURE_LABELS, 0.0)
    for name, value in zip(preprocess.get_feature_names_out(), contributions, strict=True):
        totals[source_feature(name)] += float(value)

    base = float(model.intercept_[0] + model.coef_[0] @ model.training_mean_)
    items = [
        Contribution(feature=n, label=FEATURE_LABELS[n], value=features[n], contribution=c)
        for n, c in totals.items()
    ]
    items.sort(key=lambda c: abs(c.contribution), reverse=True)
    return ExplanationResponse(
        model_version=artifact.model_version,
        method="linear-starter",
        output_space="log_odds",
        base_value=base,
        output_value=base + sum(totals.values()),
        contributions=items,
    )
