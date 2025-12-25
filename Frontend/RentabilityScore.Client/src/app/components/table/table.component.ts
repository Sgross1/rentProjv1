import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { RequestService } from '../../services/request.service';
import { RequestListItem } from '../../models/request.model';

@Component({
  selector: 'app-table',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './table.component.html',
  styleUrl: './table.component.css'
})
export class TableComponent implements OnInit {
  results: RequestListItem[] = [];
  searchParams: any = null;
  
  sortBy: 'date' | 'score' = 'score';
  sortDesc: boolean = true;
  
  revealedPhones: Set<number> = new Set();
  savedRequests: Set<number> = new Set();

  constructor(
    private router: Router,
    private requestService: RequestService
  ) {
    const navigation = this.router.getCurrentNavigation();
    if (navigation?.extras.state) {
      this.results = navigation.extras.state['results'] || [];
      this.searchParams = navigation.extras.state['searchParams'];
    }
  }

  ngOnInit(): void {
    if (this.results.length === 0 && !this.searchParams) {
      this.router.navigate(['/landlord']);
    }
    this.loadSavedRequests();
  }

  loadSavedRequests(): void {
    this.requestService.getSavedRequests().subscribe({
      next: (saved) => {
        saved.forEach(req => this.savedRequests.add(req.requestId));
      },
      error: (error) => console.error('Failed to load saved requests:', error)
    });
  }

  sortByDate(): void {
    if (this.sortBy === 'date') {
      this.sortDesc = !this.sortDesc;
    } else {
      this.sortBy = 'date';
      this.sortDesc = true;
    }
    this.applySorting();
  }

  sortByScore(): void {
    if (this.sortBy === 'score') {
      this.sortDesc = !this.sortDesc;
    } else {
      this.sortBy = 'score';
      this.sortDesc = true;
    }
    this.applySorting();
  }

  applySorting(): void {
    this.results.sort((a, b) => {
      let comparison = 0;
      if (this.sortBy === 'date') {
        comparison = new Date(a.requestDate).getTime() - new Date(b.requestDate).getTime();
      } else {
        comparison = a.finalScore - b.finalScore;
      }
      return this.sortDesc ? -comparison : comparison;
    });
  }

  revealPhone(requestId: number): void {
    this.revealedPhones.add(requestId);
  }

  isPhoneRevealed(requestId: number): boolean {
    return this.revealedPhones.has(requestId);
  }

  isSaved(requestId: number): boolean {
    return this.savedRequests.has(requestId);
  }

  saveRequest(requestId: number): void {
    if (this.isSaved(requestId)) {
      return; // Already saved
    }

    this.requestService.saveRequest(requestId).subscribe({
      next: () => {
        this.savedRequests.add(requestId);
        alert('הפניה נשמרה בהצלחה');
      },
      error: (error) => {
        alert('שגיאה בשמירת הפניה');
      }
    });
  }

  getAverageScore(): number {
    if (this.results.length === 0) return 0;
    const sum = this.results.reduce((acc, r) => acc + r.finalScore, 0);
    return sum / this.results.length;
  }

  newSearch(): void {
    this.router.navigate(['/landlord']);
  }
}
