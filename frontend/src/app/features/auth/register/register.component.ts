// src/app/features/auth/register/register.component.ts
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { Router, RouterLink } from "@angular/router";
import { AuthService } from "../../../core/services/auth.service";
import { ThemeService } from "../../../core/services/theme.service";
import { ToastService, SsPhoneInputComponent, LogoComponent } from "../../../shared/components/ui.components";
import { strongPasswordValidator, PASSWORD_REQUIREMENTS_MSG } from "../../../core/utils/password.validator";
import { BRAND_CONFIG } from "../../../core/constants/brand.constants";

export interface SpecializationOption {
  id: string;
  label: string;
  icon: string;
  desc: string;
}

@Component({
  selector: "ss-register",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, SsPhoneInputComponent, LogoComponent],
  templateUrl: "./register.component.html",
  styleUrl: "./register.component.scss",
})
export class RegisterComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private auth = inject(AuthService);
  private router = inject(Router);
  theme = inject(ThemeService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);
  private destroyRef = inject(DestroyRef);

  loading = signal(false);
  error = signal("");
  showPassword = signal(false);
  showConfirmPassword = signal(false);
  step = signal<1 | 2>(1);

  readonly specializations: SpecializationOption[] = [
    { id: "general", label: "General Contractor", icon: "foundation", desc: "Commercial, Civil & Residential" },
    { id: "infrastructure", label: "Roads & Infra", icon: "traffic", desc: "Highways, Paving & Earthworks" },
    { id: "commercial", label: "Commercial & Industrial", icon: "domain", desc: "Offices, Warehouses & Plants" },
    { id: "mep", label: "MEP & Electrical", icon: "bolt", desc: "Mechanical, Electrical, HVAC" },
    { id: "interiors", label: "Interior & Fit-out", icon: "architecture", desc: "Turnkey, Renovation & Design" },
  ];

  selectedSpecialization = signal<string>("General Contractor");
  passwordValue = signal<string>("");

  passwordMetrics = computed(() => {
    const pwd = this.passwordValue() || "";
    const hasMinLength = pwd.length >= 8;
    const hasUpper = /[A-Z]/.test(pwd);
    const hasLower = /[a-z]/.test(pwd);
    const hasNumber = /[0-9]/.test(pwd);
    const hasSpecial = /[^A-Za-z0-9]/.test(pwd);

    let score = 0;
    if (hasMinLength) score++;
    if (hasUpper && hasLower) score++;
    if (hasNumber) score++;
    if (hasSpecial) score++;

    let label = "Enter password";
    let colorClass = "strength-none";
    let widthPercent = 0;

    if (pwd.length === 0) {
      label = "Enter password";
      colorClass = "strength-none";
      widthPercent = 0;
    } else if (score <= 1) {
      label = "Weak";
      colorClass = "strength-weak";
      widthPercent = 25;
    } else if (score === 2) {
      label = "Fair";
      colorClass = "strength-fair";
      widthPercent = 50;
    } else if (score === 3) {
      label = "Good";
      colorClass = "strength-good";
      widthPercent = 75;
    } else if (score >= 4) {
      label = "Strong";
      colorClass = "strength-strong";
      widthPercent = 100;
    }

    return {
      score,
      label,
      colorClass,
      widthPercent,
      hasMinLength,
      hasUpper,
      hasLower,
      hasNumber,
      hasSpecial,
    };
  });

  form = this.fb.group({
    fullName: ["", [Validators.required, Validators.maxLength(200)]],
    email: ["", [Validators.required, Validators.email, Validators.maxLength(200)]],
    phone: ["", [Validators.required, Validators.maxLength(50)]],
    password: [
      "",
      [
        Validators.required,
        Validators.minLength(8),
        strongPasswordValidator(),
        Validators.maxLength(100),
      ],
    ],
    confirmPassword: ["", [Validators.required]],
    companyName: ["", [Validators.required, Validators.maxLength(200)]],
    businessAddress: ["", [Validators.maxLength(500)]],
    city: ["", [Validators.maxLength(100)]],
    state: ["", [Validators.maxLength(100)]],
    gstNumber: ["", [Validators.maxLength(50)]],
  });

  ngOnInit() {
    if (this.auth.isLoggedIn()) {
      this.auth.redirectByRole(this.auth.role()!);
    }

    this.form.get("password")?.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        this.passwordValue.set(val || "");
      });
  }

  toggleShowPassword() {
    this.showPassword.update((v) => !v);
  }

  toggleShowConfirmPassword() {
    this.showConfirmPassword.update((v) => !v);
  }

  setSpecialization(label: string) {
    this.selectedSpecialization.set(label);
  }

  nextStep() {
    // Validate Step 1 fields
    const { fullName, email, phone, password, confirmPassword } = this.form.controls;
    if (fullName.invalid || email.invalid || phone.invalid || password.invalid || confirmPassword.invalid) {
      fullName.markAsTouched();
      email.markAsTouched();
      phone.markAsTouched();
      password.markAsTouched();
      confirmPassword.markAsTouched();
      if (phone.invalid) {
        const phoneErr = phone.errors?.["message"] || "Enter a valid mobile phone number.";
        this.error.set(phoneErr);
      } else if (password.invalid) {
        this.error.set(PASSWORD_REQUIREMENTS_MSG);
      } else if (email.invalid) {
        this.error.set("Enter a valid business email address.");
      } else {
        this.error.set("Complete all required personal and security fields to continue.");
      }
      return;
    }
    if (this.form.value.password !== this.form.value.confirmPassword) {
      this.error.set("Passwords do not match. Confirm your new password.");
      return;
    }
    this.error.set("");
    this.step.set(2);
  }

  prevStep() {
    this.error.set("");
    this.step.set(1);
  }

  submit() {
    if (this.form.invalid) {
      this.error.set("Please complete all required fields correctly.");
      return;
    }
    if (this.form.value.password !== this.form.value.confirmPassword) {
      this.error.set("Passwords do not match.");
      return;
    }

    this.loading.set(true);
    this.error.set("");

    const val = this.form.value;

    this.auth
      .registerContractor({
        fullName: val.fullName!,
        email: val.email!,
        phone: val.phone!,
        password: val.password!,
        companyName: val.companyName!,
        businessAddress: val.businessAddress || undefined,
        city: val.city || undefined,
        state: val.state || undefined,
        gstNumber: val.gstNumber || undefined,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
          this.toast.success(`Welcome to ${this.brand.name}! Your ${this.brand.defaultTrialDays}-day Pro trial is active.`);
          this.router.navigate(["/onboarding"], { replaceUrl: true });
        },
        error: (e) => {
          this.loading.set(false);
          const serverMsg = e?.error?.message;
          if (serverMsg) {
            this.error.set(serverMsg);
            if (serverMsg.toLowerCase().includes("email") || serverMsg.toLowerCase().includes("phone")) {
              this.step.set(1);
            }
          } else {
            this.error.set(
              "Registration failed. Please verify that this email or phone number isn't already registered."
            );
          }
        },
      });
  }
}
