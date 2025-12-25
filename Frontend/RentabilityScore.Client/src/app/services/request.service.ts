import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Request, CreateRequestDto, SearchRequestsDto, RequestListItem } from '../models/request.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class RequestService {
  private apiUrl = environment.apiUrl + '/request';

  constructor(private http: HttpClient) {}

  createRequest(dto: CreateRequestDto): Observable<Request> {
    const formData = new FormData();
    formData.append('desiredRent', dto.desiredRent.toString());
    
    dto.cities.forEach(city => {
      formData.append('cities', city);
    });
    
    dto.payslipFiles.forEach(file => {
      formData.append('payslipFiles', file);
    });

    return this.http.post<Request>(`${this.apiUrl}/create`, formData);
  }

  updatePayslips(requestId: number, files: File[]): Observable<Request> {
    const formData = new FormData();
    formData.append('requestId', requestId.toString());
    
    files.forEach(file => {
      formData.append('payslipFiles', file);
    });

    return this.http.put<Request>(`${this.apiUrl}/update-payslips`, formData);
  }

  getMyRequests(): Observable<Request[]> {
    return this.http.get<Request[]>(`${this.apiUrl}/my-requests`);
  }

  deleteRequest(requestId: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${requestId}`);
  }

  updateRequest(requestId: number, desiredRent?: number, cities?: string[]): Observable<Request> {
    return this.http.put<Request>(`${this.apiUrl}/update`, {
      requestId,
      desiredRent,
      cities
    });
  }

  searchRequests(dto: SearchRequestsDto): Observable<RequestListItem[]> {
    return this.http.post<RequestListItem[]>(`${this.apiUrl}/search`, dto);
  }

  saveRequest(requestId: number): Observable<any> {
    return this.http.post(`${this.apiUrl}/save/${requestId}`, {});
  }

  getSavedRequests(): Observable<RequestListItem[]> {
    return this.http.get<RequestListItem[]>(`${this.apiUrl}/saved`);
  }
}
