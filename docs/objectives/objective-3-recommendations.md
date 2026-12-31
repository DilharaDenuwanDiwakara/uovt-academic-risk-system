# Objective 3: Support recommendations (member 3)

**Result:** ranked support suggestions that lecturers review and track, and your own evaluation report.

**Already there:** rules in the database, a simple engine (at most three suggestions, approved rules only),
accept, revise, dismiss, start and complete, a history of every decision, and both pages.

**Start in** `backend/src/AcademicRisk.Application/Recommendations/StarterRecommendationEngine.cs`.

## To do

- [ ] Rank by several factors, not only fixed priority: risk level, how far the value is past the limit, and fit
- [ ] Use the explanation contributions in `RecommendationInput`. The list is empty when the student has not been
      explained yet, so handle that
- [ ] Detect conflicting or overlapping suggestions
- [ ] Allow rules with more than one condition
- [ ] Add a page to view, add, change and approve rules. A changed rule gets a new `Version`, and old suggestions
      keep the version they used
- [ ] Show the decision history on the page (`GET /api/interventions/{id}/history` exists)
- [ ] Collect a lecturer rating for relevance and clarity
- [ ] Write scenario tests in `tests/AcademicRisk.Tests/RuleTests.cs`, and report rule correctness and coverage

## Keep these rules

- Never more than three suggestions, and always say which fact triggered each one.
- Never use a rule without an approver. The current rules are marked `SAMPLE ONLY`: real lecturers must replace them.
- Do not claim that a suggestion improves pass rates.

## Good to know

You need neither the real model nor the dataset. The engine only reads a risk level and a list of features, so
you can write those by hand in tests.
