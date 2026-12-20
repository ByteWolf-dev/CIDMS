import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';
import { NotificationService } from './services/notification.service';

@Component({
  selector: 'app-root',
  imports: [MatButtonModule, RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    @if (auth.user(); as user) {
      <header>
        <a class="name" routerLink="/documents">Document Management System</a>
        <nav aria-label="Main navigation">
          <a routerLink="/documents" routerLinkActive="active">Documents</a>
          @if (auth.canReview()) {
            <a routerLink="/review" routerLinkActive="active">Review queue</a>
          }
          @if (auth.isAdmin()) {
            <a routerLink="/categories" routerLinkActive="active">Categories</a>
          }
        </nav>
        <span class="user">{{ user.displayName }} ({{ user.roles.join(', ') }})</span>
        <button mat-stroked-button type="button" (click)="logout()">Sign out</button>
      </header>
    }
    <main>
      <router-outlet />
    </main>
  `,
  styles: `
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px 24px;
      padding: 10px 24px;
      background: #fff;
      border-bottom: 1px solid #dde3ea;
    }
    a {
      color: #1c2733;
      text-decoration: none;
    }
    .name {
      font-weight: 600;
    }
    nav {
      display: flex;
      flex: 1;
      gap: 4px;
    }
    nav a {
      padding: 6px 12px;
      border-radius: 6px;
    }
    nav a.active {
      background: #e3edf9;
      color: #0b4a8f;
    }
    .user {
      color: #586675;
    }
    main {
      max-width: 1200px;
      margin: 0 auto;
      padding: 24px;
    }
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  protected logout(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigate(['/login']),
      error: (error) => this.notifications.error(error, () => location.reload()),
    });
  }
}
