import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Auth } from '../core/auth';

@Component({
  imports: [FormsModule],
  template: `
    <div class="row justify-content-center mt-5">
      <div class="col-sm-8 col-md-5 col-lg-3">
        <div class="card shadow-sm">
          <form class="card-body" #f="ngForm" (ngSubmit)="submit()">
            <h1 class="h4 mb-3 text-center">HR Attendance</h1>
            <label class="form-label" for="username">Username / employee code</label>
            <input id="username" name="username" class="form-control mb-3" autocomplete="username" required [(ngModel)]="username" />
            <label class="form-label" for="password">Password</label>
            <input id="password" name="password" type="password" class="form-control mb-3" autocomplete="current-password" required [(ngModel)]="password" />
            <button class="btn btn-primary w-100" [disabled]="f.invalid">Sign in</button>
          </form>
        </div>
      </div>
    </div>
  `,
})
export class LoginPage {
  private readonly auth = inject(Auth);
  protected username = '';
  protected password = '';

  protected submit() {
    // Errors are shown by the HTTP interceptor.
    this.auth.login(this.username, this.password).subscribe({ error: () => {} });
  }
}
