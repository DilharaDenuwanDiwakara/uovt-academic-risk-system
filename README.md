# UoVT Academic Risk System

Estimates the chance that a student fails an upcoming module at the first attempt, shows what shaped the
estimate, and suggests support for a lecturer to review. It uses earlier exam grades only.

> **The student results in this repository are made up.** Scores and charts from them say nothing about real
> students or about how hard a module is. This repository is public, so never commit real student data. Put it in
> `datasets/raw`, which Git ignores.

| Folder | What it is | Port |
|---|---|---|
| `frontend` | React pages | 5173 |
| `backend` | ASP.NET Core API, PostgreSQL access, login, support rules | 5267 |
| `ml-service` | FastAPI: features, model, explanations, training | 8000 |
| `datasets` | Made-up results, the 2022 module and grade lists, and sample relationships and rules | |
| `docs` | Guides and the shared contract samples | |

**Start here**

1. [Set up your computer](docs/SETUP.md)
2. [How the team works together](docs/TEAM_GUIDE.md)
3. Your objective: [1 Risk prediction](docs/objectives/objective-1-prediction.md),
   [2 Explanations](docs/objectives/objective-2-explanations.md),
   [3 Support recommendations](docs/objectives/objective-3-recommendations.md)

Also: [how the parts fit together](docs/ARCHITECTURE.md) and [the data file format](docs/DATA_FORMAT.md).
