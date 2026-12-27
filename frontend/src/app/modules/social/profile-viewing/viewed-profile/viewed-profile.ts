import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ViewedProfileDto } from '../../api/social-api-types';
import { EarnedIdentity } from '../earned-identity/earned-identity';

@Component({
  imports: [RouterLink, EarnedIdentity],
  selector: 'app-viewed-profile',
  styleUrl: './viewed-profile.scss',
  templateUrl: './viewed-profile.html',
})
export class ViewedProfile {
  readonly userId = input.required<string>();

  protected readonly profile = httpResource<ViewedProfileDto>(
    () => `/api/social/profiles/${this.userId()}`,
  );

  protected readonly profileErrorStatus = computed(() => {
    const failure = this.profile.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
}
