import json

import pytest

from app import schemas
from app.config import SERVICE_DIR

CONTRACTS = SERVICE_DIR.parent / "docs" / "contracts"


def sample(name):
    return json.loads((CONTRACTS / f"{name}.json").read_text(encoding="utf-8"))


@pytest.mark.parametrize(
    ("name", "model"),
    [
        ("prediction-request", schemas.PredictionRequest),
        ("prediction-response", schemas.PredictionResponse),
        ("explanation-request", schemas.ExplanationRequest),
        ("explanation-response", schemas.ExplanationResponse),
    ],
)
def test_contract_samples_match_the_schemas(name, model):
    model.model_validate(sample(name))


def test_prediction(client):
    body = client.post("/v1/predictions", json=sample("prediction-request")).json()
    known, first_semester = body["results"]
    assert known["status"] == "Predicted"
    assert 0 <= known["probability"] <= 1
    assert first_semester["status"] == "InsufficientEvidence"
    assert first_semester["probability"] is None


def test_new_module_gets_no_prediction(client):
    request = sample("prediction-request")
    request["items"][0]["target"]["code"] = "IT604090"
    result = client.post("/v1/predictions", json=request).json()["results"][0]
    assert result["status"] == "InsufficientEvidence"
    assert result["reasons"] == ["Not enough past results for this module."]


def test_unknown_fields_are_rejected(client):
    request = sample("prediction-request") | {"attendance": 80}
    assert client.post("/v1/predictions", json=request).status_code == 422


def test_model_info(client):
    assert client.get("/v1/model").json()["isSynthetic"] is True
