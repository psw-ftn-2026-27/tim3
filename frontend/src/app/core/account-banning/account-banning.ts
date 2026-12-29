import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BanAccountDto } from '../../shared/api/identity';

const BASE_URL = '/api/identity/accounts';

@Injectable({ providedIn: 'root' })
export class AccountBanning {
  private readonly http = inject(HttpClient);

  async ban(userId: string, dto: BanAccountDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${userId}/ban`, dto));
  }

  async lift(userId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${userId}/lift-ban`, null));
  }
}
