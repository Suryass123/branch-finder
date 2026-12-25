import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { HealthResponse, MasterLocationsResponse, PatientDto } from './core/models';
import { BranchFinderApiService } from './core/services/branch-finder-api.service';
import { NewPatientComponent } from './features/new-patient/new-patient.component';
import { PatientListComponent } from './features/patient-list/patient-list.component';

type ActiveTab = 'new-patient' | 'patients';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, NewPatientComponent, PatientListComponent],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly api = inject(BranchFinderApiService);

  protected readonly activeTab = signal<ActiveTab>('new-patient');
  protected readonly health = signal<HealthResponse | null>(null);
  protected readonly apiOffline = signal(false);
  protected readonly masterLocations = signal<MasterLocationsResponse | null>(null);
  protected readonly patients = signal<PatientDto[]>([]);
  protected readonly isLoadingPatients = signal(false);

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadHealth(), this.loadMasterLocations(), this.loadPatients()]);
  }

  protected onPatientSaved(saved: PatientDto): void {
    this.patients.update((list) => [saved, ...list]);
  }

  private async loadHealth(): Promise<void> {
    try {
      const data = await this.api.getHealth();
      this.health.set(data);
      this.apiOffline.set(false);
    } catch {
      this.apiOffline.set(true);
    }
  }

  private async loadMasterLocations(): Promise<void> {
    try {
      const data = await this.api.getMasterLocations();
      this.masterLocations.set(data);
    } catch {
      // NewPatientComponent provides Madurai/TN/India fallbacks
    }
  }

  private async loadPatients(): Promise<void> {
    this.isLoadingPatients.set(true);
    try {
      const data = await this.api.getPatients();
      this.patients.set(data);
    } catch {
      this.patients.set([]);
    } finally {
      this.isLoadingPatients.set(false);
    }
  }
}
