import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveNeighbourhoodDto } from '../../shared/api/maps';

const BASE_URL = '/api/maps/neighbourhoods';

@Injectable({ providedIn: 'root' })
export class NeighbourhoodAuthoring {
  private readonly http = inject(HttpClient);

  async add(dto: SaveNeighbourhoodDto): Promise<void> {
    await firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async change(id: string, dto: SaveNeighbourhoodDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
