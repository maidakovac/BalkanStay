import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { MyAuthService, RegisterRequest } from '../../../services/auth-services/my-auth.service';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs/operators';

@Component({
  selector: 'app-register',
  templateUrl: './register.component.html',
  styleUrl: './register.component.css',
  standalone: false
})
export class RegisterComponent {
  registerForm: FormGroup;
  errorMessage: string = '';
  submitted = false;
  isRegistering = false;

  constructor(
    private router: Router,
    private authService: MyAuthService,
    private fb: FormBuilder,
    private translate: TranslateService
  ) {
    this.registerForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      userName: ['', Validators.required],
      role: ['', Validators.required]
    });
  }

  onRegister() {
    if (this.isRegistering) {
      return;
    }

    this.submitted = true;
    this.errorMessage = '';

    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const selectedRole = this.registerForm.get('role')?.value;

    const registerData: RegisterRequest = {
      ...this.registerForm.value,
      isUser: selectedRole === 'user',
      isOwner: selectedRole === 'owner',
      isAdmin: false // Ne dozvoljavamo registraciju kao admin
    };

    this.isRegistering = true;

    this.authService.register(registerData)
      .pipe(finalize(() => {
        this.isRegistering = false;
      }))
      .subscribe({
      next: (response) => {
        appLog('Registration successful:', response);
        this.router.navigateByUrl('/auth/login');
      },
      error: (error) => {
        this.translate.get('REGISTER.ERROR').subscribe(translated => {
          this.errorMessage = translated || error.message;
        });
      }
    });
  }

  getFieldError(fieldName: string): string {
    const field = this.registerForm.get(fieldName);

    if (!field || !(field.touched || this.submitted)) {
      return '';
    }

    if (field.hasError('required')) {
      switch (fieldName) {
        case 'firstName':
          return this.translate.instant('REGISTER.FIRST_NAME_REQUIRED');
        case 'lastName':
          return this.translate.instant('REGISTER.LAST_NAME_REQUIRED');
        case 'userName':
          return this.translate.instant('REGISTER.USERNAME_REQUIRED');
        case 'email':
          return this.translate.instant('REGISTER.EMAIL_REQUIRED');
        case 'password':
          return this.translate.instant('REGISTER.PASSWORD_REQUIRED');
        case 'role':
          return this.translate.instant('REGISTER.ROLE_REQUIRED');
      }
    }

    if (fieldName === 'email' && field.hasError('email')) {
      return this.translate.instant('REGISTER.INVALID_EMAIL');
    }

    if (fieldName === 'password' && field.hasError('minlength')) {
      return this.translate.instant('REGISTER.INVALID_PASSWORD');
    }

    return '';
  }


}
