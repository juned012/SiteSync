import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { Router, RouterLink } from "@angular/router";
import { AuthService } from "../../../core/services/auth.service";
import { ThemeService } from "../../../core/services/theme.service";
import { LogoComponent } from "../../../shared/components/ui.components";
import { BRAND_CONFIG } from "../../../core/constants/brand.constants";

@Component({
  selector: "ss-login",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, LogoComponent],
  templateUrl: "./login.component.html",
  styleUrl: "./login.component.scss",
})
export class Login implements OnInit {
  readonly brand = BRAND_CONFIG;
  private auth = inject(AuthService);
  private router = inject(Router);
  theme = inject(ThemeService);
  private fb = inject(FormBuilder);

  loading = signal(false);
  error = signal("");
  showPassword = signal(false);

  form = this.fb.group({
    username: ["", [Validators.required]],
    password: ["", [Validators.required]],
  });

  ngOnInit() {
    if (this.auth.isLoggedIn()) {
      this.auth.redirectByRole(this.auth.role()!);
    }
  }

  toggleShowPassword() {
    this.showPassword.update((v) => !v);
  }

  submit() {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set("");

    const { username, password } = this.form.value;

    this.auth
      .login({
        username: username!.trim(),
        password: password!,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
        },
        error: (e) => {
          this.loading.set(false);
          this.error.set(
            e?.error?.message ||
              "Invalid username or password. Please check your credentials."
          );
        },
      });
  }
}
