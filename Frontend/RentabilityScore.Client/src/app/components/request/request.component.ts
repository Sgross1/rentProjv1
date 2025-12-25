import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { RequestService } from '../../services/request.service';

@Component({
  selector: 'app-request',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './request.component.html',
  styleUrl: './request.component.css'
})
export class RequestComponent implements OnInit {
  desiredRent: number = 0;
  cities: string[] = [];
  cityInput: string = '';
  allCities: string[] = [];
  filteredCities: string[] = [];
  
  payslipFiles: File[] = [];
  includeSpouseFiles: boolean = false;
  
  uploading: boolean = false;
  errorMessage: string = '';

  constructor(
    private requestService: RequestService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadIsraelCities();
  }

  loadIsraelCities(): void {
    // Load Israel cities from government API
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
        // Fallback cities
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

  onFileSelected(event: any): void {
    const files: FileList = event.target.files;
    this.payslipFiles = Array.from(files);
    this.errorMessage = '';
  }

  toggleSpouseFiles(): void {
    this.includeSpouseFiles = !this.includeSpouseFiles;
    if (!this.includeSpouseFiles) {
      // Reset files if toggled off
      this.payslipFiles = this.payslipFiles.slice(0, 3);
    }
  }

  canSubmit(): boolean {
    const requiredFiles = this.includeSpouseFiles ? 6 : 3;
    return this.desiredRent > 0 && 
           this.cities.length > 0 && 
           this.payslipFiles.length === requiredFiles;
  }

  async submitRequest(): Promise<void> {
    if (!this.canSubmit()) {
      this.errorMessage = 'נא למלא את כל השדות ולהעלות את מספר התלושים הנדרש';
      return;
    }

    this.uploading = true;
    this.errorMessage = '';

    try {
      const response = await this.requestService.createRequest({
        desiredRent: this.desiredRent,
        cities: this.cities,
        payslipFiles: this.payslipFiles
      }).toPromise();

      if (response?.requestId) {
        this.router.navigate(['/score', response.requestId]);
      }
    } catch (error: any) {
      this.errorMessage = error.error?.message || 'שגיאה ביצירת הפניה';
      this.uploading = false;
    }
  }
}
