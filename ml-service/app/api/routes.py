from fastapi import APIRouter, HTTPException, Request

from app.features import FEATURE_NAMES
from app.model_store import ModelArtifact
from app.predictor import predict
from app.schemas import (
    ExplanationRequest,
    ExplanationResponse,
    ModelInfo,
    PredictionRequest,
    PredictionResponse,
)
from explainability.explainer import UnsupportedModelError, explain

router = APIRouter(prefix="/v1")


def get_model(request: Request) -> ModelArtifact:
    if request.app.state.model is None:
        raise HTTPException(503, "No trained model. Run: python -m training.train")
    return request.app.state.model


@router.get("/model")
def model_info(request: Request) -> ModelInfo:
    model = get_model(request)
    return ModelInfo(**{name: getattr(model, name) for name in ModelInfo.model_fields})


@router.post("/predictions")
def predictions(body: PredictionRequest, request: Request) -> PredictionResponse:
    model = get_model(request)
    return PredictionResponse(
        model_version=model.model_version,
        feature_version=model.feature_version,
        results=predict(body.items, model),
    )


@router.post("/explanations")
def explanations(body: ExplanationRequest, request: Request) -> ExplanationResponse:
    model = get_model(request)
    if body.model_version != model.model_version:
        raise HTTPException(
            409, f"Prediction used {body.model_version}, but {model.model_version} is loaded. Predict again."
        )
    if set(body.features) != set(FEATURE_NAMES):
        raise HTTPException(422, "Features do not match the model's feature list.")
    try:
        return explain(body.features, model)
    except UnsupportedModelError as error:
        raise HTTPException(501, str(error)) from error
