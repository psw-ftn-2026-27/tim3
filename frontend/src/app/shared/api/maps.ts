export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface WalkingRouteDto {
  points: LocationDto[];
  lengthInKilometres: number;
  isStale: boolean;
}

export interface SetUserPositionDto {
  latitude: number;
  longitude: number;
}

export interface UserPositionDto {
  latitude: number;
  longitude: number;
  setAt: string;
}

export interface BoundaryPointDto {
  latitude: number;
  longitude: number;
}

export interface NeighbourhoodDto {
  id: string;
  name: string;
  points: BoundaryPointDto[];
}

export interface SaveNeighbourhoodDto {
  name: string;
  points: BoundaryPointDto[];
}
