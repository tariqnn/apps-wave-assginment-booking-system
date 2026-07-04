import { Component, Input } from '@angular/core';
import { BookingStatus } from '../../core/models/booking.model';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  templateUrl: './status-badge.component.html',
  styleUrl: './status-badge.component.scss'
})
export class StatusBadgeComponent {
  @Input({ required: true }) status!: BookingStatus;
}
