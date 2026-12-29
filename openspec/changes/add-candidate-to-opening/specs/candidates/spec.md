# Spec Delta

## Purpose

Lets a recruiter find a candidate, read the profile, act on their applications and edit the summary.

## ADDED Requirements

### Requirement: Candidate list
Source: "What to build" 1. The system SHALL list candidates by name in pages, with a search box over name and role that ignores case.

#### Scenario: Search by name
- **WHEN** the recruiter searches "lucia"
- **THEN** only Lucia Ferro is listed

#### Scenario: Search by role
- **WHEN** the recruiter searches "sales"
- **THEN** Ivan Marsh and Peter Vale are listed

#### Scenario: No matches
- **WHEN** the recruiter searches "zzz"
- **THEN** the screen says no candidates match

### Requirement: Profile applications
Source: "What to build" 4. The profile SHALL show the candidate's applications with opening, client and status. Active ones SHALL have a Withdraw button. Drafts SHALL have a Present button, or the reason they can't be presented and the fix.

#### Scenario: Case 4 - taken to the summary
- **GIVEN** Naledi Stone has a draft for Support Engineer
- **WHEN** her profile is shown
- **THEN** the draft says she needs a summary, with a button that opens the summary editor with the cursor in it

#### Scenario: Withdrawn applications
- **WHEN** Carla Nube's profile is shown
- **THEN** her withdrawn application is listed with no buttons

#### Scenario: Confirm withdrawing a presented application
- **WHEN** the recruiter clicks Withdraw on Tomas Quill's presented application
- **THEN** the screen asks for confirmation, and nothing changes if they cancel

#### Scenario: Withdraw a draft
- **WHEN** the recruiter clicks Withdraw on Ivan Marsh's draft
- **THEN** it is withdrawn without confirmation

### Requirement: Edit the summary
Source: "What to build" 5 and rule 5. A recruiter SHALL be able to edit the summary, trimmed and up to 2,000 characters.

#### Scenario: Save
- **WHEN** a summary is saved for Naledi Stone
- **THEN** her profile shows it and her drafts can be presented if no other rule blocks them

#### Scenario: Only spaces
- **WHEN** a summary with only spaces is saved
- **THEN** it is stored as empty

#### Scenario: Too long
- **WHEN** a summary of 2,001 characters is saved
- **THEN** the response is 400 and the old summary is unchanged

### Requirement: Simultaneous summary edits
Source: assumption A13. A save SHALL include the summary the recruiter started from. If the stored summary is different, the system SHALL save nothing and return 409 `SUMMARY_CHANGED` with a reason, a fix and the current summary. The starting summary SHALL be the one shown when the editor opened, and only this warning may replace it.

#### Scenario: Second save is warned
- **GIVEN** Dana and Omar both opened Lucia Ferro's summary editor
- **WHEN** Dana saves and then Omar saves
- **THEN** Dana's summary is stored and Omar gets 409 `SUMMARY_CHANGED`
- **AND** Omar's screen shows Dana's summary and keeps his text in the editor

#### Scenario: Save again after the warning
- **GIVEN** Omar was warned and has seen Dana's summary
- **WHEN** he saves again
- **THEN** his summary is stored

#### Scenario: Refresh while editing
- **GIVEN** Omar is editing Lucia Ferro's summary and Dana has saved a new one
- **WHEN** Omar adds Lucia to an opening, which refreshes the profile, and then saves his summary
- **THEN** his text was not lost and he gets 409 `SUMMARY_CHANGED`

#### Scenario: Two saves at the same moment
- **WHEN** Dana and Omar save different summaries for Lucia Ferro at the same moment
- **THEN** exactly one is stored and the other gets 409 `SUMMARY_CHANGED`

### Requirement: Recruiter menu
Source: "You don't need a login". The app SHALL have a menu to choose the recruiter, with one already selected and the choice remembered in the browser. Every change to an application SHALL record who made it.

#### Scenario: Recorded on the application
- **WHEN** Omar presents a draft
- **THEN** the application shows Omar made the last change

#### Scenario: Sample applications
- **WHEN** an application from the sample data has not been changed
- **THEN** no recruiter is shown for it

#### Scenario: Unknown recruiter
- **WHEN** an application is changed with a missing or unknown recruiter id
- **THEN** the response is 400 `UNKNOWN_RECRUITER` and nothing is saved
