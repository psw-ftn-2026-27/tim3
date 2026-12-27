import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { UpdateIdentityDto } from '../api/social-api-types';

const BASE_URL = '/api/social/profile/identity';

@Injectable({ providedIn: 'root' })
export class ProfileEditing {
  private readonly http = inject(HttpClient);

  async updateIdentity(dto: UpdateIdentityDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(BASE_URL, dto));
  }
}
