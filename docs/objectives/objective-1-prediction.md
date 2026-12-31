# Objective 1: Risk prediction (leader)

**Result:** a tested, versioned prediction engine and an evaluation report that can be repeated.

**Already there:** features, time-based split, one logistic regression, one GPA baseline, "insufficient evidence"
checks, model file with version and thresholds, the API and the prediction page.

**Start in** `ml-service/training/train.py`.

## To do

- [ ] Compare Logistic Regression, Random Forest and XGBoost. Tune them on the validation periods only
- [ ] Add the second baseline: past failure rate of the module, calculated from training rows only
- [ ] Test class weights, and choose the alert threshold with the number of false alerts in mind
- [ ] Check calibration, and correct it if needed
- [ ] Write the report from code: recall, precision, F1, PR-AUC, ROC-AUC, confusion matrix, calibration
- [ ] Data audit script: students, cohorts, periods, failures per module, missing grades
- [ ] Decide `minimum_semesters` and the minimum rows per module from evidence. Today they are guesses (1 and 20)
- [ ] If the data allows it: learning curve, and a test on modules the model has not seen
- [ ] Check results that were published late: `PublishedOn` exists in the database, but the import does not fill it yet
- [ ] Read Excel files directly in the import. Today it reads CSV only

## Keep these rules

- Use the test periods once, at the end.
- The saved pipeline keeps the steps `preprocess` and `model`. Objective 2 depends on them. If you wrap the model
  for calibration, agree with member 2 how to reach the inner model.
- Change `FEATURE_VERSION` when you change a feature.
- Merge a tree model early, even an untuned one, so member 2 can work with the real shape.
- Scores on the made-up data must not appear in the final report.
