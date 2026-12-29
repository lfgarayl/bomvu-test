import { Routes } from '@angular/router';
import { CandidateList } from './candidates/candidate-list';
import { ProfilePage } from './profile/profile-page';

export const routes: Routes = [
  { path: 'candidates', component: CandidateList, title: 'Candidates - Bomvu' },
  { path: 'candidates/:id', component: ProfilePage, title: 'Candidate - Bomvu' },
  { path: '**', redirectTo: 'candidates' },
];
