# Objective 2: Explanations (member 2)

**Result:** SHAP explanations for one student and for many, clear charts, and your own evaluation report.

**Already there:** an explainer for logistic regression, the API, storage in the database, a chart on the student
page, and tests that any correct explainer must pass.

**Start in** `ml-service/explainability/explainer.py`, function `explain()`.

## To do

- [ ] Replace the starter calculation with SHAP (`shap` is installed). Set `method`, for example `shap-tree`
- [ ] Support all three model types: logistic regression, Random Forest and XGBoost
- [ ] Set `output_space` correctly. Random Forest explanations are often in probability, the others in log odds.
      Never show log odds as a percentage
- [ ] Add a summary across many students: which features matter most in one prediction run. This needs a new
      endpoint and a page in `frontend/src/features/explanations`
- [ ] Add a plain sentence above the chart, such as "Lower grades in related modules raised this estimate"
- [ ] Measure how long one explanation takes
- [ ] Prepare a short lecturer questionnaire: can they read the chart correctly?

## Keep these rules

- `tests/test_explainability.py` must stay green. It checks that contributions add up to the model's own output.
- Never write that a feature caused a failure. Contributions describe the model, not the student.
- Do not calculate features yourself. Use the ones you receive.

## Good to know

To work without waiting for objective 1, train a small Random Forest or XGBoost locally by changing the `model`
step in `training/train.py`. Do not commit that change.

Related features share their effect. In the starter you can see a low pass rate that seems to *lower* the risk,
because GPA already covers the same information. Explain this in your report and check how lecturers read it.
