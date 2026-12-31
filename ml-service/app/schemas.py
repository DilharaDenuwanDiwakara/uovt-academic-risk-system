"""HTTP contract between the .NET API and this service.

Shared by all three objectives. The same payloads are in docs/contracts and are tested on both
sides, so change this file, the C# records in MlContracts.cs and those samples together.
"""

from enum import StrEnum

from pydantic import BaseModel, ConfigDict, Field
from pydantic.alias_generators import to_camel

PERIOD_PATTERN = r"^\d{4}-[12]$"


class Contract(BaseModel):
    model_config = ConfigDict(
        alias_generator=to_camel, populate_by_name=True, extra="forbid", protected_namespaces=()
    )


class Outcome(StrEnum):
    PASS = "Pass"
    FAIL = "Fail"
    ABSENT = "Absent"
    INCOMPLETE = "Incomplete"
    DEFERRED = "Deferred"
    EXEMPTED = "Exempted"


class PredictionStatus(StrEnum):
    PREDICTED = "Predicted"
    INSUFFICIENT_EVIDENCE = "InsufficientEvidence"


class RiskLevel(StrEnum):
    LOW = "Low"
    MEDIUM = "Medium"
    HIGH = "High"


class HistoryItem(Contract):
    module_code: str
    period: str = Field(pattern=PERIOD_PATTERN, description="Year and term, for example 2025-1")
    credits: float = Field(gt=0)
    counts_in_gpa: bool = Field(description="False for non-GPA modules")
    grade_point: float | None = Field(default=None, description="Empty until the department approves one")
    outcome: Outcome
    attempt: int = Field(ge=1)


class TargetModule(Contract):
    code: str
    semester: int = Field(ge=1)
    credits: float = Field(gt=0)
    period: str = Field(pattern=PERIOD_PATTERN)
    related_module_codes: list[str] = Field(
        default_factory=list, description="Only relationships with a recorded approval"
    )


class PredictionItem(Contract):
    student_key: str
    target: TargetModule
    history: list[HistoryItem]


class PredictionRequest(Contract):
    items: list[PredictionItem] = Field(min_length=1, max_length=1000)


FeatureValue = float | str | None


class PredictionResult(Contract):
    student_key: str
    module_code: str
    status: PredictionStatus
    probability: float | None = None
    risk_level: RiskLevel | None = None
    reasons: list[str] = Field(default_factory=list)
    features: dict[str, FeatureValue]


class PredictionResponse(Contract):
    model_version: str
    feature_version: str
    results: list[PredictionResult]


class ExplanationRequest(Contract):
    """Takes the stored features, so the explanation always matches the prediction it explains."""

    model_version: str
    features: dict[str, FeatureValue]


class Contribution(Contract):
    feature: str
    label: str
    value: FeatureValue
    contribution: float


class ExplanationResponse(Contract):
    model_version: str
    method: str
    output_space: str = Field(description="Unit of the contributions, for example log_odds")
    base_value: float
    output_value: float = Field(description="base_value plus the sum of all contributions")
    contributions: list[Contribution]


class ModelInfo(Contract):
    model_version: str
    feature_version: str
    algorithm: str
    trained_on: str
    is_synthetic: bool
    trained_at: str
    flag_threshold: float
    high_threshold: float
    metrics: dict[str, dict[str, float]]
