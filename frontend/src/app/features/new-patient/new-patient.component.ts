import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  FindNearestResponse,
  MasterLocationsResponse,
  PatientDto,
} from '../../core/models';
import { BranchFinderApiService } from '../../core/services/branch-finder-api.service';
import { BranchResultCardComponent } from '../../shared/components/branch-result-card/branch-result-card.component';

interface QuickSample {
  label: string;
  badge: string;
  addressLine1: string;
  addressLine2: string;
  cityOrVillage: string;
  district: string;
}

@Component({
  selector: 'app-new-patient',
  standalone: true,
  imports: [CommonModule, FormsModule, BranchResultCardComponent],
  template: `
    <div class="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
      <!-- Form Card -->
      <section class="lg:col-span-7 bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
        <div class="px-6 py-4 border-b border-slate-200 bg-slate-50/70 flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 class="text-base font-semibold text-slate-900">New Patient Entry</h2>
            <p class="text-xs text-slate-500 mt-0.5">
              Enter the patient's residential address to locate the closest Aravind Hospital or Vision Center.
            </p>
          </div>
          <span class="text-[11px] font-medium text-slate-500">* Address 1 required</span>
        </div>

        <form class="p-6 space-y-5" (ngSubmit)="onFindNearest()">
          <!-- Quick sample chips for easy POC testing -->
          <div class="flex flex-wrap items-center gap-2">
            <span class="text-[11px] font-medium text-slate-500">Quick test:</span>
            @for (sample of quickSamples; track sample.label) {
              <button
                type="button"
                (click)="applySample(sample)"
                class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full border border-slate-200 bg-slate-50 hover:bg-teal-50 hover:border-teal-200 text-xs text-slate-700 hover:text-teal-800 transition-colors cursor-pointer"
              >
                <span>{{ sample.label }}</span>
                <span class="text-[10px] font-semibold text-slate-400">{{ sample.badge }}</span>
              </button>
            }
          </div>

          <!-- Optional Patient Identity -->
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-1 border-t border-slate-100">
            <div>
              <label for="fullName" class="block text-xs font-medium text-slate-700 mb-1.5">
                Patient Name <span class="text-slate-400 font-normal">(optional)</span>
              </label>
              <input
                id="fullName"
                name="fullName"
                type="text"
                [ngModel]="fullName()"
                (ngModelChange)="fullName.set($event)"
                placeholder="e.g., Meenakshi Sundaram"
                class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
              />
            </div>

            <div>
              <label for="phone" class="block text-xs font-medium text-slate-700 mb-1.5">
                Phone Number <span class="text-slate-400 font-normal">(optional)</span>
              </label>
              <input
                id="phone"
                name="phone"
                type="tel"
                [ngModel]="phone()"
                (ngModelChange)="phone.set($event)"
                placeholder="e.g., 9842100000"
                class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
              />
            </div>
          </div>

          <!-- Address Fields -->
          <div class="space-y-4">
            <div>
              <label for="addressLine1" class="block text-xs font-medium text-slate-700 mb-1.5">
                Address 1 <span class="text-rose-500">*</span>
              </label>
              <input
                id="addressLine1"
                name="addressLine1"
                type="text"
                required
                [ngModel]="addressLine1()"
                (ngModelChange)="addressLine1.set($event); formError.set(null)"
                placeholder="Door no., street name, or primary landmark"
                class="w-full rounded-xl border px-3.5 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                [class]="addressLine1Error() ? 'border-rose-400 bg-rose-50/40' : 'border-slate-300'"
              />
              @if (addressLine1Error()) {
                <p class="text-xs text-rose-600 mt-1">{{ addressLine1Error() }}</p>
              }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label for="addressLine2" class="block text-xs font-medium text-slate-700 mb-1.5">
                  Address 2 <span class="text-slate-400 font-normal">(optional)</span>
                </label>
                <input
                  id="addressLine2"
                  name="addressLine2"
                  type="text"
                  [ngModel]="addressLine2()"
                  (ngModelChange)="addressLine2.set($event)"
                  placeholder="Area, landmark, or post office"
                  class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                />
              </div>

              <div>
                <label for="cityOrVillage" class="block text-xs font-medium text-slate-700 mb-1.5">
                  Town / City / Village
                </label>
                <input
                  id="cityOrVillage"
                  name="cityOrVillage"
                  type="text"
                  list="suggested-villages"
                  [ngModel]="cityOrVillage()"
                  (ngModelChange)="cityOrVillage.set($event)"
                  placeholder="e.g., Melur, Usilampatti, Vadipatti"
                  class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                />
                <datalist id="suggested-villages">
                  @for (v of suggestedVillages(); track v) {
                    <option [value]="v"></option>
                  }
                </datalist>
              </div>
            </div>

            <!-- District / State / Country Dropdowns -->
            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div>
                <label for="district" class="block text-xs font-medium text-slate-700 mb-1.5">
                  District
                </label>
                <select
                  id="district"
                  name="district"
                  [ngModel]="district()"
                  (ngModelChange)="district.set($event)"
                  class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                >
                  @for (d of filteredDistricts(); track d.code) {
                    <option [value]="d.name">{{ d.name }}</option>
                  }
                </select>
              </div>

              <div>
                <label for="state" class="block text-xs font-medium text-slate-700 mb-1.5">
                  State
                </label>
                <select
                  id="state"
                  name="state"
                  [ngModel]="state()"
                  (ngModelChange)="onStateChange($event)"
                  class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                >
                  @for (s of states(); track s.code) {
                    <option [value]="s.name">{{ s.name }}</option>
                  }
                </select>
              </div>

              <div>
                <label for="country" class="block text-xs font-medium text-slate-700 mb-1.5">
                  Country
                </label>
                <select
                  id="country"
                  name="country"
                  [ngModel]="country()"
                  (ngModelChange)="country.set($event)"
                  class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-600 transition"
                >
                  @for (c of countries(); track c.code) {
                    <option [value]="c.name">{{ c.name }}</option>
                  }
                </select>
              </div>
            </div>
          </div>

          @if (formError()) {
            <div class="rounded-xl bg-rose-50 border border-rose-200 px-3.5 py-2.5 text-xs text-rose-800">
              {{ formError() }}
            </div>
          }

          @if (saveSuccess()) {
            <div class="rounded-xl bg-emerald-50 border border-emerald-200 px-3.5 py-2.5 text-xs text-emerald-800 flex items-center gap-2">
              <svg class="w-4 h-4 text-emerald-600 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2">
                <path stroke-linecap="round" stroke-linejoin="round" d="m5 13 4 4L19 7" />
              </svg>
              <span>{{ saveSuccess() }}</span>
            </div>
          }

          <!-- Action Buttons -->
          <div class="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100">
            <button
              type="button"
              (click)="resetForm()"
              class="px-3.5 py-2 rounded-xl text-xs font-medium text-slate-600 hover:text-slate-900 hover:bg-slate-100 transition cursor-pointer"
            >
              Clear Form
            </button>

            <div class="flex flex-wrap items-center gap-3">
              <button
                type="submit"
                [disabled]="isFinding()"
                class="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-teal-700 hover:bg-teal-800 disabled:bg-teal-400 text-white text-sm font-semibold shadow-sm transition cursor-pointer disabled:cursor-not-allowed"
              >
                @if (isFinding()) {
                  <svg class="w-4 h-4 animate-spin" viewBox="0 0 24 24" fill="none">
                    <circle cx="12" cy="12" r="10" stroke="currentColor" stroke-opacity="0.3" stroke-width="3"></circle>
                    <path d="M22 12a10 10 0 0 1-10 10" stroke="currentColor" stroke-width="3" stroke-linecap="round"></path>
                  </svg>
                  Finding...
                } @else {
                  <svg class="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2">
                    <circle cx="11" cy="11" r="7" />
                    <path stroke-linecap="round" stroke-linejoin="round" d="m20 20-3.5-3.5" />
                  </svg>
                  Find Nearest Branch
                }
              </button>

              <button
                type="button"
                (click)="onSavePatient()"
                [disabled]="isSaving()"
                class="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-slate-900 hover:bg-slate-800 disabled:bg-slate-400 text-white text-sm font-semibold shadow-sm transition cursor-pointer disabled:cursor-not-allowed"
              >
                @if (isSaving()) {
                  Saving...
                } @else {
                  <svg class="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2Z" />
                    <path stroke-linecap="round" stroke-linejoin="round" d="M17 21v-8H7v8M7 3v5h8" />
                  </svg>
                  Save Patient
                }
              </button>
            </div>
          </div>
        </form>
      </section>

      <!-- Result Panel -->
      <aside class="lg:col-span-5">
        @if (nearestResult(); as res) {
          <app-branch-result-card [result]="res" title="Nearest Branch Result" />
        } @else {
          <div class="bg-white rounded-2xl border border-dashed border-slate-300 p-8 text-center">
            <div class="w-12 h-12 rounded-2xl bg-teal-50 text-teal-700 mx-auto flex items-center justify-center mb-3">
              <svg class="w-6 h-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8">
                <path stroke-linecap="round" stroke-linejoin="round" d="M12 21s-7-5.686-7-11a7 7 0 1 1 14 0c0 5.314-7 11-7 11Z" />
                <circle cx="12" cy="10" r="2.5" />
              </svg>
            </div>
            <h3 class="text-sm font-semibold text-slate-800">Ready to locate nearest branch</h3>
            <p class="text-xs text-slate-500 mt-1.5 max-w-xs mx-auto leading-relaxed">
              Enter an address on the left and click <span class="font-semibold text-slate-700">Find Nearest Branch</span> to see distance, match quality, and alternative Vision Centers.
            </p>
            <div class="mt-5 flex flex-wrap justify-center gap-2 text-[11px]">
              <span class="px-2.5 py-1 rounded-full bg-emerald-50 text-emerald-700 border border-emerald-200 font-medium">EXACT</span>
              <span class="px-2.5 py-1 rounded-full bg-amber-50 text-amber-700 border border-amber-200 font-medium">APPROX. VILLAGE</span>
              <span class="px-2.5 py-1 rounded-full bg-rose-50 text-rose-700 border border-rose-200 font-medium">UNCERTAIN</span>
            </div>
          </div>
        }
      </aside>
    </div>
  `,
})
export class NewPatientComponent {
  private readonly api = inject(BranchFinderApiService);

  readonly masterLocations = input<MasterLocationsResponse | null>(null);
  readonly patientSaved = output<PatientDto>();

  readonly fullName = signal('');
  readonly phone = signal('');
  readonly addressLine1 = signal('');
  readonly addressLine2 = signal('');
  readonly cityOrVillage = signal('');
  readonly district = signal('Madurai');
  readonly state = signal('Tamil Nadu');
  readonly country = signal('India');

  readonly isFinding = signal(false);
  readonly isSaving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly addressLine1Error = signal<string | null>(null);
  readonly saveSuccess = signal<string | null>(null);
  readonly nearestResult = signal<FindNearestResponse | null>(null);

  protected readonly quickSamples: QuickSample[] = [
    {
      label: 'Anna Nagar',
      badge: 'EXACT',
      addressLine1: '12 Anna Nagar Main Road',
      addressLine2: 'Near Apollo Hospital',
      cityOrVillage: 'Madurai',
      district: 'Madurai',
    },
    {
      label: 'Melur',
      badge: 'VILLAGE',
      addressLine1: '24 Trichy Main Road',
      addressLine2: 'Near Melur Bus Stand',
      cityOrVillage: 'Melur',
      district: 'Madurai',
    },
    {
      label: 'Usilampatti',
      badge: 'VILLAGE',
      addressLine1: '7 Theni Main Road',
      addressLine2: 'Kattapuli Nagar',
      cityOrVillage: 'Usilampatti',
      district: 'Madurai',
    },
    {
      label: 'Vague Colony',
      badge: 'UNCERTAIN',
      addressLine1: 'Near Banyan Tree, West Colony',
      addressLine2: '',
      cityOrVillage: '',
      district: 'Madurai',
    },
  ];

  protected readonly countries = computed(
    () => this.masterLocations()?.countries ?? [{ code: 'IN', name: 'India' }]
  );

  protected readonly states = computed(
    () =>
      this.masterLocations()?.states ?? [
        { code: 'TN', name: 'Tamil Nadu', countryCode: 'IN' },
      ]
  );

  protected readonly filteredDistricts = computed(() => {
    const loc = this.masterLocations();
    if (!loc) {
      return [{ code: 'MDU', name: 'Madurai', stateCode: 'TN' }];
    }
    const currentState = loc.states.find((s) => s.name === this.state());
    if (!currentState) {
      return loc.districts;
    }
    const matches = loc.districts.filter((d) => d.stateCode === currentState.code);
    return matches.length > 0 ? matches : loc.districts;
  });

  protected readonly suggestedVillages = computed(
    () => this.masterLocations()?.suggestedVillages ?? []
  );

  protected onStateChange(nextState: string): void {
    this.state.set(nextState);
    const districts = this.filteredDistricts();
    if (districts.length > 0 && !districts.some((d) => d.name === this.district())) {
      this.district.set(districts[0].name);
    }
  }

  protected applySample(sample: QuickSample): void {
    this.addressLine1.set(sample.addressLine1);
    this.addressLine2.set(sample.addressLine2);
    this.cityOrVillage.set(sample.cityOrVillage);
    this.state.set('Tamil Nadu');
    this.district.set(sample.district);
    this.country.set('India');
    this.addressLine1Error.set(null);
    this.formError.set(null);
    this.saveSuccess.set(null);
    void this.onFindNearest();
  }

  protected async onFindNearest(): Promise<void> {
    this.saveSuccess.set(null);
    if (!this.validateRequired()) {
      return;
    }

    this.isFinding.set(true);
    this.formError.set(null);
    try {
      const response = await this.api.findNearestBranch({
        addressLine1: this.addressLine1().trim(),
        addressLine2: this.nullIfBlank(this.addressLine2()),
        cityOrVillage: this.nullIfBlank(this.cityOrVillage()),
        district: this.nullIfBlank(this.district()),
        state: this.nullIfBlank(this.state()),
        country: this.nullIfBlank(this.country()),
        maxAlternatives: 4,
      });
      this.nearestResult.set(response);
    } catch {
      this.formError.set(
        'Could not reach the BranchFinder API at http://172.17.30.125:5273. Ensure the backend is running.'
      );
    } finally {
      this.isFinding.set(false);
    }
  }

  protected async onSavePatient(): Promise<void> {
    this.saveSuccess.set(null);
    if (!this.validateRequired()) {
      return;
    }

    this.isSaving.set(true);
    this.formError.set(null);
    try {
      const saved = await this.api.createPatient({
        fullName: this.fullName().trim(),
        phone: this.nullIfBlank(this.phone()),
        addressLine1: this.addressLine1().trim(),
        addressLine2: this.nullIfBlank(this.addressLine2()),
        cityOrVillage: this.nullIfBlank(this.cityOrVillage()),
        district: this.nullIfBlank(this.district()),
        state: this.nullIfBlank(this.state()),
        country: this.nullIfBlank(this.country()),
      });
      this.saveSuccess.set(`Saved ${saved.fullName} (${saved.patientCode}) to patients.json.`);
      this.patientSaved.emit(saved);
    } catch {
      this.formError.set('Failed to save patient record. Ensure the backend API is running.');
    } finally {
      this.isSaving.set(false);
    }
  }

  protected resetForm(): void {
    this.fullName.set('');
    this.phone.set('');
    this.addressLine1.set('');
    this.addressLine2.set('');
    this.cityOrVillage.set('');
    this.district.set(this.masterLocations()?.defaultDistrict ?? 'Madurai');
    this.state.set(this.masterLocations()?.defaultState ?? 'Tamil Nadu');
    this.country.set(this.masterLocations()?.defaultCountry ?? 'India');
    this.addressLine1Error.set(null);
    this.formError.set(null);
    this.saveSuccess.set(null);
    this.nearestResult.set(null);
  }

  private validateRequired(): boolean {
    if (!this.addressLine1().trim()) {
      this.addressLine1Error.set('Address 1 is required.');
      return false;
    }
    this.addressLine1Error.set(null);
    return true;
  }

  private nullIfBlank(value: string): string | null {
    const trimmed = value.trim();
    return trimmed.length > 0 ? trimmed : null;
  }
}
