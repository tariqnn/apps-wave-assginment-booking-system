import { Component, EventEmitter, Output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BookingApiService } from '../../../core/services/booking-api.service';
import { ToastService } from '../../../core/services/toast.service';
import { Booking } from '../../../core/models/booking.model';

@Component({
  selector: 'app-booking-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './booking-form.component.html',
  styleUrl: './booking-form.component.scss'
})
export class BookingFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(BookingApiService);
  private readonly toast = inject(ToastService);

  @Output() created = new EventEmitter<Booking>();

  submitting = false;

  form = this.fb.nonNullable.group({
    resourceId: ['', [Validators.required, Validators.maxLength(200)]],
    userId: ['', [Validators.required, Validators.maxLength(200)]],
    startLocal: ['', Validators.required],
    endLocal: ['', Validators.required]
  });

  get f() {
    return this.form.controls;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { resourceId, userId, startLocal, endLocal } = this.form.getRawValue();
    const startUtc = new Date(startLocal).toISOString();
    const endUtc = new Date(endLocal).toISOString();

    if (new Date(endLocal) <= new Date(startLocal)) {
      this.toast.error('End time must be after start time.');
      return;
    }

    this.submitting = true;

    this.api
      .create({ resourceId: resourceId.trim(), userId: userId.trim(), startUtc, endUtc })
      .subscribe({
        next: (booking) => {
          this.toast.success(`Booking created for "${booking.resourceId}".`);
          this.created.emit(booking);
          // Keep resourceId/userId — booking several slots for the same resource/user is the common
          // case. Use reset() rather than patchValue() so touched/dirty state clears too, otherwise
          // the now-empty start/end fields would show as invalid right after a successful submit.
          this.form.reset({ resourceId, userId, startLocal: '', endLocal: '' });
          this.submitting = false;
        },
        error: () => {
          this.submitting = false;
        }
      });
  }
}
