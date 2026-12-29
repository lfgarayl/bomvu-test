// Shapes from docs/api-contract.md

export interface Recruiter {
  id: string;
  name: string;
}

export interface Page<T> {
  items: T[];
  total: number;
}

export interface Block {
  code: string;
  reason: string;
  fix: string;
}

export interface Refusal extends Block {
  currentSummary?: string; // SUMMARY_CHANGED only
}

export interface CandidateListItem {
  id: string;
  name: string;
  role: string;
}

export interface CandidateProfile {
  id: string;
  name: string;
  role: string;
  summary: string;
  applications: ApplicationItem[];
}

export type ApplicationStatus = 'draft' | 'presented' | 'withdrawn';

export interface ApplicationItem {
  id: string;
  openingTitle: string;
  clientName: string;
  status: ApplicationStatus;
  changedBy: string | null;
  presentBlock: Block | null;
}

export interface OpeningItem {
  id: string;
  title: string;
  clientName: string;
  addBlock: Block | null;
}
