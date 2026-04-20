import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css',
  standalone: true,
  imports: [
    CommonModule,
    MatButtonModule,
    MatIconModule,
    MatTableModule
  ]
})
export class DashboardComponent {
  admins = [
    { id: 1, firstName: 'Admin', lastName: 'Admin', email: 'admin@example.com', userName: 'admin' },
    { id: 2, firstName: 'Super', lastName: 'Admin', email: 'super@example.com', userName: 'superadmin' }
  ];

  users = [
    { id: 1, firstName: 'User', lastName: 'One', email: 'user1@example.com', userName: 'user1' },
    { id: 2, firstName: 'User', lastName: 'Two', email: 'user2@example.com', userName: 'user2' }
  ];

  apartments = [
    { id: 1, name: 'Apartment 1', location: 'Sarajevo', price: 100 },
    { id: 2, name: 'Apartment 2', location: 'Mostar', price: 150 }
  ];

  cities = [
    { id: 1, name: 'Sarajevo', country: { name: 'Bosnia and Herzegovina' } },
    { id: 2, name: 'Zagreb', country: { name: 'Croatia' } }
  ];

  addAdmin() {
    appLog('Add admin');
  }

  deleteAdmin(id: number) {
    appLog('Delete admin:', id);
  }

  editAdmin(admin: any) {
    appLog('Edit admin:', admin);
  }

  deleteUser(id: number) {
    appLog('Delete user:', id);
  }

  addApartment() {
    appLog('Add apartment');
  }

  editApartment(apartment: any) {
    appLog('Edit apartment:', apartment);
  }

  deleteApartment(id: number) {
    appLog('Delete apartment:', id);
  }

  addCity() {
    appLog('Add city');
  }

  editCity(city: any) {
    appLog('Edit city:', city);
  }

  deleteCity(id: number) {
    appLog('Delete city:', id);
  }
}
