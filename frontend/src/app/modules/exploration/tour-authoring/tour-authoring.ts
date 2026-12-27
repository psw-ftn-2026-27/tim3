import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateTourDto,
  DefineKeyPointsDto,
  OfferTrialDto,
  PublishTourDto,
  RecordKeyPointDto,
  TourDto,
  TransportTimeDto,
} from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourAuthoring {
  private readonly http = inject(HttpClient);

  async create(dto: CreateTourDto): Promise<TourDto> {
    return firstValueFrom(this.http.post<TourDto>(BASE_URL, dto));
  }

  async publish(id: string, dto: PublishTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, dto));
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/archive`, {}));
  }

  async reactivate(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reactivate`, {}));
  }

  async addTransportTime(id: string, dto: TransportTimeDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/transport-times`, dto));
  }

  async defineKeyPoints(id: string, dto: DefineKeyPointsDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}/key-points`, dto));
  }

  async offerTrial(id: string, dto: OfferTrialDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}/trial`, dto));
  }

  async withdrawTrial(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}/trial`));
  }

  async recordKeyPoint(id: string, keyPointId: string, dto: RecordKeyPointDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${id}/audio-guide/recordings/${keyPointId}`, dto),
    );
  }

  async removeRecording(id: string, keyPointId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${id}/audio-guide/recordings/${keyPointId}`),
    );
  }

  async publishAudioGuide(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/audio-guide/publish`, {}));
  }
}
