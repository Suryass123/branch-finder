import { CommonModule } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { BranchDistanceDto, FindNearestResponse, MatchQuality } from '../../../core/models';

@Component({
  selector: 'app-branch-result-card',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (result(); as res) {
      <div class="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden animate-fade-in-up">
        <!-- Header Bar -->
        <div class="px-5 py-3.5 bg-slate-50 border-b border-slate-200 flex flex-wrap items-center justify-between gap-2">
          <div class="flex items-center gap-2">
            <span class="inline-flex items-center justify-center w-6 h-6 rounded-full bg-teal-100 text-teal-700">
              <svg class="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2">
                <path stroke-linecap="round" stroke-linejoin="round" d="M12 21s-7-5.686-7-11a7 7 0 1 1 14 0c0 5.314-7 11-7 11Z" />
                <circle cx="12" cy="10" r="2.5" />
              </svg>
            </span>
            <h3 class="text-sm font-semibold text-slate-800">
              {{ title() }}
            </h3>
          </div>

          <div class="flex items-center gap-2">
            <span
              class="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-[11px] font-semibold tracking-wide"
              [class]="sourceBadgeClass(res)"
            >
              @if (res.isFromCache) {
                <svg class="w-3 h-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                  <path stroke-linecap="round" stroke-linejoin="round" d="M12 6v6l4 2m6-2a10 10 0 1 1-20 0 10 10 0 0 1 20 0Z" />
                </svg>
                CACHED
              } @else if (res.geocodeSource === 'LIVE') {
                LIVE GMAPS
              } @else {
                MOCK DEMO
              }
            </span>

            <span
              class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold tracking-wide border"
              [class]="matchQualityBadgeClass(res.matchQuality)"
            >
              <span class="w-1.5 h-1.5 rounded-full" [class]="matchQualityDotClass(res.matchQuality)"></span>
              {{ matchQualityLabel(res.matchQuality) }}
            </span>
          </div>
        </div>

        <div class="p-5 space-y-5">
          @if (res.warning) {
            <div class="flex items-start gap-2.5 rounded-xl bg-amber-50 border border-amber-200 px-3.5 py-2.5 text-xs text-amber-900">
              <svg class="w-4 h-4 text-amber-600 shrink-0 mt-0.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <path stroke-linecap="round" stroke-linejoin="round" d="M12 9v4m0 4h.01M10.29 3.86 1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0Z" />
              </svg>
              <span>{{ res.warning }}</span>
            </div>
          }

          @if (res.nearestBranch; as nearest) {
            <!-- Primary Nearest Branch Highlight -->
            <div class="rounded-xl bg-gradient-to-br from-teal-700 to-teal-900 text-white p-5 shadow-sm">
              <div class="flex items-start justify-between gap-4">
                <div class="space-y-1.5 min-w-0 flex-1">
                  <div class="flex flex-wrap items-center gap-2">
                    <span class="text-[11px] font-semibold uppercase tracking-wider text-teal-200">
                      Recommended Nearest Branch
                    </span>
                    <span class="px-2 py-0.5 rounded-md bg-white/15 text-[11px] font-medium text-white">
                      {{ nearest.branchType }}
                    </span>
                  </div>
                  <div class="text-2xl font-bold tracking-tight">
                    {{ nearest.branchName }}
                  </div>
                  <div class="text-xs text-teal-100/95 flex items-start gap-1.5 leading-relaxed">
                    <svg class="w-3.5 h-3.5 shrink-0 mt-0.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                      <path stroke-linecap="round" stroke-linejoin="round" d="M12 21s-7-5.686-7-11a7 7 0 1 1 14 0c0 5.314-7 11-7 11Z" />
                      <circle cx="12" cy="10" r="2.5" />
                    </svg>
                    <span>
                      {{ nearest.branchAddress || (nearest.latitude.toFixed(5) + ', ' + nearest.longitude.toFixed(5)) }}
                    </span>
                  </div>
                </div>

                <div class="text-right shrink-0 pl-2">
                  <div class="text-[11px] font-medium uppercase tracking-wider text-teal-200">Road Distance</div>
                  <div class="text-3xl font-bold tabular-nums leading-tight whitespace-nowrap">
                    {{ nearest.distanceKm.toFixed(1) }}
                    <span class="text-sm font-medium text-teal-200">km</span>
                  </div>
                  @if (nearest.durationMinutes !== null && nearest.durationMinutes !== undefined) {
                    <div class="text-[11px] text-teal-100/90 tabular-nums mt-0.5">
                      ~{{ Math.round(nearest.durationMinutes) }} min drive
                    </div>
                  }
                  <a
                    [href]="directionsUrl(res, nearest)"
                    target="_blank"
                    rel="noopener noreferrer"
                    class="mt-2 inline-flex items-center gap-1 text-xs font-medium text-teal-100 hover:text-white underline underline-offset-2 whitespace-nowrap"
                  >
                    Open in Maps
                    <svg class="w-3 h-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                      <path stroke-linecap="round" stroke-linejoin="round" d="M7 17 17 7M7 7h10v10" />
                    </svg>
                  </a>
                </div>
              </div>
            </div>

            <!-- Metadata Strip -->
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
              <div class="sm:col-span-2 rounded-lg bg-slate-50 border border-slate-200 px-3 py-2">
                <div class="text-slate-500 font-medium">Patient Address Resolved</div>
                <div class="text-slate-800 mt-0.5">{{ res.resolvedAddress || res.queryAddress }}</div>
              </div>
              <div class="rounded-lg bg-slate-50 border border-slate-200 px-3 py-2">
                <div class="text-slate-500 font-medium">Match Classification</div>
                <div class="text-slate-800 mt-0.5">{{ res.matchQualityReason }}</div>
              </div>
              <div class="rounded-lg bg-slate-50 border border-slate-200 px-3 py-2">
                <div class="text-slate-500 font-medium">Patient Coordinates</div>
                <div class="text-slate-800 font-mono mt-0.5">
                  @if (res.resolvedLatitude !== null && res.resolvedLongitude !== null) {
                    {{ res.resolvedLatitude.toFixed(5) }}, {{ res.resolvedLongitude.toFixed(5) }}
                    @if (res.locationType) {
                      <span class="text-slate-500 font-sans ml-1">({{ res.locationType }})</span>
                    }
                  } @else {
                    —
                  }
                </div>
              </div>
            </div>

            <!-- Top Alternatives -->
            @if (res.alternatives.length > 0) {
              <div>
                <h4 class="text-xs font-semibold uppercase tracking-wider text-slate-500 mb-2.5">
                  Top Alternative Branches
                </h4>
                <div class="divide-y divide-slate-100 border border-slate-200 rounded-xl overflow-hidden">
                  @for (alt of res.alternatives; track alt.branchId; let i = $index) {
                    <div class="px-3.5 py-2.5 flex items-center justify-between gap-3 bg-white hover:bg-slate-50/80 transition-colors">
                      <div class="flex items-center gap-3 min-w-0">
                        <span class="w-5 h-5 rounded-full bg-slate-100 text-slate-600 text-[11px] font-semibold flex items-center justify-center shrink-0">
                          {{ i + 2 }}
                        </span>
                        <div class="min-w-0">
                          <div class="text-sm font-medium text-slate-800 truncate">{{ alt.branchName }}</div>
                          <div class="text-[11px] text-slate-500">{{ alt.branchType }}</div>
                        </div>
                      </div>
                      <div class="flex items-center gap-3 shrink-0">
                        <div class="hidden sm:block w-20 h-1.5 rounded-full bg-slate-100 overflow-hidden">
                          <div
                            class="h-full rounded-full bg-teal-500"
                            [style.width.%]="distanceBarPercent(alt.distanceKm)"
                          ></div>
                        </div>
                        <div class="text-right w-20 shrink-0">
                          <div class="text-sm font-semibold text-slate-700 tabular-nums">
                            {{ alt.distanceKm.toFixed(1) }} km
                          </div>
                          @if (alt.durationMinutes !== null && alt.durationMinutes !== undefined) {
                            <div class="text-[11px] text-slate-500 tabular-nums">
                              ~{{ Math.round(alt.durationMinutes) }} min
                            </div>
                          }
                        </div>
                      </div>
                    </div>
                  }
                </div>
              </div>
            }
          } @else {
            <div class="rounded-xl bg-rose-50 border border-rose-200 p-4 text-sm text-rose-800">
              <div class="font-semibold">No branch match found</div>
              <div class="text-xs mt-1 text-rose-700">{{ res.matchQualityReason }}</div>
            </div>
          }
        </div>
      </div>
    }
  `,
})
export class BranchResultCardComponent {
  protected readonly Math = Math;
  readonly result = input<FindNearestResponse | null>(null);
  readonly title = input<string>('Nearest Branch Resolution');

  protected readonly maxAlternativeDistance = computed(() => {
    const res = this.result();
    if (!res || res.alternatives.length === 0) {
      return 1;
    }
    return Math.max(...res.alternatives.map((a) => a.distanceKm), 1);
  });

  protected distanceBarPercent(km: number): number {
    const ratio = (km / this.maxAlternativeDistance()) * 100;
    return Math.max(12, Math.min(100, Math.round(ratio)));
  }

  protected matchQualityLabel(quality: MatchQuality): string {
    switch (quality) {
      case 'EXACT':
        return 'EXACT';
      case 'APPROXIMATE_VILLAGE':
        return 'APPROX. VILLAGE';
      case 'UNCERTAIN':
        return 'UNCERTAIN';
    }
  }

  protected matchQualityBadgeClass(quality: MatchQuality): string {
    switch (quality) {
      case 'EXACT':
        return 'bg-emerald-50 text-emerald-800 border-emerald-200';
      case 'APPROXIMATE_VILLAGE':
        return 'bg-amber-50 text-amber-800 border-amber-200';
      case 'UNCERTAIN':
        return 'bg-rose-50 text-rose-800 border-rose-200';
    }
  }

  protected matchQualityDotClass(quality: MatchQuality): string {
    switch (quality) {
      case 'EXACT':
        return 'bg-emerald-500';
      case 'APPROXIMATE_VILLAGE':
        return 'bg-amber-500';
      case 'UNCERTAIN':
        return 'bg-rose-500';
    }
  }

  protected sourceBadgeClass(res: FindNearestResponse): string {
    if (res.isFromCache) {
      return 'bg-sky-100 text-sky-800';
    }
    return res.geocodeSource === 'LIVE'
      ? 'bg-emerald-100 text-emerald-800'
      : 'bg-slate-200 text-slate-700';
  }

  protected directionsUrl(res: FindNearestResponse, branch: BranchDistanceDto): string {
    const destination = branch.branchAddress?.trim()
      ? branch.branchAddress.trim()
      : `${branch.latitude},${branch.longitude}`;
    const encodedDestination = encodeURIComponent(destination);
    if (res.resolvedLatitude !== null && res.resolvedLongitude !== null) {
      return `https://www.google.com/maps/dir/?api=1&origin=${res.resolvedLatitude},${res.resolvedLongitude}&destination=${encodedDestination}`;
    }
    return `https://www.google.com/maps/search/?api=1&query=${encodedDestination}`;
  }
}
