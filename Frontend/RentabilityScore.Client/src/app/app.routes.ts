import { Routes } from '@angular/router';
import { HomeComponent } from './components/home/home.component';
import { authGuard, roleGuard } from './guards/auth.guard';

export const routes: Routes = [
  { path: '', redirectTo: '/home', pathMatch: 'full' },
  { path: 'home', component: HomeComponent },
  { 
    path: 'auth', 
    loadComponent: () => import('./components/auth/auth.component').then(m => m.AuthComponent)
  },
  { 
    path: 'user', 
    loadComponent: () => import('./components/user/user.component').then(m => m.UserComponent),
    canActivate: [authGuard]
  },
  { 
    path: 'request', 
    loadComponent: () => import('./components/request/request.component').then(m => m.RequestComponent),
    canActivate: [roleGuard('Tenant')]
  },
  { 
    path: 'score/:requestId', 
    loadComponent: () => import('./components/score/score.component').then(m => m.ScoreComponent),
    canActivate: [authGuard]
  },
  { 
    path: 'landlord', 
    loadComponent: () => import('./components/landlord/landlord.component').then(m => m.LandlordComponent),
    canActivate: [roleGuard('Landlord')]
  },
  { 
    path: 'table', 
    loadComponent: () => import('./components/table/table.component').then(m => m.TableComponent),
    canActivate: [roleGuard('Landlord')]
  },
  { 
    path: 'admin', 
    loadComponent: () => import('./components/admin/admin.component').then(m => m.AdminComponent),
    canActivate: [roleGuard('Admin')]
  },
  { path: '**', redirectTo: '/home' }
];
