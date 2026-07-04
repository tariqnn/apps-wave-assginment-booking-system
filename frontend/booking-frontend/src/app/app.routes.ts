import { Routes } from '@angular/router';
import { BookingsPageComponent } from './features/bookings/bookings-page/bookings-page.component';

export const routes: Routes = [
  { path: '', component: BookingsPageComponent },
  { path: '**', redirectTo: '' }
];
