# Team Lead Review: Mandatory Fixes and Development Priorities

## Executive summary

This project is currently a working prototype with a clear feature direction and reasonable architecture for a small demo app. However, several issues are already serious enough to block any broader rollout or continued feature work without cleanup.

The most important problem is not that the app is “bad”; it is that some core workflow logic is still too fragile for an evolving system. The biggest risk is not cosmetic polish, it is corrupted state, inconsistent data, and unsafe startup behavior.

This document defines:
- what is most bothersome from a team-lead perspective
- what is absolutely mandatory before moving further
- how to fix each issue in a concrete, actionable way

## Mandatory fixes before continuing development

### 1) Fix the status workflow and issued document creation logic

File(s):
- `Services/RequestWorkflowService.cs`
- `Controllers/RegistrarController.cs`
- `Models/Entities.cs`

Why this is mandatory:
- This is the highest-risk logic bug in the current implementation.
- The issue is that the workflow method checks `item.IssuedDocument` without explicitly loading that relation.
- This means the app can generate duplicate issued documents or violate unique constraints despite the presence of an existing record.
- The unique index on `IssuedDocument.ServiceRequestId` makes this a data-integrity risk, not just a UX issue.

Required fix:
- Include the related `IssuedDocument` in the query:
  - `db.ServiceRequests.Include(x => x.IssuedDocument)...`
- Add a guard before creation:
  - if there is already an IssuedDocument for this ServiceRequest, do not create another
-Check the resource at the database level as a second defense, not just in code
- Add a unit/integration test that verifies:
  - approved request with an existing document does not create a second one
  - approved request without a document creates exactly one

Implementation approach:
1. Update the workflow query to include `IssuedDocument`
2. Replace ad hoc creation logic with a dedicated method like `EnsureIssuedDocumentAsync(serviceRequestId)`
3. Add a transaction around the status change and document creation
4. Add tests verifying duplicate prevention and status transition invariants

### 2) Remove unsafe startup seeding from the app bootstrap path

File(s):
- `Program.cs`

Why this is mandatory:
- This is a developer convenience that is code-level dangerous for a growing app.
- It creates default users and roles at startup, with hardcoded credentials embedded in the application.
- It runs `EnsureCreatedAsync()` automatically, which is not a production-safe migration strategy.
- This makes the project easy to accidentally corrupt and difficult to deploy cleanly in staging or production.

Required fix:
- Remove automatic user seeding from production bootstrap flow
- Keep demo seed logic for local/dev only behind explicit environment checks
- Replace `EnsureCreatedAsync()` with migrations in normal environments
- Use configuration values for default/seed admin credentials, not hardcoded string literals

Implementation approach:
1. Split seed logic into a dedicated `DatabaseSeeder` class
2. Run it only when `app.Environment.IsDevelopment()` or a specific `SEED_DEMO_DATA` flag is true
3. Use `Database.Migrate()` instead of `EnsureCreatedAsync()` for all real environments
4. Move credentials to configuration files or environment variables
5. Ensure seed execution is idempotent and clearly logged

### 3) Stop doing multiple SaveChanges calls during a single request flow

File(s):
- `Controllers/RequestsController.cs`

Why this is mandatory:
- This creates a weak transaction boundary.
- If the process fails midway, the app can end up with a partially created request and no clear rollback.
- It also increases DB round-trips and creates extra failure points.

Required fix:
- Convert the request-creation process into one transaction-backed operation
- Build all required entities first; then save once
- Ensure notifications, payments, attachments, and audit log are written in a consistent state or rolled back together

Implementation approach:
1. Refactor request creation into a dedicated service such as `RequestSubmissionService`
2. Build the request, attachment, payment, and notification entities as a unit
3. Execute `SaveChanges` once inside a transaction
4. Only after the transaction succeeds, write the audit log if needed
5. Add tests for failure scenarios where file upload succeeds but DB save fails

### 4) Harden file upload handling

File(s):
- `Controllers/RequestsController.cs`
- `Controllers/RegistrarController.cs`
- `Services/PdfDocumentService.cs`

Why this is mandatory:
- File upload is currently based on extension and size only.
- This is not enough for a system that processes documents and could become operational.
- The app stores uploads directly in `App_Data/uploads`, which is not a robust long-term strategy.

Required fix:
- Validate MIME type and file content signatures instead of filename extension alone
- Use a storage abstraction layer instead of raw filesystem handling in controllers
- Ensure only the specific request can access its files
- Enforce retention and cleanup policies

Implementation approach:
1. Create a `DocumentStorageService`
2. Store files in a dedicated storage layer (filesystem outside app root or cloud blob storage)
3. Validate both extension and actual content type
4. Write tests for valid and invalid files
5. Add logging and retention metadata

### 5) Upgrade vulnerable dependency

File(s):
- `eGradjaninFBiH.csproj`

Why this is mandatory:
- The project currently shows a known advisory for `SQLitePCLRaw.lib.e_sqlite3`.
- Even in a development app, this is not acceptable to leave unresolved when the project is being shaped for real usage.

Required fix:
- Upgrade to a safe SQLitePCLRaw package version
- Re-run restore/build to confirm no vulnerability remains

Implementation approach:
1. Check compatibility of current EF Core/SQLite package versions
2. Upgrade with minimal version changes
3. Validate the app still runs and the database still initializes properly

## Very important but not absolutely blocking yet

### 6) Add test coverage around core workflows

Files to target:
- `Services/RequestWorkflowService.cs`
- `Controllers/RequestsController.cs`
- `Controllers/RegistrarController.cs`

Why it matters:
- This app’s most critical logic is concentrated in a few places.
- Without tests, regressions will be easy to miss.

Recommended immediate actions:
- Unit tests for status transitions
- Integration tests for request submission
- Tests for duplicate document prevention
- Tests for upload validation

### 7) Rework string-based institution classification

File(s):
- `Services/InstitutionCatalog.cs`

Why it matters:
- Classification is based on heuristics against text strings.
- This is fine for a small demo, but it will drift as categories change.

Recommended fix:
- Add an explicit institution/category field to the service model
- Derive slug from canonical data instead of matching text fragments

### 8) Centralize business rules

Files involved:
- controllers
- service layer
- workflow logic

Why it matters:
- The app currently spreads business rules across controllers and services.
- That makes it harder to reason about allowed actions and responsible ownership.

Recommended fix:
- Create a dedicated service layer for:
  - request submission
  - status updates
  - document issuance
  - payment simulation/validation
  - user notification handling

## What is most bothersome from a team lead perspective

These are the issues that most impact delivery confidence:

1. Data integrity risk in request workflow
2. Hardcoded bootstrap data and unsafe startup behavior
3. Unclear transaction boundaries in request creation
4. Weak file upload handling
5. Missing automated verification of critical business rules
6. Dependency vulnerability in the stack

These are not merely code smells; they are the kinds of issues that create silent bugs and expensive rework later.

## Recommended implementation order

### Phase 1 — Mandatory stabilization
- Fix `RequestWorkflowService` duplicate document logic
- Add proper transaction around request creation and status updates
- Remove unsafe startup seeding from non-dev environments
- Upgrade vulnerable SQLite dependency
- Add basic tests for critical transitions

### Phase 2 — Hardening
- Move storage to a dedicated abstraction
- Improve upload validation
- Add logging, monitoring, and operational alerts
- Review authorization boundaries and ownership checks

### Phase 3 — Structural improvement
- Separate domain services from controllers
- Replace heuristic institution mapping with explicit domain data
- Add pagination and larger-scale query optimization

## Team-lead decision: what is truly mandatory

The following are mandatory before the project advances beyond a prototype or internal demo stage:

- No duplicate document creation
- No unsafe startup seeding in non-dev environments
- No hidden partial writes in request creation flows
- No unsafe file validation
- No unresolved package vulnerability in a dependency used by the project
- At least basic tests covering the core workflow

If these are not addressed, the project will remain fragile even if the UI is polished.

## Practical fix strategy

### Step 1: Create a bug-fix branch
- Branch name suggestion: `fix/workflow-stability`
- Only include items from Phase 1

### Step 2: Fix workflow and invariants first
- Start with the issue that can create inconsistent data
- This should be the first patch merged because it affects trust in the application

### Step 3: Normalize bootstrap behavior
- Drop demo credentials from runtime code and gate them by environment
- Ensure migrations are the supported initialization mechanism

### Step 4: Lock down uploads
- Convert upload handling to a service abstraction
- Validate actual file content and type

### Step 5: Add tests
- Add failing tests for duplicate issue creation and status transitions before fixing the underlying bug
- This ensures future changes do not regress the system

### Step 6: Run verification
- Build app
- Run critical tests
- Check database initialization path
- Check request creation and approval flows manually

## Final recommendation

This app is not “bad” for its current stage, but it is not yet stable enough to continue as if it were a mature codebase. The right move is to treat the next sprint as a stabilization sprint, not a feature sprint.

The most important mindset is this:
- fix correctness and data integrity first
- then add feature work
- then optimize user experience and polish

If we do the opposite, we will end up building more logic on top of brittle foundations.
