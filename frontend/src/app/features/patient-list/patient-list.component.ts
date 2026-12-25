import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FindNearestResponse, MatchQuality, PatientDto } from '../../core/models';
import { BranchFinderApiService } from '../../core/services/branch-finder-api.service';
import { BranchResultCardComponent } from '../../shared/components/branch-result-card/branch-result-card.component';

@Component({
  selector: 'app-patient-list',
  standalone: true,
  imports: [CommonModule, FormsModule, BranchResultCardComponent],
  template: `
    <div class="space-y-5">
      <!-- Filter + Stats Bar -->
      <div class="bg-white rounded-2xl border border-slate-200 shadow-sm p-4 flex flex-wrap items-center justify-between gap-4">
        <div class="relative flex-1 min-w-[240px] max-w-md">
          <svg class="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
            <circle cx="11" cy="11" r="7" />
            <path stroke-linecap="round" stroke-linejoin="round" d="m20 20-3.5-3.5" />
          </svg>
          <input
            type="search"
            [ngModel]="searchQuery()"
            (ngModelChange)="searchQuery.set($event)"
            placeholder="Filter by name, patient ID, street, or village..."
            class="w-full rounded-xl border border-slate-300 pl-10 pr-3.5 py-2 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
          />
        </div>

        <div class="flex flex-wrap items-center gap-3 text-xs">
          <div class="px-3 py-1.5 rounded-xl bg-slate-100 text-slate-700 font-medium">
            Patients: <span class="font-bold text-slate-900">{{ filteredPatients().length }}</span>
          </div>
          <div class="px-3 py-1.5 rounded-xl bg-teal-50 text-teal-800 border border-teal-100 font-medium">
            Resolved: <span class="font-bold">{{ resolvedCount() }}</span>
          </div>
          <div class="px-3 py-1.5 rounded-xl bg-sky-50 text-sky-800 border border-sky-100 font-medium">
            Cache Hits: <span class="font-bold">{{ cacheHitCount() }}</span>
          </div>
        </div>
      </div>

      @if (errorMessage()) {
        <div class="rounded-xl bg-rose-50 border border-rose-200 px-4 py-3 text-xs text-rose-800">
          {{ errorMessage() }}
        </div>
      }

      <!-- Table + Detail Panel -->
      <div class="grid grid-cols-1 xl:grid-cols-12 gap-6 items-start">
        <div [class]="selectedPatient() ? 'xl:col-span-7' : 'xl:col-span-12'">
          <div class="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div class="overflow-x-auto">
              <table class="w-full text-left border-collapse">
                <thead>
                  <tr class="bg-slate-50 border-b border-slate-200 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
                    <th class="px-4 py-3">Patient</th>
                    <th class="px-4 py-3">Address</th>
                    <th class="px-4 py-3">Town / District</th>
                    <th class="px-4 py-3">Nearest Branch</th>
                    <th class="px-4 py-3 text-right">Action</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100 text-sm">
                  @if (isLoading()) {
                    <tr>
                      <td colspan="5" class="px-4 py-10 text-center text-slate-500 text-sm">
                        Loading patient records...
                      </td>
                    </tr>
                  } @else if (filteredPatients().length === 0) {
                    <tr>
                      <td colspan="5" class="px-4 py-10 text-center text-slate-500 text-sm">
                        No patients match your filter.
                      </td>
                    </tr>
                  } @else {
                    @for (patient of filteredPatients(); track patient.id) {
                      @let res = resultsMap()[patient.id];
                      @let loading = loadingIds().has(patient.id);
                      <tr
                        class="transition-colors hover:bg-slate-50/80"
                        [class.bg-teal-50/50]="selectedPatientId() === patient.id"
                      >
                        <td class="px-4 py-3 align-top">
                          <div class="font-semibold text-slate-900">{{ patient.fullName }}</div>
                          <div class="text-[11px] font-mono text-slate-500 mt-0.5">{{ patient.patientCode }}</div>
                        </td>
                        <td class="px-4 py-3 align-top max-w-xs">
                          <div class="text-slate-800">{{ patient.addressLine1 }}</div>
                          @if (patient.addressLine2) {
                            <div class="text-xs text-slate-500 mt-0.5">{{ patient.addressLine2 }}</div>
                          }
                        </td>
                        <td class="px-4 py-3 align-top whitespace-nowrap">
                          <div class="text-slate-800">{{ patient.cityOrVillage || '—' }}</div>
                          <div class="text-xs text-slate-500">{{ patient.district }}, {{ patient.state }}</div>
                        </td>
                        <td class="px-4 py-3 align-top">
                          @if (res?.nearestBranch; as nearest) {
                            <button
                              type="button"
                              (click)="selectedPatientId.set(patient.id)"
                              class="text-left group cursor-pointer"
                            >
                              <div class="font-semibold text-teal-800 group-hover:underline">
                                {{ nearest.branchName }}
                              </div>
                              <div class="flex flex-wrap items-center gap-1.5 mt-1">
                                <span class="text-xs font-medium text-slate-600 tabular-nums">
                                  {{ nearest.distanceKm.toFixed(1) }} km
                                </span>
                                <span
                                  class="px-1.5 py-0.5 rounded text-[10px] font-semibold border"
                                  [class]="badgeClass(res.matchQuality)"
                                >
                                  {{ shortQuality(res.matchQuality) }}
                                </span>
                                @if (res.isFromCache) {
                                  <span class="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-sky-100 text-sky-700">
                                    CACHE
                                  </span>
                                }
                              </div>
                            </button>
                          } @else {
                            <span class="text-xs text-slate-400">Not resolved yet</span>
                          }
                        </td>
                        <td class="px-4 py-3 align-top text-right whitespace-nowrap">
                          <button
                            type="button"
                            (click)="findForPatient(patient)"
                            [disabled]="loading"
                            title="Find nearest Aravind branch"
                            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-teal-700 hover:bg-teal-800 disabled:bg-teal-400 text-white text-xs font-semibold shadow-sm transition cursor-pointer disabled:cursor-not-allowed"
                          >
                            @if (loading) {
                              <svg class="w-3.5 h-3.5 animate-spin" viewBox="0 0 24 24" fill="none">
                                <circle cx="12" cy="12" r="10" stroke="currentColor" stroke-opacity="0.3" stroke-width="3"></circle>
                                <path d="M22 12a10 10 0 0 1-10 10" stroke="currentColor" stroke-width="3" stroke-linecap="round"></path>
                              </svg>
                              Finding
                            } @else {
                              <svg class="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2">
                                <circle cx="11" cy="11" r="7" />
                                <path stroke-linecap="round" stroke-linejoin="round" d="m20 20-3.5-3.5" />
                              </svg>
                              Find
                            }
                          </button>
                        </td>
                      </tr>
                    }
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>

        @if (selectedPatient(); as sel) {
          <aside class="xl:col-span-5 sticky top-4 space-y-3">
            <div class="flex items-center justify-between px-1">
              <div class="text-xs font-semibold text-slate-600">
                Selected: <span class="text-slate-900">{{ sel.fullName }}</span>
                <span class="font-mono text-slate-400 ml-1">({{ sel.patientCode }})</span>
              </div>
              <button
                type="button"
                (click)="selectedPatientId.set(null)"
                class="text-xs text-slate-500 hover:text-slate-800 cursor-pointer"
              >
                Close
              </button>
            </div>
            <app-branch-result-card
              [result]="resultsMap()[sel.id] ?? null"
              [title]="sel.fullName + ' — Nearest Branch'"
            />
          </aside>
        }
      </div>
    </div>
  `,
})
export class PatientListComponent {
  private readonly api = inject(BranchFinderApiService);

  readonly patients = input<PatientDto[]>([]);
  readonly isLoading = input<boolean>(false);

  protected readonly searchQuery = signal('');
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly loadingIds = signal<Set<string>>(new Set());
  protected readonly resultsMap = signal<Record<string, FindNearestResponse>>({});
  protected readonly selectedPatientId = signal<string | null>(null);

  protected readonly filteredPatients = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const list = this.patients();
    if (!q) {
      return list;
    }
    return list.filter((p) =>
      [p.fullName, p.patientCode, p.addressLine1, p.addressLine2, p.cityOrVillage, p.district]
        .filter(Boolean)
        .some((field) => field!.toLowerCase().includes(q))
    );
  });

  protected readonly selectedPatient = computed(() => {
    const id = this.selectedPatientId();
    if (!id) {
      return null;
    }
    return this.patients().find((p) => p.id === id) ?? null;
  });

  protected readonly resolvedCount = computed(() => Object.keys(this.resultsMap()).length);

  protected readonly cacheHitCount = computed(
    () => Object.values(this.resultsMap()).filter((r) => r.isFromCache).length
  );

  protected async findForPatient(patient: PatientDto): Promise<void> {
    this.errorMessage.set(null);
    const nextLoading = new Set(this.loadingIds());
    nextLoading.add(patient.id);
    this.loadingIds.set(nextLoading);

    try {
      const response = await this.api.findNearestBranch({
        addressLine1: patient.addressLine1,
        addressLine2: patient.addressLine2,
        cityOrVillage: patient.cityOrVillage,
        district: patient.district,
        state: patient.state,
        country: patient.country,
        patientId: patient.id,
        maxAlternatives: 4,
      });

      this.resultsMap.update((current) => ({
        ...current,
        [patient.id]: response,
      }));
      this.selectedPatientId.set(patient.id);
    } catch {
      this.errorMessage.set(
        `Failed to resolve nearest branch for ${patient.fullName}. Check that the backend API is running.`
      );
    } finally {
      const updated = new Set(this.loadingIds());
      updated.delete(patient.id);
      this.loadingIds.set(updated);
    }
  }

  protected shortQuality(quality: MatchQuality): string {
    switch (quality) {
      case 'EXACT':
        return 'EXACT';
      case 'APPROXIMATE_VILLAGE':
        return 'VILLAGE';
      case 'UNCERTAIN':
        return 'UNCERTAIN';
    }
  }

  protected badgeClass(quality: MatchQuality): string {
    switch (quality) {
      case 'EXACT':
        return 'bg-emerald-50 text-emerald-700 border-emerald-200';
      case 'APPROXIMATE_VILLAGE':
        return 'bg-amber-50 text-amber-700 border-amber-200';
      case 'UNCERTAIN':
        return 'bg-rose-50 text-rose-700 border-rose-200';
    }
  }
}
