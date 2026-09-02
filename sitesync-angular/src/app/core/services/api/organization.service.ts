// src/app/core/services/api/organization.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { OrganizationResponseDto, UpdateOrganizationDto, OrganizationFilterDto } from '../../models/organization.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class OrganizationService {
  private http = inject(HttpClient);

  getAll(filter: OrganizationFilterDto = {}): Observable<PagedResponse<OrganizationResponseDto>> {
    let params = new HttpParams();
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<OrganizationResponseDto>>(`${BASE}/organizations`, { params });
  }

  getById(id: number): Observable<OrganizationResponseDto> {
    return this.http.get<ApiResponse<OrganizationResponseDto>>(`${BASE}/organizations/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMyOrg(): Observable<OrganizationResponseDto> {
    return this.http.get<ApiResponse<OrganizationResponseDto>>(`${BASE}/organizations/mine`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMyOrganization(): Observable<OrganizationResponseDto> {
    return this.getMyOrg();
  }

  update(id: number, dto: UpdateOrganizationDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/organizations/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateMyOrganization(dto: UpdateOrganizationDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/organizations/mine`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  changeStatus(id: number, status: string): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/organizations/${id}/status`, { status }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateStatus(id: number, status: string): Observable<string> {
    return this.changeStatus(id, status);
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/organizations/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
