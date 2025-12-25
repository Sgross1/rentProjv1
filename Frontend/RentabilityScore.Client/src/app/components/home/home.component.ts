import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.css']
})
export class HomeComponent {
  constructor(
    private router: Router,
    private authService: AuthService
  ) {}

  selectRole(role: 'Tenant' | 'Landlord'): void {
    if (this.authService.isAuthenticated()) {
      if (role === 'Tenant') {
        this.router.navigate(['/request']);
      } else {
        this.router.navigate(['/landlord']);
      }
    } else {
      localStorage.setItem('selectedRole', role);
      this.router.navigate(['/auth'], { queryParams: { role } });
    }
  }
}
