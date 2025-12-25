export interface PayslipData {
  netSalary?: number;
  familyStatus?: string;
  children?: number;
  pensionGross?: number;
  seniority?: number;
  idNumber?: string;
  month?: string;
}

export interface Request {
  requestId: number;
  userId: number;
  desiredRent: number;
  tempScore: number;
  finalScore: number;
  requestDate: string;
  cities: string[];
  
  // OCR Fields
  netSalary?: number;
  familyStatus?: string;
  children?: number;
  pensionGross?: number;
  seniority?: number;
  idNumber?: string;
  month?: string;
}

export interface CreateRequestDto {
  desiredRent: number;
  cities: string[];
  payslipFiles: File[];
}

export interface SearchRequestsDto {
  desiredRent: number;
  cities: string[];
}

export interface RequestListItem {
  requestId: number;
  desiredRent: number;
  finalScore: number;
  requestDate: string;
  cities: string[];
  tenantPhone: string;
}
