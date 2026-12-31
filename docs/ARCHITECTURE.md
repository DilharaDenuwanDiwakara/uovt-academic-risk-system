# How the parts fit together

```
Browser -> frontend -> backend API -> PostgreSQL
                            |
                            +-> ml-service (features, model, explanations)
```

1. An admin imports results. The backend checks every row and saves all of them or none.
2. A lecturer picks a batch and a module. The backend sends the **earlier results** of its students to the ML service.
3. The ML service calculates the features and returns a chance of failing, or "insufficient evidence" with a reason.
4. The backend stores the result with the exact features and model version.
5. For an explanation, the backend sends those **stored features** back, so it always explains that same prediction.
6. For support, the backend checks approved rules against the stored features and keeps every lecturer decision.

## Decisions to know about

- **Features are calculated in one place**, `ml-service/app/features.py`, for training and for live use.
  The backend never calculates a GPA. This prevents the two from disagreeing.
- **Time order comes from the batch.** Semester 1 of intake 2023 is period 2023-1, semester 2 is 2023-2, semester 3 is
  2024-1. This is only used to put results in order. See `Period.cs`.
- **Pass or fail follows `EarnsCredits`** in the grade definitions, as set by the 2022 curriculum seeder. So D passes.
- **Grade points stay empty until approved.** For local work, `SeedData:SamplePlaceholders` fills them with sample
  values and marks each one as a sample.
- **Results from the target semester or later are never used.** The backend filters them out, `features.py`
  filters them again, and tests cover both.
- **The model file is not in Git.** Everyone creates it with `python -m training.train`.
- **MediatR is left out.** The proposal calls it optional, and plain service classes are enough here.

## The shared contract

The JSON between the backend and the ML service is defined three times on purpose, and tests on both sides
fail if they differ:

- `ml-service/app/schemas.py`
- `backend/src/AcademicRisk.Application/Common/MlContracts.cs`
- the samples in `docs/contracts`

Change all three in the same pull request and tell the team first. A new feature does not change the contract.

While the API runs, its endpoints are listed at http://localhost:5267/openapi/v1.json, and those of the ML
service at http://localhost:8000/docs.
