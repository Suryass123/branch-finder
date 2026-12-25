export interface PatientDto {
  id: string;
  patientCode: string;
  fullName: string;
  phone: string | null;
  addressLine1: string;
  addressLine2: string | null;
  cityOrVillage: string | null;
  district: string;
  state: string;
  country: string;
  createdAtUtc: string;
}

export interface CreatePatientRequest {
  fullName: string;
  phone: string | null;
  addressLine1: string;
  addressLine2: string | null;
  cityOrVillage: string | null;
  district: string | null;
  state: string | null;
  country: string | null;
}
