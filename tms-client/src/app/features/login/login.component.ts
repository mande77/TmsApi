import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private fb   = inject(FormBuilder);
  private auth = inject(AuthService);
  private router = inject(Router);

  isSubmitting  = signal(false);
  errorMessage  = signal('');
  showPassword  = signal(false);

  loginForm = this.fb.nonNullable.group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });

  async onSubmit() {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    try {
      await this.auth.login(this.loginForm.getRawValue());
      this.isSubmitting.set(false);

      // Redirect based on role
      const user = this.auth.currentUser();
      if (user?.role === 'Admin' || user?.role === 'Instructor') {
        this.router.navigate(['/instructor-dashboard']);
      } else {
        this.router.navigate(['/student-dashboard']);
      }
    } catch (err) {
      this.isSubmitting.set(false);
      const e = err as { error?: { detail?: string } };
      this.errorMessage.set(
        e?.error?.detail ?? 'Invalid credentials. Please try again.'
      );
    }
  }

  togglePassword() {
    this.showPassword.update(v => !v);
  }
}
