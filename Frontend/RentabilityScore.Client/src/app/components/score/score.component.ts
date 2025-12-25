import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { RequestService } from '../../services/request.service';
import { Request } from '../../models/request.model';

@Component({
  selector: 'app-score',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './score.component.html',
  styleUrl: './score.component.css'
})
export class ScoreComponent implements OnInit {
  request?: Request;
  loading: boolean = true;
  errorMessage: string = '';
  
  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private requestService: RequestService
  ) {}

  ngOnInit(): void {
    const requestId = this.route.snapshot.paramMap.get('requestId');
    if (requestId) {
      this.loadRequest(+requestId);
    } else {
      this.router.navigate(['/user']);
    }
  }

  loadRequest(requestId: number): void {
    this.requestService.getMyRequests().subscribe({
      next: (requests) => {
        this.request = requests.find(r => r.requestId === requestId);
        if (!this.request) {
          this.errorMessage = 'לא נמצאה פניה';
          this.router.navigate(['/user']);
        }
        this.loading = false;
      },
      error: (error) => {
        this.errorMessage = 'שגיאה בטעינת הנתונים';
        this.loading = false;
      }
    });
  }

  getScoreColor(): string {
    if (!this.request) return 'badge-neutral';
    if (this.request.finalScore >= 80) return 'badge-success';
    if (this.request.finalScore >= 60) return 'badge-warning';
    return 'badge-error';
  }

  getScoreMessage(): string {
    if (!this.request) return '';
    if (this.request.finalScore >= 80) return 'ציון מצוין! יש לך סיכוי גבוה להשכרה';
    if (this.request.finalScore >= 60) return 'ציון סביר, אבל יש מקום לשיפור';
    return 'ציון נמוך, כדאי לשפר את המצב הכלכלי';
  }

  sendSMS(): void {
    if (!this.request) return;
    alert('תכונת SMS תתווסף בקרוב. הציון שלך: ' + this.request.finalScore);
  }

  sendEmail(): void {
    if (!this.request) return;
    alert('תכונת Email תתווסף בקרוב. הציון שלך: ' + this.request.finalScore);
  }
}
