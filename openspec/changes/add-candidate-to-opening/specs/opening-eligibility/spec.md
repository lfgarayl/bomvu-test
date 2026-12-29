# Spec Delta

## Purpose

Tells the recruiter, before they try, whether the candidate can be added to each opening, and if not, why and what to do.

## ADDED Requirements

### Requirement: Clear answer for every opening
Source: "What to build" 3. The profile SHALL list the openings, open ones first, with search and paging. Each SHALL show an Add button, or a visible reason and fix. The answer SHALL come from the same rules that decide the add.

#### Scenario: Can be added
- **WHEN** Lucia Ferro's openings are read
- **THEN** all four open openings can be added

#### Scenario: Case 2 - reserved
- **WHEN** Tomas Quill's openings are read
- **THEN** Sales Representative and Support Engineer are blocked with `RESERVED_FOR_OTHER_CLIENT`; the reason names Example Dental and the fix says to withdraw him from Customer Support Agent
- **AND** Office Assistant can be added

#### Scenario: Several presented applications
- **GIVEN** Tomas Quill is presented to both Example Dental openings
- **WHEN** his openings are read
- **THEN** the fix for Sales Representative names both applications

#### Scenario: Case 5 - already a draft
- **WHEN** Ivan Marsh's openings are read
- **THEN** Sales Representative is blocked with `ALREADY_ACTIVE`, saying he already has a draft there

#### Scenario: Case 7 - closed
- **WHEN** any candidate's openings are read
- **THEN** Bookkeeper is blocked with `OPENING_CLOSED`

#### Scenario: Several reasons
- **WHEN** Tomas Quill's openings are read
- **THEN** Bookkeeper shows `OPENING_CLOSED`, not the reservation

### Requirement: Short path
Source: "What to build" 2. A recruiter SHALL be able to add the candidate from the open profile in three clicks or fewer.

#### Scenario: Case 1 - clicks
- **GIVEN** Lucia Ferro's profile is open
- **WHEN** the recruiter clicks Add on Customer Support Agent
- **THEN** the draft appears in her applications after that one click

### Requirement: The screen refreshes after every action
Source: "always knows why a candidate can't be added" and rule 6. After an add, present, withdraw or summary save, the screen SHALL reload the applications and openings. If the server refused the action, it SHALL also show the reason and fix.

#### Scenario: Case 3 - freed on screen
- **GIVEN** Tomas Quill's profile is open
- **WHEN** he is withdrawn from Customer Support Agent
- **THEN** Sales Representative shows an Add button without reloading the page

#### Scenario: Someone else acted first
- **GIVEN** Peter Vale's profile is open
- **WHEN** another recruiter presents him to Example Dental and this recruiter then presents him to Sales Representative
- **THEN** the screen shows the reservation and the current applications
