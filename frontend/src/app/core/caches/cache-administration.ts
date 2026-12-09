import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const BASE_URL = '/api/administration/caches';

@Injectable({ providedIn: 'root' })
export class CacheAdministration {
  private readonly http = inject(HttpClient);

  async clear(name: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${encodeURIComponent(name)}/entries`));
  }
}
