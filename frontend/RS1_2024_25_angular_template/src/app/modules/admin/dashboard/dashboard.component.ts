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
  // Primjer podataka za prikaz
  admins = [
    { id: 1, firstName: 'Admin', lastName: 'Admin', email: 'admin@example.com', userName: 'admin' },
    { id: 2, firstName: 'Super', lastName: 'Admin', email: 'super@example.com', userName: 'superadmin' }
  ];

  users = [
    { id: 1, firstName: 'User', lastName: 'One', email: 'user1@example.com', userName: 'user1' },
    { id: 2, firstName: 'User', lastName: 'Two', email: 'user2@example.com', userName: 'user2' }
  ];

  apartments = [
    { id: 1, name: 'Apartman 1', location: 'Sarajevo', price: 100 },
    { id: 2, name: 'Apartman 2', location: 'Mostar', price: 150 }
  ];

  addAdmin() {
    // TODO: Implementirati dijalog za dodavanje administratora
    console.log('Dodaj administratora');
  }

  deleteAdmin(id: number) {
    // TODO: Implementirati brisanje administratora
    console.log('Brisanje administratora:', id);
  }

  deleteUser(id: number) {
    // TODO: Implementirati brisanje korisnika
    console.log('Brisanje korisnika:', id);
  }

  addApartment() {
    // TODO: Implementirati dijalog za dodavanje apartmana
    console.log('Dodaj apartman');
  }

  deleteApartment(id: number) {
    // TODO: Implementirati brisanje apartmana
    console.log('Brisanje apartmana:', id);
  }

  editAdmin(admin: any) {
    // TODO: Implementirati dijalog za editovanje administratora
    console.log('Editovanje administratora:', admin);
  }

  editApartment(apartment: any) {
    // TODO: Implementirati dijalog za editovanje apartmana
    console.log('Editovanje apartmana:', apartment);
  }
}
