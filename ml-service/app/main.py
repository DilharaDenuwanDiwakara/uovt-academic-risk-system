from contextlib import asynccontextmanager

from fastapi import FastAPI

from app import model_store
from app.api.routes import router
from app.config import MODEL_PATH


@asynccontextmanager
async def lifespan(app: FastAPI):
    app.state.model = model_store.load(MODEL_PATH) if MODEL_PATH.exists() else None
    yield


app = FastAPI(title="Academic Risk ML Service", version="0.1.0", lifespan=lifespan)
app.include_router(router)


@app.get("/health")
def health() -> dict[str, object]:
    return {"status": "healthy", "modelLoaded": app.state.model is not None}
