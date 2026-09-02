// src/app/core/services/api/dashboard.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../models/common.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private http = inject(HttpClient);

  getDashboard<T = any>(): Observable<T> {
    return this.http.get<ApiResponse<T>>(`${BASE}/dashboard`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
