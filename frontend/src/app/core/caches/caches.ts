import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CacheOverviewDto } from '../../shared/api/administration';
import { serverMessage } from '../../shared/util/server-message';
import { CacheAdministration } from './cache-administration';

@Component({
  imports: [RouterLink],
  selector: 'app-caches',
  styleUrl: './caches.scss',
  templateUrl: './caches.html',
})
export class Caches {
  private readonly cacheAdministration = inject(CacheAdministration);

  protected readonly caches = httpResource<CacheOverviewDto[]>(() => '/api/administration/caches');

  protected readonly cachesErrorStatus = computed(() => {
    const failure = this.caches.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  // The server leaves out the hit ratio while a cache has had no lookups, so the page shows a dash
  // instead of 0 %.
  protected hitPercentage(hitRatio: number | null): string {
    return hitRatio === null ? '—' : `${Math.round(hitRatio * 100)} %`;
  }

  // No confirmation: a cleared cache fills itself again on the next lookups.
  protected async clear(name: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await this.cacheAdministration.clear(name);
      this.caches.reload();
      this.success.set(`Cache ${name} is cleared.`);
    } catch (failure) {
      this.error.set(serverMessage(failure, `Could not clear cache ${name}.`));
    } finally {
      this.pending.set(false);
    }
  }
}
