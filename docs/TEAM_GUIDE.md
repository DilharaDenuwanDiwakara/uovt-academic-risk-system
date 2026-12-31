# How the team works together

Each objective has a simple working version already. Your job is to replace it with the real one. The app keeps
working while you do, and nobody has to wait for anybody.

## Who changes what

| | Objective 1 (leader) | Objective 2 | Objective 3 |
|---|---|---|---|
| ML service | `app/features.py`, `app/predictor.py`, `training/` | `explainability/` | |
| Backend | `Application/Predictions`, `Application/Data` | `Application/Explanations` | `Application/Recommendations`, `Domain/Entities/Intervention.cs` |
| Frontend | `features/predictions`, `features/data` | `features/explanations` | `features/interventions` |

**Shared, so ask the team first:** `schemas.py`, `MlContracts.cs`, `docs/contracts`, `AcademicRiskDbContext.cs`, migrations,
`frontend/src/shared`, `StudentRiskPage.jsx`, `App.jsx`, `docker-compose.yml`.

## Git

```powershell
git switch develop
git pull
git switch -c objective-2/shap-explainer
# work, then:
git add .
git commit -m "Explain tree models with SHAP"
git push -u origin objective-2/shap-explainer
```

Then open a pull request **into `develop`** on GitHub. `main` only gets finished versions. Another member reviews it, and the checks must be green before you merge.
Merge small pieces every day.

Never commit student data, `.env` files or model files.

**Database changes.** Only one person adds a migration at a time, so say so in the group chat first. Pull `develop`,
then in `backend` run:

```powershell
dotnet tool restore
dotnet ef migrations add DescribeYourChange -p src/AcademicRisk.Infrastructure -s src/AcademicRisk.Api -o Persistence/Migrations
```

## One-week plan

| Day | Everyone |
|---|---|
| 1 | Set up, see the app working, read your objective |
| 2 to 4 | Build your objective in small pull requests |
| 5 | Leader merges the final model. Members 2 and 3 test with it |
| 6 | Run the whole flow together and fix problems |
| 7 | Evaluation reports and demo |

What cannot be finished without the university dataset: the real accuracy results and choosing the final model.
Lecturer feedback for objectives 2 and 3 also needs real lecturers, so book them early.
