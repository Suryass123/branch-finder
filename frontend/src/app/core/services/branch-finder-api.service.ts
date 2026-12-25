import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import {
  BranchDto,
  CreatePatientRequest,
  FindNearestRequest,
  FindNearestResponse,
  HealthResponse,
  MasterLocationsResponse,
  PatientDto,
} from '../models';

@Injectable({
  providedIn: 'root',
})
export class BranchFinderApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = API_BASE_URL;

  getHealth(): Promise<HealthResponse> {
    return firstValueFrom(this.http.get<HealthResponse>(`${this.baseUrl}/health`));
  }

  getBranches(): Promise<BranchDto[]> {
    return firstValueFrom(this.http.get<BranchDto[]>(`${this.baseUrl}/branches`));
  }

  getMasterLocations(): Promise<MasterLocationsResponse> {
    return firstValueFrom(
      this.http.get<MasterLocationsResponse>(`${this.baseUrl}/master/locations`)
    );
  }

  getPatients(): Promise<PatientDto[]> {
    return firstValueFrom(this.http.get<PatientDto[]>(`${this.baseUrl}/patients`));
  }

  createPatient(payload: CreatePatientRequest): Promise<PatientDto> {
    return firstValueFrom(this.http.post<PatientDto>(`${this.baseUrl}/patients`, payload));
  }

  findNearestBranch(payload: FindNearestRequest): Promise<FindNearestResponse> {
    return firstValueFrom(
      this.http.post<FindNearestResponse>(`${this.baseUrl}/branches/find-nearest`, payload)
    );
  }
}
