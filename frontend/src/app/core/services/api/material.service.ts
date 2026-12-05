// src/app/core/services/api/material.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import {
  MaterialResponseDto, CreateMaterialDto, UpdateMaterialDto,
  StockMovementDto, StockMovementResponseDto, MaterialRequestResponseDto,
  CreateMaterialRequestDto, UpdateMaterialRequestDto, ReviewMaterialRequestDto,
  MaterialFilterDto, MaterialRequestFilterDto,
} from '../../models/material.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class MaterialService {
  private http = inject(HttpClient);

  getAll(filter: MaterialFilterDto = {}): Observable<PagedResponse<MaterialResponseDto>> {
    let params = new HttpParams();
    if (filter.category) params = params.set('category', filter.category);
    if (filter.isActive !== undefined) params = params.set('isActive', filter.isActive.toString());
    if (filter.lowStock !== undefined) params = params.set('lowStock', filter.lowStock.toString());
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<MaterialResponseDto>>(`${BASE}/materials`, { params });
  }

  getById(id: number): Observable<MaterialResponseDto> {
    return this.http.get<ApiResponse<MaterialResponseDto>>(`${BASE}/materials/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getNextCode(): Observable<ApiResponse<string>> {
    return this.http.get<ApiResponse<string>>(`${BASE}/materials/next-code`);
  }

  create(dto: CreateMaterialDto): Observable<MaterialResponseDto> {
    return this.http.post<ApiResponse<MaterialResponseDto>>(`${BASE}/materials`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateMaterialDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/materials/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/materials/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMovements(id?: number | { pageSize?: number }): Observable<StockMovementResponseDto[]> {
    if (typeof id === 'number') {
      return this.http.get<ApiResponse<StockMovementResponseDto[]>>(`${BASE}/materials/${id}/movements`).pipe(
        map((res: any) => (res && res.data !== undefined ? res.data : res))
      );
    }
    return this.http.get<ApiResponse<StockMovementResponseDto[]>>(`${BASE}/materials/movements`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  recordMovement(dto: StockMovementDto): Observable<string> {
    return this.http.post<ApiResponse<string>>(`${BASE}/materials/stock-movement`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getLowStock(): Observable<MaterialResponseDto[]> {
    return this.http.get<ApiResponse<MaterialResponseDto[]>>(`${BASE}/materials/low-stock`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getRequests(filter: MaterialRequestFilterDto = {}): Observable<PagedResponse<MaterialRequestResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<MaterialRequestResponseDto>>(`${BASE}/materials/requests`, { params });
  }

  getRequestById(id: number): Observable<MaterialRequestResponseDto> {
    return this.http.get<ApiResponse<MaterialRequestResponseDto>>(`${BASE}/materials/requests/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  createRequest(dto: CreateMaterialRequestDto): Observable<MaterialRequestResponseDto> {
    return this.http.post<ApiResponse<MaterialRequestResponseDto>>(`${BASE}/materials/requests`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateRequest(id: number, dto: UpdateMaterialRequestDto): Observable<MaterialRequestResponseDto> {
    return this.http.put<ApiResponse<MaterialRequestResponseDto>>(`${BASE}/materials/requests/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  deleteRequest(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/materials/requests/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  reviewRequest(id: number, dto: ReviewMaterialRequestDto): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/materials/requests/${id}/review`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
