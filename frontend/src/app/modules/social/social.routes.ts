import { Routes } from '@angular/router';
import { CreateBlog } from './blog-authoring/create-blog/create-blog';
import { EditBlog } from './blog-authoring/edit-blog/edit-blog';
import { MyBlogs } from './blog-authoring/my-blogs/my-blogs';
import { BlogDetail } from './blog-reading/blog-detail/blog-detail';
import { BlogList } from './blog-reading/blog-list/blog-list';
import { TourBlogs } from './blog-reading/tour-blogs/tour-blogs';
import { ChronicleTimeline } from './club-chronicle/chronicle-timeline/chronicle-timeline';
import { EditEntry } from './club-chronicle/edit-entry/edit-entry';
import { EntryDetail } from './club-chronicle/entry-detail/entry-detail';
import { RecordEntry } from './club-chronicle/record-entry/record-entry';
import { ClubList } from './club-management/club-list/club-list';
import { CreateClub } from './club-management/create-club/create-club';
import { EditClub } from './club-management/edit-club/edit-club';
import { ClubDetail } from './club-membership/club-detail/club-detail';
import { ClubMembers } from './club-membership/club-members/club-members';
import { Profile } from './follow-management/profile/profile';
import { OutingWrapUp } from './outing-closing/outing-wrap-up/outing-wrap-up';
import { PlanOuting } from './outing-planning/plan-outing/plan-outing';
import { EditIdentity } from './profile-editing/edit-identity/edit-identity';
import { ViewedProfile } from './profile-viewing/viewed-profile/viewed-profile';

export const socialRoutes: Routes = [
  { path: '', component: BlogList },
  { path: 'mine', component: MyBlogs },
  { path: 'create', component: CreateBlog },
  { path: 'clubs', component: ClubList },
  { path: 'clubs/create', component: CreateClub },
  // Invitations stand at the top of the club list. The path stays, because it was a page of its
  // own; it is before 'clubs/:id', or "invitations" would be read as a club ID.
  { path: 'clubs/invitations', component: ClubList },
  // Before 'clubs/:id', next to the other club paths; 'new' before ':entryId'.
  { path: 'clubs/:id/chronicle', component: ChronicleTimeline },
  { path: 'clubs/:id/chronicle/new', component: RecordEntry },
  { path: 'clubs/:id/chronicle/:entryId', component: EntryDetail },
  { path: 'clubs/:id/chronicle/:entryId/edit', component: EditEntry },
  { path: 'clubs/:id/members', component: ClubMembers },
  { path: 'clubs/:id/outing/new', component: PlanOuting },
  { path: 'clubs/:id/outing/:outingId/wrap-up', component: OutingWrapUp },
  { path: 'clubs/:id/edit', component: EditClub },
  { path: 'clubs/:id', component: ClubDetail },
  // People are searched on the profile; the search keeps its own path, because others link to it.
  { path: 'users', component: Profile, data: { startSection: 'find' } },
  // Another user's profile, carrying their id. Two segments, so it sits above the catch-all ':id'
  // (one segment) and does not clash with the exact 'users' search path above.
  { path: 'users/:userId', component: ViewedProfile },
  // Before ':id/edit', or 'profile/edit' would be read as a blog ID with 'edit'.
  { path: 'profile/edit', component: EditIdentity },
  { path: 'profile', component: Profile, data: { startSection: 'followers' } },
  // Before ':id', so 'tours' is not read as a blog ID.
  { path: 'tours/:tourId', component: TourBlogs },
  { path: ':id/edit', component: EditBlog },
  { path: ':id', component: BlogDetail },
];
