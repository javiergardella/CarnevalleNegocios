import { Component } from '@angular/core';

@Component({
  standalone: false,
  selector: 'app-admin-layout',
  template: `
    <app-sidebar #sidebar></app-sidebar>
    <div class="app-shell">
      <app-header (menuToggle)="sidebar.toggleMobile()"></app-header>
      <main>
        <router-outlet></router-outlet>
      </main>
    </div>
  `
})
export class AdminLayoutComponent {
}
