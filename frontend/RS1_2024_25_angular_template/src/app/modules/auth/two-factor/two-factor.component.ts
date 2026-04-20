import { Component } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

interface TwoFactorResponse {
  message: string;
  token: string;
  myAuthInfo: {
    isAdmin: boolean;
    isOwner: boolean;
    isUser: boolean;
  };
}

@Component({
  selector: 'app-two-factor',
  templateUrl: './two-factor.component.html',
  styleUrls: ['./two-factor.component.css'],
  standalone: false
})
export class TwoFactorComponent {
  userId: number | null = null;
  code: string = '';
  errorMessage: string | null = null;

  constructor(private http: HttpClient, private router: Router) {
    const authInfo = localStorage.getItem('authinfo');
    if (authInfo) {
      try {
        const parsedAuthInfo = JSON.parse(authInfo);
        this.userId = parsedAuthInfo.userId;
        appLog('🟢 Loaded userId for 2FA:', this.userId);
      } catch (error) {
        appError('❌ Error parsing authinfo from localStorage:', error);
        this.errorMessage = 'User ID is missing. Please log in again.';
      }
    } else {
      appError('❌ No authinfo found in localStorage!');
      this.errorMessage = 'User ID is missing. Please log in again.';
    }
  }

  verify2FA(): void {
    if (!this.code || !this.userId) {
      this.errorMessage = 'Please enter the 2FA code';
      appError('❌ 2FA verification failed: Missing code or userId');
      return;
    }

    appLog('🔐 Sending 2FA verification:', { userId: this.userId, token: this.code });

    this.http.post<TwoFactorResponse>('http://localhost:8000/auth/verify-2fa', {
      userId: this.userId,
      token: this.code
    }).subscribe({
      next: (response) => {
        appLog('✅ 2FA verification successful, received token:', response.token);
        localStorage.setItem('my-auth-token', JSON.stringify(response));

        const role = response.myAuthInfo;
        if (role?.isAdmin) {
          this.router.navigate(['/admin/dashboard']);
        } else if (role?.isOwner) {
          this.router.navigate(['/owner/dashboard']);
        } else if (role?.isUser) {
          this.router.navigate(['/public/home']);
        } else {
          this.router.navigate(['/public/home']);
        }
      },
      error: (error: any) => {
        this.errorMessage = 'Invalid 2FA code';
        appError('❌ 2FA error:', error);
      }
    });
  }

  reset2FA(): void {
    if (!this.userId || this.userId <= 0) {
      this.errorMessage = 'Invalid User ID. Please log in again.';
      appError('❌ 2FA reset failed: Invalid userId', this.userId);
      return;
    }

    appLog('🔄 Requesting 2FA reset for user:', this.userId);

    this.http.post<TwoFactorResponse>(
      'http://localhost:8000/auth/reset-2fa',
      { userId: this.userId, token: '' }
    ).subscribe({
      next: (response) => {
        appLog('🔄 2FA reset successful:', response);

        if (response.token) {
          localStorage.setItem('2fa-token', response.token);
        }

        this.errorMessage = null;
        alert('A new 2FA code has been sent to your email.');
      },
      error: (error: any) => {
        appError('❌ Error resetting 2FA:', error);
        this.errorMessage = error.error?.message || 'Failed to reset 2FA. Please try again.';
      }
    });
  }
}
