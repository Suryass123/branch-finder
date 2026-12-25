export interface LocationOptionDto {
  code: string;
  name: string;
}

export interface StateOptionDto {
  code: string;
  name: string;
  countryCode: string;
}

export interface DistrictOptionDto {
  code: string;
  name: string;
  stateCode: string;
}

export interface MasterLocationsResponse {
  defaultCountry: string;
  defaultState: string;
  defaultDistrict: string;
  countries: LocationOptionDto[];
  states: StateOptionDto[];
  districts: DistrictOptionDto[];
  suggestedVillages: string[];
}

export interface HealthResponse {
  status: string;
  geocodeMode: 'MOCK' | 'LIVE';
  branchCount: number;
  validBranchCount: number;
  patientCount: number;
}
