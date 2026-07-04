import { DatePipe } from '@angular/common';
import { Component, Input, OnChanges, SimpleChanges, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BookingApiService } from '../../../core/services/booking-api.service';
import { ToastService } from '../../../core/services/toast.service';
import { Booking } from '../../../core/models/booking.model';
import { StatusBadgeComponent } from '../../../shared/status-badge/status-badge.component';
import { ConfirmDialogComponent } from '../../../shared/confirm-dialog/confirm-dialog.component';

@Component({
  selector: 'app-booking-list',
  standalone: true,
  imports: [FormsModule, DatePipe, StatusBadgeComponent, ConfirmDialogComponent],
  templateUrl: './booking-list.component.html',
  styleUrl: './booking-list.component.scss'
})
export class BookingListComponent implements OnChanges {
  private readonly api = inject(BookingApiService);
  private readonly toast = inject(ToastService);

  @Input({ required: true }) resourceId!: string;
  @Input() refreshToken = 0;

  readonly bookings = signal<Booking[]>([]);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly pendingCancelId = signal<string | null>(null);

  fromDate = '';
  toDate = '';
  includeCancelled = false;
  page = 1;
  readonly pageSize = 10;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['resourceId'] || changes['refreshToken']) {
      this.page = 1;
      this.load();
    }
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
  }

  load(): void {
    if (!this.resourceId) {
      this.bookings.set([]);
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.api
      .getForResource({
        resourceId: this.resourceId,
        from: this.fromDate ? new Date(this.fromDate).toISOString() : undefined,
        to: this.toDate ? new Date(this.toDate).toISOString() : undefined,
        includeCancelled: this.includeCancelled,
        page: this.page,
        pageSize: this.pageSize,
        sortBy: 'startUtc'
      })
      .subscribe({
        next: (result) => {
          this.bookings.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: () => {
          this.errorMessage.set('Could not load bookings for this resource.');
          this.loading.set(false);
        }
      });
  }

  applyFilters(): void {
    this.page = 1;
    this.load();
  }

  clearFilters(): void {
    this.fromDate = '';
    this.toDate = '';
    this.includeCancelled = false;
    this.applyFilters();
  }

  goToPage(page: number): void {
    this.page = page;
    this.load();
  }

  requestCancel(bookingId: string): void {
    this.pendingCancelId.set(bookingId);
  }

  confirmCancel(): void {
    const id = this.pendingCancelId();
    if (!id) return;

    this.api.cancel(id).subscribe({
      next: () => {
        this.toast.success('Booking cancelled.');
        this.pendingCancelId.set(null);
        this.load();
      },
      error: () => this.pendingCancelId.set(null)
    });
  }

  dismissCancel(): void {
    this.pendingCancelId.set(null);
  }
}
