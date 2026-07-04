export type BookingStatus = 'Confirmed' | 'Cancelled';

export interface Booking {
  id: string;
  resourceId: string;
  userId: string;
  startUtc: string;
  endUtc: string;
  status: BookingStatus;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
}

export interface CreateBookingRequest {
  resourceId: string;
  userId: string;
  startUtc: string;
  endUtc: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface BookingQuery {
  resourceId: string;
  from?: string;
  to?: string;
  includeCancelled?: boolean;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  descending?: boolean;
}
