# Spec Delta

## Purpose

Makes the app ready to try on first start, keeps changes after a restart, and returns it to the sample data on request.

## ADDED Requirements

### Requirement: First load and persistence
Source: "Data must still be there after a restart". The system SHALL load the sample data when the database is empty, and SHALL NOT change existing data on later starts.

#### Scenario: First start
- **WHEN** the app starts with an empty database
- **THEN** it has the 2 recruiters, 3 clients, 5 openings, 6 candidates and 5 applications of the sample data

#### Scenario: Restart
- **GIVEN** a draft was added
- **WHEN** the app restarts
- **THEN** the draft is still there

### Requirement: Reset
Source: "Start each time from the sample data". The system SHALL replace all data with the sample data in one transaction, from a button that asks for confirmation and from one command.

#### Scenario: Reset after changes
- **GIVEN** applications and summaries were changed
- **WHEN** the data is reset
- **THEN** the data equals the sample data

#### Scenario: Reset during a change
- **WHEN** a reset and an add run at the same moment
- **THEN** both finish without a server error, and the data is the sample data, with or without the added draft
