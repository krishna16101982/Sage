import { Injectable, inject } from '@angular/core';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';
import type { PagedResult } from '../../shared/interfaces/api.interface';
import type { PlaceCity, PlaceCityInput, PlaceCityQuery, PlaceState, PlaceStateInput } from '../../shared/interfaces/place.interface';

/** /api/admin/places — states / union territories and their cities (Setting.View / Setting.Edit). */
@Injectable({ providedIn: 'root' })
export class PlacesService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/places';

  states = () => this.rest.get<PlaceState[]>(`${this.base}/states`);
  createState = (body: PlaceStateInput) => this.rest.post<PlaceState>(`${this.base}/states`, body);
  updateState = (id: number, body: PlaceStateInput) => this.rest.put<PlaceState>(`${this.base}/states/${id}`, body);
  cities = (q: PlaceCityQuery) => this.rest.get<PagedResult<PlaceCity>>(`${this.base}/cities${toQuery(q)}`);
  createCity = (body: PlaceCityInput) => this.rest.post<PlaceCity>(`${this.base}/cities`, body);
  updateCity = (id: number, body: PlaceCityInput) => this.rest.put<PlaceCity>(`${this.base}/cities/${id}`, body);
}
