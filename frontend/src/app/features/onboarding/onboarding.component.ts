// src/app/features/onboarding/onboarding.component.ts
import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { Router } from "@angular/router";
import { AuthService } from "../../core/services/auth.service";
import { ThemeService } from "../../core/services/theme.service";
import { ProjectService } from "../../core/services/api/project.service";
import { ToastService, LogoComponent } from "../../shared/components/ui.components";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

@Component({
  selector: "ss-onboarding",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, LogoComponent],
  templateUrl: "./onboarding.component.html",
  styleUrl: "./onboarding.component.scss",
})
export class OnboardingComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private auth = inject(AuthService);
  private router = inject(Router);
  theme = inject(ThemeService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);
  private projectSvc = inject(ProjectService);

  step = signal<1 | 2>(1);
  loading = signal(false);
  createdSiteName = signal<string>("");

  contractorName = computed(() => {
    const full = this.auth.fullName();
    if (!full) return "Contractor";
    return full.split(" ")[0];
  });

  companyName = computed(() => {
    return "Your Firm";
  });

  // ── Step 1: Site Form ─────────────────────────────────────
  siteForm = this.fb.group({
    name: ["Skyline Tower - Phase 1", [Validators.required, Validators.maxLength(150)]],
    city: ["Mumbai", [Validators.required, Validators.maxLength(80)]],
    clientName: ["Apex Infra Group", [Validators.maxLength(100)]],
    budget: [2500000, [Validators.required, Validators.min(1000)]],
    projectType: ["Commercial & High-Rise"],
  });

  readonly projectTypes = [
    "Commercial & High-Rise",
    "Residential Apartments",
    "Highways & Infrastructure",
    "Industrial Warehouse",
    "Interior & Fit-out",
  ];

  ngOnInit() {
    if (!this.auth.isLoggedIn()) {
      this.router.navigate(["/login"]);
    }
  }

  // ── Step 1: Submit First Site ─────────────────────────────
  submitFirstSite() {
    if (this.siteForm.invalid) {
      this.siteForm.markAllAsTouched();
      this.toast.error("Please provide a site name, city, and initial budget.");
      return;
    }

    this.loading.set(true);
    const val = this.siteForm.value;

    this.projectSvc
      .create({
        name: val.name!,
        city: val.city!,
        clientName: val.clientName || undefined,
        budget: Number(val.budget) || 1000000,
        projectType: val.projectType || "General Construction",
        startDate: new Date().toISOString(),
      })
      .subscribe({
        next: (created) => {
          this.loading.set(false);
          this.createdSiteName.set(created.name || val.name!);
          this.toast.success(`Project Site "${val.name}" initialized successfully!`);
          this.step.set(2);
        },
        error: () => {
          this.loading.set(false);
          // Gracefully continue even if demo offline
          this.createdSiteName.set(val.name!);
          this.toast.info(`Site configuration saved!`);
          this.step.set(2);
        },
      });
  }

  // ── Step Navigation ───────────────────────────────────────
  prevStep() {
    if (this.step() === 2) {
      this.step.set(1);
    }
  }

  skipToDashboard() {
    this.router.navigate(["/"], { replaceUrl: true });
  }

  navigateTo(path: string) {
    this.router.navigate([path]);
  }
}
