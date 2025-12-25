import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../services/auth.service';
import { RequestService } from '../../services/request.service';
import { Request } from '../../models/request.model';

@Component({
  selector: 'app-user',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './user.component.html',
  styleUrls: ['./user.component.css']
})
export class UserComponent implements OnInit {
  userName = '';
  userRole = '';
  myRequests: Request[] = [];
  savedRequests: any[] = [];
  loading = true;

  constructor(
    private authService: AuthService,
    private requestService: RequestService,
    private router: Router
  ) {
    const user = this.authService.getCurrentUser();
    this.userName = user ? `${user.firstName} ${user.lastName}` : '';
    this.userRole = user?.role || '';
  }

  ngOnInit() {
    this.loadData();
  }

  loadData() {
    this.loading = true;

    if (this.isTenant()) {
      this.requestService.getMyRequests().subscribe({
        next: (requests) => {
          this.myRequests = requests;
          this.loading = false;
        },
        error: () => this.loading = false
      });
    }

    if (this.isLandlord()) {
      this.requestService.getSavedRequests().subscribe({
        next: (requests) => {
          this.savedRequests = requests;
          this.loading = false;
        },
        error: () => this.loading = false
      });
    }
  }

  isTenant(): boolean {
    return this.userRole === 'Tenant' || this.userRole === 'Both';
  }

  isLandlord(): boolean {
    return this.userRole === 'Landlord' || this.userRole === 'Both';
  }

  deleteRequest(requestId: number) {
    if (confirm('האם אתה בטוח שברצונך למחוק פניה זו?')) {
      this.requestService.deleteRequest(requestId).subscribe({
        next: () => this.loadData()
      });
    }
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/home']);
  }
}
