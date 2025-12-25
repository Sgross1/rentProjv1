import { Component } from '@angular/core';
import { Router, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { RegisterDto, LoginDto } from '../../models/user.model';

@Component({
  selector: 'app-auth',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './auth.component.html',
  styleUrls: ['./auth.component.css']
})
export class AuthComponent {
  isLogin = true;
  email = '';
  password = '';
  firstName = '';
  lastName = '';
  phone = '';
  confirmPassword = '';
  role = 'Tenant';
  errorMessage = '';

  constructor(
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute
  ) {
    this.route.queryParams.subscribe(params => {
      if (params['role']) {
        this.role = params['role'];
      }
    });
  }

  toggleMode() {
    this.isLogin = !this.isLogin;
    this.errorMessage = '';
  }

  onSubmit() {
    this.errorMessage = '';

    if (this.isLogin) {
      const loginDto: LoginDto = {
        email: this.email,
        password: this.password
      };

      this.authService.login(loginDto).subscribe({
        next: () => this.router.navigate(['/user']),
        error: (err) => this.errorMessage = err.error?.message || 'שגיאה בהתחברות'
      });
    } else {
      if (this.password !== this.confirmPassword) {
        this.errorMessage = 'הסיסמאות אינן תואמות';
        return;
      }

      const registerDto: RegisterDto = {
        firstName: this.firstName,
        lastName: this.lastName,
        email: this.email,
        phone: this.phone,
        password: this.password,
        confirmPassword: this.confirmPassword,
        role: this.role
      };

      this.authService.register(registerDto).subscribe({
        next: () => {
          if (this.role === 'Tenant') {
            this.router.navigate(['/request']);
          } else {
            this.router.navigate(['/user']);
          }
        },
        error: (err) => this.errorMessage = err.error?.message || 'שגיאה ברישום'
      });
    }
  }
}
