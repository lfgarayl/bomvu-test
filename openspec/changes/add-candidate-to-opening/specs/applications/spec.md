# Spec Delta

## Purpose

Connects a candidate with an opening as a draft, presents it to the client, or withdraws it, under rules that hold when recruiters act at the same time. Scenarios start from the sample data.

## ADDED Requirements

### Requirement: Every refusal says why and what to do
Source: "What to build" 3. Every refused action on an application SHALL return a code, a reason and a fix, as listed under "Refusals" in `docs/api-contract.md`.

#### Scenario: Reason and fix are always present
- **WHEN** any action is refused with one of those codes
- **THEN** the response has that code, and a reason and fix that are not empty

#### Scenario: Application removed by a reset
- **GIVEN** an application id from before a reset
- **WHEN** it is presented or withdrawn
- **THEN** the response is 404 `APPLICATION_NOT_FOUND` and no other application changes

### Requirement: Add a candidate to an opening
Source: rules 1, 2, 3, 4, 5. The system SHALL create a draft when the opening is open, the candidate has no active application there, and the candidate is not reserved for another client. Otherwise it SHALL save nothing and return 409 with a code, a reason and a fix.

#### Scenario: Case 1 - add to an open opening
- **WHEN** Lucia Ferro is added to Customer Support Agent
- **THEN** a draft is saved

#### Scenario: Case 2 - reserved for another client
- **WHEN** Tomas Quill is added to Sales Representative
- **THEN** the response is 409 `RESERVED_FOR_OTHER_CLIENT`, naming Example Dental and the application to withdraw

#### Scenario: Case 2 - another opening from the same client
- **WHEN** Tomas Quill is added to Office Assistant
- **THEN** a draft is saved

#### Scenario: Case 4 - add without a summary
- **WHEN** Naledi Stone is added to Support Engineer
- **THEN** a draft is saved

#### Scenario: Case 6 - add again after withdrawal
- **WHEN** Carla Nube is added to Support Engineer
- **THEN** a new draft is saved and the withdrawn application is unchanged

#### Scenario: Case 7 - closed opening
- **WHEN** any candidate is added to Bookkeeper
- **THEN** the response is 409 `OPENING_CLOSED`

#### Scenario: Already active
- **WHEN** Ivan Marsh is added to Sales Representative
- **THEN** the response is 409 `ALREADY_ACTIVE`, saying he has a draft there

#### Scenario: Drafts do not reserve
- **WHEN** Peter Vale, with drafts at two clients, is added to Support Engineer
- **THEN** a third draft is saved

### Requirement: Present a draft
Source: rules 1, 3, 5. The system SHALL present a draft when its opening is open, the candidate is not reserved for another client, and the candidate has a summary. Otherwise it SHALL change nothing and return 409 with a code, a reason and a fix.

#### Scenario: Present a draft
- **WHEN** Peter Vale's draft for Customer Support Agent is presented
- **THEN** it is presented

#### Scenario: Case 4 - no summary
- **GIVEN** Naledi Stone has a draft for Support Engineer
- **WHEN** it is presented
- **THEN** the response is 409 `SUMMARY_REQUIRED`
- **AND** after a summary is saved, presenting it works

#### Scenario: Draft with another client while reserved
- **GIVEN** Peter Vale is presented to Customer Support Agent
- **WHEN** his draft for Sales Representative is presented
- **THEN** the response is 409 `RESERVED_FOR_OTHER_CLIENT` and the draft is unchanged

#### Scenario: Two openings from the same client
- **GIVEN** Tomas Quill has a draft for Office Assistant
- **WHEN** it is presented
- **THEN** he has two presented applications with Example Dental

#### Scenario: Opening closed after the draft was added
- **GIVEN** a draft whose opening is now closed
- **WHEN** it is presented
- **THEN** the response is 409 `OPENING_CLOSED`

#### Scenario: Not a draft
- **WHEN** Tomas Quill's presented application is presented again
- **THEN** the response is 409 `NOT_A_DRAFT`

### Requirement: Withdraw an application
Source: rules 3, 6. The system SHALL withdraw a draft or presented application, with immediate effect. The request SHALL include the status the recruiter saw; if the application has since been presented, the system SHALL change nothing and return 409 `STATUS_CHANGED`.

#### Scenario: Case 3 - withdrawal frees the candidate
- **WHEN** Tomas Quill is withdrawn from Customer Support Agent and then added to Sales Representative
- **THEN** a draft is saved

#### Scenario: Still reserved until every presented application is withdrawn
- **GIVEN** Tomas Quill is presented to both Customer Support Agent and Office Assistant
- **WHEN** only one of them is withdrawn
- **THEN** adding him to Sales Representative returns 409 `RESERVED_FOR_OTHER_CLIENT`

#### Scenario: Already withdrawn
- **WHEN** Carla Nube's withdrawn application is withdrawn
- **THEN** the response is 409 `ALREADY_WITHDRAWN`

#### Scenario: Presented while the screen showed a draft
- **GIVEN** Omar's screen shows Peter Vale's draft for Customer Support Agent, and Dana has since presented it
- **WHEN** Omar withdraws it as a draft
- **THEN** the response is 409 `STATUS_CHANGED` and it stays presented

### Requirement: Rules hold for simultaneous actions
Source: "They must also hold when two recruiters act at the same moment". The system SHALL process changes to one candidate one at a time, so each decision uses the result of the previous one.

#### Scenario: Case 8 - present to two clients at once
- **WHEN** Dana presents Peter Vale to Customer Support Agent and Omar to Sales Representative at the same moment
- **THEN** exactly one succeeds and the other gets 409 `RESERVED_FOR_OTHER_CLIENT`
- **AND** exactly one presented application is saved

#### Scenario: Same add twice at once
- **WHEN** two recruiters add Lucia Ferro to Customer Support Agent at the same moment
- **THEN** exactly one draft is saved and the other request gets 409 `ALREADY_ACTIVE`

#### Scenario: Add and present to different clients at once
- **GIVEN** Lucia Ferro has a draft for Customer Support Agent
- **WHEN** one recruiter presents it while another adds her to Sales Representative
- **THEN** the result matches one of the two possible orders: both succeed, or the add gets 409 `RESERVED_FOR_OTHER_CLIENT`

#### Scenario: Different candidates do not wait
- **WHEN** a change to Peter Vale is in progress
- **THEN** a change to Lucia Ferro completes without waiting for it
