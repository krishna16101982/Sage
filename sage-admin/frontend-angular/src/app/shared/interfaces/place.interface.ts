/** Mirrors the Admin API's StateDto: one state or union territory (Settings > States and cities). */
export interface PlaceState {
  id: number;
  name: string;
  sortOrder: number;
  isActive: boolean;
  /** Its cities, on and off. */
  cityCount: number;
  activeCityCount: number;
  /** Companies whose saved state is this name. */
  usedBy: number;
  updatedAtUtc: string | null;
}

/** Mirrors the Admin API's CityDto: one city of a state. */
export interface PlaceCity {
  id: number;
  stateId: number;
  stateName: string;
  stateIsActive: boolean;
  name: string;
  isActive: boolean;
  /** Companies whose saved state and city are these names. */
  usedBy: number;
  updatedAtUtc: string | null;
}

export interface PlaceStateInput {
  name: string;
  sortOrder: number;
  isActive: boolean;
}

export interface PlaceCityInput {
  stateId: number;
  name: string;
  isActive: boolean;
}

/** GET /api/admin/places/cities: paging plus the filters. */
export interface PlaceCityQuery {
  page: number;
  pageSize: number;
  stateId?: number;
  search?: string;
  status?: 'Active' | 'Inactive';
}
