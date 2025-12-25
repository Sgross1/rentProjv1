import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

interface UserItem {
  userId: number;
  email: string;
  firstName: string;
  lastName: string;
  phone: string;
  role: string;
  joinDate: string;
}

interface RequestItem {
  requestId: number;
  userId: number;
  desiredRent: number;
  finalScore: number;
  requestDate: string;
  cities: string[];
}

interface Statistics {
  totalUsers: number;
  totalRequests: number;
  usersByRole: { [key: string]: number };
  requestsByMonth: { month: string; count: number }[];
  requestsByCity: { city: string; count: number }[];
  averageScore: number;
}

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './admin.component.html',
  styleUrl: './admin.component.css'
})
export class AdminComponent implements OnInit {
  activeTab: 'users' | 'requests' | 'stats' = 'users';
  
  users: UserItem[] = [];
  requests: RequestItem[] = [];
  statistics?: Statistics;
  
  userSearchTerm: string = '';
  requestSearchTerm: string = '';
  
  loading: boolean = false;
  errorMessage: string = '';

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadUsers();
  }

  setActiveTab(tab: 'users' | 'requests' | 'stats'): void {
    this.activeTab = tab;
    if (tab === 'users' && this.users.length === 0) {
      this.loadUsers();
    } else if (tab === 'requests' && this.requests.length === 0) {
      this.loadRequests();
    } else if (tab === 'stats' && !this.statistics) {
      this.loadStatistics();
    }
  }

  loadUsers(): void {
    this.loading = true;
    this.http.get<UserItem[]>(`${environment.apiUrl}/admin/users`).subscribe({
      next: (users) => {
        this.users = users;
        this.loading = false;
      },
      error: (error) => {
        this.errorMessage = 'שגיאה בטעינת משתמשים';
        this.loading = false;
      }
    });
  }

  loadRequests(): void {
    this.loading = true;
    this.http.get<RequestItem[]>(`${environment.apiUrl}/admin/requests`).subscribe({
      next: (requests) => {
        this.requests = requests;
        this.loading = false;
      },
      error: (error) => {
        this.errorMessage = 'שגיאה בטעינת פניות';
        this.loading = false;
      }
    });
  }

  loadStatistics(): void {
    this.loading = true;
    this.http.get<Statistics>(`${environment.apiUrl}/admin/statistics`).subscribe({
      next: (stats) => {
        this.statistics = stats;
        this.loading = false;
      },
      error: (error) => {
        this.errorMessage = 'שגיאה בטעינת סטטיסטיקות';
        this.loading = false;
      }
    });
  }

  deleteUser(userId: number): void {
    if (!confirm('האם אתה בטוח שברצונך למחוק משתמש זה?')) return;
    
    this.http.delete(`${environment.apiUrl}/admin/users/${userId}`).subscribe({
      next: () => {
        this.users = this.users.filter(u => u.userId !== userId);
        alert('המשתמש נמחק בהצלחה');
      },
      error: (error) => alert('שגיאה במחיקת משתמש')
    });
  }

  changeUserRole(userId: number, newRole: string): void {
    this.http.put(`${environment.apiUrl}/admin/users/${userId}/role`, { role: newRole }).subscribe({
      next: () => {
        const user = this.users.find(u => u.userId === userId);
        if (user) user.role = newRole;
        alert('התפקיד עודכן בהצלחה');
      },
      error: (error) => alert('שגיאה בעדכון תפקיד')
    });
  }

  deleteRequest(requestId: number): void {
    if (!confirm('האם אתה בטוח שברצונך למחוק פניה זו?')) return;
    
    this.http.delete(`${environment.apiUrl}/request/${requestId}`).subscribe({
      next: () => {
        this.requests = this.requests.filter(r => r.requestId !== requestId);
        alert('הפניה נמחקה בהצלחה');
      },
      error: (error) => alert('שגיאה במחיקת פניה')
    });
  }

  get filteredUsers(): UserItem[] {
    if (!this.userSearchTerm) return this.users;
    const term = this.userSearchTerm.toLowerCase();
    return this.users.filter(u => 
      u.email.toLowerCase().includes(term) ||
      u.firstName.toLowerCase().includes(term) ||
      u.lastName.toLowerCase().includes(term)
    );
  }

  get filteredRequests(): RequestItem[] {
    if (!this.requestSearchTerm) return this.requests;
    const term = this.requestSearchTerm.toLowerCase();
    return this.requests.filter(r => 
      r.requestId.toString().includes(term) ||
      r.userId.toString().includes(term) ||
      r.cities.some(c => c.toLowerCase().includes(term))
    );
  }
}
