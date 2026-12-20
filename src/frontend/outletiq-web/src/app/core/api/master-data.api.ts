import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CategoryDto,
  CreateItemRequest,
  CreateOutletRequest,
  CreateUserRequest,
  ItemDto,
  OutletDto,
  OutletPriceDto,
  UpdateItemRequest,
  UpdateOutletRequest,
  UpdatePricesRequest,
  UserDto,
} from '../models';

/** Outlets, categories, items, prices and users (mostly Admin screens). */
@Injectable({ providedIn: 'root' })
export class MasterDataApi {
  private readonly http = inject(HttpClient);

  getOutlets(): Observable<OutletDto[]> {
    return this.http.get<OutletDto[]>('/api/outlets');
  }

  createOutlet(body: CreateOutletRequest): Observable<OutletDto> {
    return this.http.post<OutletDto>('/api/outlets', body);
  }

  updateOutlet(id: string, body: UpdateOutletRequest): Observable<OutletDto> {
    return this.http.put<OutletDto>(`/api/outlets/${id}`, body);
  }

  getCategories(): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>('/api/categories');
  }

  createCategory(name: string): Observable<CategoryDto> {
    return this.http.post<CategoryDto>('/api/categories', { name });
  }

  getItems(): Observable<ItemDto[]> {
    return this.http.get<ItemDto[]>('/api/items');
  }

  createItem(body: CreateItemRequest): Observable<ItemDto> {
    return this.http.post<ItemDto>('/api/items', body);
  }

  updateItem(id: string, body: UpdateItemRequest): Observable<ItemDto> {
    return this.http.put<ItemDto>(`/api/items/${id}`, body);
  }

  getPrices(outletId: string): Observable<OutletPriceDto[]> {
    return this.http.get<OutletPriceDto[]>(`/api/outlets/${outletId}/prices`);
  }

  updatePrices(outletId: string, body: UpdatePricesRequest): Observable<void> {
    return this.http.put<void>(`/api/outlets/${outletId}/prices`, body);
  }

  getUsers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>('/api/users');
  }

  createUser(body: CreateUserRequest): Observable<UserDto> {
    return this.http.post<UserDto>('/api/users', body);
  }
}
