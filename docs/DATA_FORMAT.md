# Data format

## Exam results

One row per student, module and attempt, saved as CSV. `datasets/synthetic/results.csv` is a full example.

| Column | Example | Meaning |
|---|---|---|
| `student_key` | `S0001` | A made-up key. Never a name or registration number |
| `batch_code` | `B2` | The student's batch |
| `intake_year` | `2022` | Year the batch started |
| `period` | `2023-1` | Year and term (1 or 2) in which this exam was taken |
| `module_code` | `IT304021` | Must be in the 2022 curriculum |
| `grade` | `B+` or `F(ET)` | Must be a grade code from the curriculum seeder |
| `attempt` | `1` | 1 for the first attempt, 2 for the first repeat |

The import creates missing batches, periods, students and enrolments by itself.

## When the university dataset arrives

1. Put the file in `datasets/raw`. Git ignores that folder. **This repository is public, so check `git status`
   before every commit.**
2. If it has names or registration numbers, replace them with keys **before** anyone else gets it. Keep the
   list that links keys to people away from this project.
3. Convert it to the columns above. Keep that script in `ml-service/training`, but not its output.
4. Empty your local database (see SETUP.md), start the API, and import the file on the Data page.
5. Train with `python -m training.train --data ../datasets/raw/results.csv`. The yellow warning in the app
   disappears because the model is no longer marked as synthetic.

## Ask the department

| Question | What the project assumes today | Where |
|---|---|---|
| Grade points for A+ to D and the F grades | Common 4.0 scale, marked as a sample | `datasets/reference/grades.csv` and `grade_definitions` |
| Which modules are prerequisites or related, and who approves that | Guesses, marked `SAMPLE ONLY` | `module_relationships.csv` |
| Which support actions, and at what limits | Examples, marked `SAMPLE ONLY` | `recommendation_rules.csv` |
| Is D really a pass for this purpose? | Yes, because the seeder says it earns credits | `Uovt2022CurriculumSeeder.cs` |
| After a repeat, does the new grade replace the old one in the GPA? | Yes. A "Pass" has no grade point, so that module then leaves the GPA | `features.py` |
| Does every batch start in term 1, with one semester per term? | Yes | `Period.cs` |
| Do older batches follow the 2022 curriculum? | Yes. Others need their own curriculum and an import that can choose it | `ResultImportService.cs` |
| When are repeat exams after semester 6 recorded? | The import refuses them, because the database has semesters 1 to 6 | `ResultImportService.cs` |
| What codes mean absent or deferred? | None exist yet. Add them to the seeder and `StatusFor` first | `ResultImportService.cs` |

`modules.csv` and `grades.csv` repeat the seeder for the Python training. A backend test fails if they differ.
Once the real grade points are approved, set them in the database and in `grades.csv`, then turn off
`SeedData:SamplePlaceholders`.
