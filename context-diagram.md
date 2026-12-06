# Context diagram

Each service is one process with its own PostgreSQL database: `identity`, `cases`, `investigations`, `evidence`, `interviews`, and `progress`. The lines are HTTP calls. The client does not reference the API projects.

```mermaid
graph LR
    Client[React client]
    Identity[IdentityService :5001]
    Case[CaseService :5002]
    Investigation[InvestigationService :5003]
    Evidence[EvidenceService :5004]
    Interview[InterviewService :5005]
    Progress[ProgressService :5006]

    Client --> Identity
    Client --> Case
    Client --> Investigation
    Client --> Evidence
    Client --> Interview
    Client --> Progress

    Investigation -->|"GET /api/cases/{id}"| Case
    Investigation -->|"GET discoveries"| Evidence
    Evidence -->|"GET /api/investigations/{id}/access"| Investigation
    Evidence -->|"GET /api/interviews"| Interview
    Interview -->|"GET /api/investigations/{id}"| Investigation
    Progress -->|"counts and solution"| Case
    Progress --> Investigation
    Progress --> Evidence
    Progress --> Interview
    Case -->|"GET /api/revocations/{jti}"| Identity
    Investigation -->|"GET /api/revocations/{jti}"| Identity
    Evidence -->|"GET /api/revocations/{jti}"| Identity
    Interview -->|"GET /api/revocations/{jti}"| Identity
    Progress -->|"GET /api/revocations/{jti}"| Identity
```
