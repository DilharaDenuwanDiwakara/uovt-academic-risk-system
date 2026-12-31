# Build from the repository root: docker build -f ml-service/Dockerfile .
FROM python:3.14-slim
WORKDIR /srv/ml-service
ENV PYTHONUNBUFFERED=1 DATASETS_DIR=/srv/datasets
COPY ml-service/requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY datasets/reference /srv/datasets/reference
COPY datasets/synthetic /srv/datasets/synthetic
COPY ml-service .
EXPOSE 8000
CMD ["sh", "-c", "python -m training.train --if-missing && uvicorn app.main:app --host 0.0.0.0 --port 8000"]
