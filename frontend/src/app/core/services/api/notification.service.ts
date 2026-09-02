// src/app/core/services/api/notification.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../models/common.models';
import { NotificationResponseDto, AnnouncementResponseDto, CreateAnnouncementDto } from '../../models/notification.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private http = inject(HttpClient);

  getMyNotifications(limit: number = 50): Observable<NotificationResponseDto[]> {
    const params = new HttpParams().set('limit', limit.toString());
    return this.http.get<ApiResponse<NotificationResponseDto[]>>(`${BASE}/notifications`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getUnreadCount(): Observable<number> {
    return this.http.get<ApiResponse<number>>(`${BASE}/notifications/unread-count`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  markAsRead(id: number): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/notifications/${id}/read`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  markAllAsRead(): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/notifications/read-all`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  deleteNotification(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  clearAllNotifications(): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/clear-all`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getAnnouncements(): Observable<AnnouncementResponseDto[]> {
    return this.http.get<ApiResponse<AnnouncementResponseDto[]>>(`${BASE}/notifications/announcements`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  sendAnnouncement(dto: CreateAnnouncementDto): Observable<number> {
    return this.http.post<ApiResponse<number>>(`${BASE}/notifications/announcements`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  createAnnouncement(dto: CreateAnnouncementDto): Observable<number> {
    return this.sendAnnouncement(dto);
  }

  deleteAnnouncement(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/announcements/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
