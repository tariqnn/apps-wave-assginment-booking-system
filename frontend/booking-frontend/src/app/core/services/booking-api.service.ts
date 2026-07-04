import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Booking, BookingQuery, CreateBookingRequest, PagedResult } from '../models/booking.model';

@Injectable({ providedIn: 'root' })
export class BookingApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/bookings`;

  create(request: CreateBookingRequest): Observable<Booking> {
    return this.http.post<Booking>(this.baseUrl, request);
  }

  getForResource(query: BookingQuery): Observable<PagedResult<Booking>> {
    let params = new HttpParams().set('resourceId', query.resourceId);

    if (query.from) params = params.set('from', query.from);
    if (query.to) params = params.set('to', query.to);
    if (query.includeCancelled !== undefined) params = params.set('includeCancelled', query.includeCancelled);
    if (query.page !== undefined) params = params.set('page', query.page);
    if (query.pageSize !== undefined) params = params.set('pageSize', query.pageSize);
    if (query.sortBy) params = params.set('sortBy', query.sortBy);
    if (query.descending !== undefined) params = params.set('descending', query.descending);

    return this.http.get<PagedResult<Booking>>(this.baseUrl, { params });
  }

  cancel(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
