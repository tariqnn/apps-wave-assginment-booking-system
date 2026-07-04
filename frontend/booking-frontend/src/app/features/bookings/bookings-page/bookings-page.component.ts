import { Component, signal } from '@angular/core';
import { Booking } from '../../../core/models/booking.model';
import { BookingFormComponent } from '../booking-form/booking-form.component';
import { BookingListComponent } from '../booking-list/booking-list.component';

@Component({
  selector: 'app-bookings-page',
  standalone: true,
  imports: [BookingFormComponent, BookingListComponent],
  templateUrl: './bookings-page.component.html',
  styleUrl: './bookings-page.component.scss'
})
export class BookingsPageComponent {
  readonly viewedResourceId = signal('');
  readonly refreshToken = signal(0);

  onBookingCreated(booking: Booking): void {
    // Jump the list over to whatever resource was just booked, since that's
    // almost always what the user wants to see confirmed next.
    this.viewedResourceId.set(booking.resourceId);
    this.refreshToken.update((value) => value + 1);
  }

  onResourceIdInput(event: Event): void {
    this.viewedResourceId.set((event.target as HTMLInputElement).value.trim());
  }
}
