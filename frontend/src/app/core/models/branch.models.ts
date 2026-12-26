export type MatchQuality = 'EXACT' | 'APPROXIMATE_VILLAGE' | 'UNCERTAIN';

export type GeocodeSource = 'LIVE' | 'MOCK' | 'CACHE';

export type BranchType = 'Base Hospital' | 'City Center' | 'Vision Center';

export interface BranchDto {
  id: string;
  name: string;
  type: BranchType | string;
  latitude: number;
  longitude: number;
  district: string | null;
  state: string;
  isCoordinateValid: boolean;
  validationNote: string | null;
  address: string | null;
}

export interface FindNearestRequest {
  addressLine1: string;
  addressLine2: string | null;
  cityOrVillage: string | null;
  district: string | null;
  state: string | null;
  country: string | null;
  patientId?: string | null;
  maxAlternatives?: number;
}

export interface BranchDistanceDto {
  branchId: string;
  branchName: string;
  branchType: BranchType | string;
  latitude: number;
  longitude: number;
  distanceKm: number;
  district: string | null;
  branchAddress: string | null;
  durationMinutes?: number | null;
}

export interface FindNearestResponse {
  queryAddress: string;
  nearestBranch: BranchDistanceDto | null;
  alternatives: BranchDistanceDto[];
  matchQuality: MatchQuality;
  matchQualityReason: string;
  resolvedAddress: string | null;
  resolvedLatitude: number | null;
  resolvedLongitude: number | null;
  locationType: string | null;
  geocodeSource: GeocodeSource;
  isFromCache: boolean;
  warning: string | null;
  distanceMode?: string;
}
