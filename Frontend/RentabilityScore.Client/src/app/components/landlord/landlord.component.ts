import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { RequestService } from '../../services/request.service';

@Component({
  selector: 'app-landlord',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './landlord.component.html',
  styleUrl: './landlord.component.css'
})
export class LandlordComponent {
  desiredRent: number = 0;
  cities: string[] = [];
  cityInput: string = '';
  allCities: string[] = [];
  filteredCities: string[] = [];
  
  searching: boolean = false;
  errorMessage: string = '';

  constructor(
    private requestService: RequestService,
    private router: Router
  ) {
    this.loadIsraelCities();
  }

  loadIsraelCities(): void {
    fetch('https://data.gov.il/api/action/datastore_search?resource_id=d4901968-dad3-4845-a9b0-a57d027f11ab&limit=1000')
      .then(response => response.json())
      .then(data => {
        if (data.success && data.result?.records) {
          this.allCities = data.result.records
            .map((record: any) => record['שם_ישוב'] || record['name'])
            .filter((name: string) => name)
            .sort();
        }
      })
      .catch(error => {
        console.error('Failed to load cities:', error);
        this.allCities = ['תל אביב-יפו', 'ירושלים', 'חיפה', 'ראשון לציון', 'פתח תקווה', 'אשדוד', 'נתניה', 'באר שבע', 'בני ברק', 'חולון'];
      });
  }

  onCityInputChange(): void {
    if (this.cityInput.trim()) {
      this.filteredCities = this.allCities.filter(city => 
        city.includes(this.cityInput.trim())
      ).slice(0, 10);
    } else {
      this.filteredCities = [];
    }
  }

  selectCity(city: string): void {
    if (!this.cities.includes(city)) {
      this.cities.push(city);
    }
    this.cityInput = '';
    this.filteredCities = [];
  }

  removeCity(index: number): void {
    this.cities.splice(index, 1);
  }

  canSearch(): boolean {
    return this.desiredRent > 0 && this.cities.length > 0;
  }

  searchRequests(): void {
    if (!this.canSearch()) {
      this.errorMessage = 'נא למלא שכר דירה ולבחור לפחות יישוב אחד';
      return;
    }

    this.searching = true;
    this.errorMessage = '';

    this.requestService.searchRequests({
      desiredRent: this.desiredRent,
      cities: this.cities
    }).subscribe({
      next: (results) => {
        // Navigate to table component with search results
        this.router.navigate(['/table'], { 
          state: { 
            results: results,
            searchParams: {
              desiredRent: this.desiredRent,
              cities: this.cities
            }
          } 
        });
      },
      error: (error) => {
        this.errorMessage = error.error?.message || 'שגיאה בחיפוש';
        this.searching = false;
      }
    });
  }
}
