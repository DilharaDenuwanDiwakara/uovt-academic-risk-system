import pytest
from fastapi.testclient import TestClient

from app.main import app
from training.train import SYNTHETIC_RESULTS, train


@pytest.fixture(scope="session")
def artifact():
    return train(SYNTHETIC_RESULTS)


@pytest.fixture
def client(artifact):
    with TestClient(app) as test_client:
        app.state.model = artifact
        yield test_client
