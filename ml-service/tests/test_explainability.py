"""Member 2: these tests must still pass after SHAP replaces the starter explainer."""

import math

import pytest

from tests.test_api import sample


@pytest.fixture
def predicted(client):
    body = client.post("/v1/predictions", json=sample("prediction-request")).json()
    return body["modelVersion"], body["results"][0]


def test_contributions_add_up_to_the_model_output(client, predicted):
    version, result = predicted
    explanation = client.post(
        "/v1/explanations", json={"modelVersion": version, "features": result["features"]}
    ).json()
    total = explanation["baseValue"] + sum(c["contribution"] for c in explanation["contributions"])
    assert total == pytest.approx(explanation["outputValue"])
    if explanation["outputSpace"] == "log_odds":
        assert 1 / (1 + math.exp(-total)) == pytest.approx(result["probability"])
    else:
        assert total == pytest.approx(result["probability"])


def test_every_feature_is_explained_once(client, predicted):
    version, result = predicted
    explanation = client.post(
        "/v1/explanations", json={"modelVersion": version, "features": result["features"]}
    ).json()
    names = [c["feature"] for c in explanation["contributions"]]
    assert sorted(names) == sorted(result["features"])


def test_a_different_model_version_is_refused(client, predicted):
    body = {"modelVersion": "old", "features": predicted[1]["features"]}
    assert client.post("/v1/explanations", json=body).status_code == 409
