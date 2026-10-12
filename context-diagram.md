# Context Diagram - Milestone 1

```mermaid
graph LR
    Client[Client / Swagger / Postman]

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

    Investigation -- "GET /api/cases/{id}" --> Case
    Investigation -- "GET /api/evidence/{id}" --> Evidence
    Interview -- "GET /api/investigations/{id}" --> Investigation
    Progress -- "GET /api/investigations/{id}" --> Investigation
    Progress -- "GET /api/evidence?caseId=" --> Evidence
```

**Reading this diagram:** each box is one independently runnable .NET service.
IdentityService has no incoming or outgoing service-to-service calls in this
milestone, proving it's fully independent. Every other line represents a real
REST call made with `HttpClient`, not just a conceptual relationship.
