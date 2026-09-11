// src/app/core/services/api/document.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { DocumentResponseDto, DocumentFilterDto } from '../../models/document.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class DocumentService {
  private http = inject(HttpClient);

  getAll(filter: DocumentFilterDto = {}): Observable<PagedResponse<DocumentResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.category) params = params.set('category', filter.category);
    if (filter.relatedEntity) params = params.set('relatedEntity', filter.relatedEntity);
    if (filter.relatedEntityId) params = params.set('relatedEntityId', filter.relatedEntityId.toString());
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<DocumentResponseDto>>(`${BASE}/documents`, { params });
  }

  getById(id: number): Observable<DocumentResponseDto> {
    return this.http.get<ApiResponse<DocumentResponseDto>>(`${BASE}/documents/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  upload(fileOrFormData: File | FormData, projectId?: number, category?: string, relatedEntity?: string, relatedEntityId?: number): Observable<DocumentResponseDto> {
    if (fileOrFormData instanceof FormData) {
      return this.http.post<ApiResponse<DocumentResponseDto>>(`${BASE}/documents/upload`, fileOrFormData).pipe(
        map((res: any) => (res && res.data !== undefined ? res.data : res))
      );
    }

    const formData = new FormData();
    formData.append('file', fileOrFormData);
    if (projectId !== undefined && projectId !== null) {
      formData.append('projectId', projectId.toString());
    }
    if (category) {
      formData.append('category', category);
    }
    if (relatedEntity) {
      formData.append('relatedEntity', relatedEntity);
    }
    if (relatedEntityId !== undefined && relatedEntityId !== null) {
      formData.append('relatedEntityId', relatedEntityId.toString());
    }
    
    let params = new HttpParams();
    if (projectId !== undefined && projectId !== null) params = params.set('projectId', projectId.toString());
    if (category) params = params.set('category', category);
    if (relatedEntity) params = params.set('relatedEntity', relatedEntity);
    if (relatedEntityId !== undefined && relatedEntityId !== null) params = params.set('relatedEntityId', relatedEntityId.toString());

    return this.http.post<ApiResponse<DocumentResponseDto>>(`${BASE}/documents/upload`, formData, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getFileUrl(id: number): string {
    const base = environment.apiUrl.startsWith('http')
      ? environment.apiUrl
      : (typeof window !== 'undefined' ? `${window.location.origin}${environment.apiUrl.startsWith('/') ? '' : '/'}${environment.apiUrl}` : environment.apiUrl);
    return `${base}/documents/${id}/file`;
  }

  getDownloadUrl(id: number): string {
    const base = environment.apiUrl.startsWith('http')
      ? environment.apiUrl
      : (typeof window !== 'undefined' ? `${window.location.origin}${environment.apiUrl.startsWith('/') ? '' : '/'}${environment.apiUrl}` : environment.apiUrl);
    return `${base}/documents/${id}/download`;
  }

  replace(id: number, file: File): Observable<DocumentResponseDto> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ApiResponse<DocumentResponseDto>>(`${BASE}/documents/${id}/replace`, formData).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/documents/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
