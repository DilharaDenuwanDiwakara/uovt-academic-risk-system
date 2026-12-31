# Setup

## Install once

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Python 3.14](https://www.python.org/downloads/)
- [Node.js 24](https://nodejs.org/)

If you only want to look at the app, Docker alone is enough: run `docker compose --profile full up --build`,
then open http://localhost:5173.

## Prepare the project once

Commands are for Windows PowerShell, from the project folder.

```powershell
docker compose up -d db
copy backend\src\AcademicRisk.Api\appsettings.Development.example.json backend\src\AcademicRisk.Api\appsettings.Development.json

cd ml-service
py -3.14 -m venv .venv
.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python -m training.train
cd ..

cd frontend
npm install
cd ..
```

If you already have an `appsettings.Development.json` or user secrets, keep them and add the settings from the example
file that you do not have yet. The API needs `MlService:Url` and `Jwt:Key` to start. User secrets win over the file.

On Mac or Linux, use `cp` instead of `copy`, `python3.14 -m venv .venv` and `source .venv/bin/activate`.

## Run it every day

Start the database with `docker compose up -d db`, then use three terminals:

| Terminal | Folder | Command |
|---|---|---|
| 1 | `ml-service` | `.venv\Scripts\Activate.ps1` then `uvicorn app.main:app --reload --port 8000` |
| 2 | `backend` | `dotnet run --project src/AcademicRisk.Api --launch-profile http` |
| 3 | `frontend` | `npm run dev` |

Open http://localhost:5173. With the example settings, the API updates its tables,
adds the 2022 curriculum and creates these local accounts by itself:

| User | Password | Can do |
|---|---|---|
| `admin` | `admin-local` | Import results, run predictions |
| `lecturer` | `lecturer-local` | Run predictions, review support |
| `advisor` | `advisor-local` | Review support |

## See it working

1. Sign in as `admin`. On **Data**, import `datasets/synthetic/results.csv`.
2. Sign in as `lecturer`. Predict `IT404010` for batch `SYN24`.
3. Open a high-risk student and choose **Suggest support**.
4. Predict `IT604090` for batch `SYN23`. The sample file has no results for it, so nobody gets an estimate. That is
   correct: the system does not guess.

## Run the tests

| Folder | Command |
|---|---|
| `ml-service` | `pytest`, `ruff check .` and `ruff format .` |
| `backend` | `dotnet test` (the database must be running) |
| `frontend` | `npm test` and `npm run lint` |

## If something fails

| Problem | Fix |
|---|---|
| "Missing … setting" when the API starts | Copy the missing setting from `appsettings.Development.example.json` |
| "The ML service is not reachable" | Start terminal 1 |
| The ML service returned 503 | Run `python -m training.train`, then restart terminal 1 |
| "made with another model version" | You retrained. Run the prediction again |
| Port 5432 is in use | Stop your other PostgreSQL. Or change the port in `docker-compose.yml` (do not commit that) and in `appsettings.Development.json` |
| PowerShell refuses `Activate.ps1` | `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` |
| You want an empty database | `docker compose down -v` deletes your local data, then `docker compose up -d db` |

The accounts and passwords above are for your own computer only. Any shared server needs its own `Jwt__Key`,
database password and accounts, set as environment variables.
