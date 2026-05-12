from typing import Dict, List, Any
from pydantic import BaseModel, Field

class AgentState(BaseModel):
    user_id: str = ""
    conversation: List[Dict[str, str]] = Field(default_factory=list)
    student_profile: Dict[str, Any] = Field(default_factory=dict)
    generated_resources: Dict[str, Any] = Field(default_factory=dict)
    learning_path: List[Dict[str, Any]] = Field(default_factory=list)
    learning_evaluation: Dict[str, Any] = Field(default_factory=dict)

    class Config:
        extra = "allow"