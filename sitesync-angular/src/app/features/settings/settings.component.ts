// src/app/features/settings/settings.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { OrganizationService, SubscriptionService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import {
  OrganizationResponseDto,
  SubscriptionResponseDto,
  UserResponseDto,
  UpdateOrganizationDto,
  UpdateUserDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ProgressBarComponent,
  EmptyStateComponent,
  SkeletonComponent,
  SsPhoneInputComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { strongPasswordValidator } from "../../core/utils/password.validator";

@Component({
  selector: "ss-settings",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    AvatarComponent,
    BadgeComponent,
    ProgressBarComponent,
    EmptyStateComponent,
    SkeletonComponent,
    SsDatePipe,
    SsPhoneInputComponent,
  ],
  templateUrl: "./settings.component.html",
  styleUrl: "./settings.component.scss",
})
export class SettingsComponent implements OnInit {
  private orgSvc = inject(OrganizationService);
  private subSvc = inject(SubscriptionService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  activeTab = signal<"company" | "subscription" | "profile" | "security">("profile");
  loading = signal(true);
  actionLoading = signal(false);

  orgData = signal<OrganizationResponseDto | null>(null);
  subData = signal<SubscriptionResponseDto | null>(null);
  userData = signal<UserResponseDto | null>(null);

  // Forms
  companyForm = this.fb.group({
    name: ["", [Validators.required, Validators.maxLength(200)]],
    address: [""],
    city: [""],
    state: [""],
    gstNumber: [""],
    phone: [""],
    email: ["", [Validators.email]],
  });

  profileForm = this.fb.group({
    fullName: ["", [Validators.required, Validators.maxLength(200)]],
    phone: [""],
    email: ["", [Validators.email]],
    skill: [""],
  });

  passwordForm = this.fb.group({
    currentPassword: ["", [Validators.required]],
    newPassword: ["", [Validators.required, Validators.minLength(8), strongPasswordValidator()]],
    confirmPassword: ["", [Validators.required]],
  });

  ngOnInit() {
    if (this.auth.isAdmin()) {
      this.activeTab.set("company");
    }
    this.loadData();
  }

  loadData() {
    this.loading.set(true);

    if (this.auth.isAdmin()) {
      this.orgSvc.getMyOrganization().subscribe({
        next: (org) => {
          this.orgData.set(org);
          this.companyForm.patchValue({
            name: org.name,
            address: org.address || "",
            city: org.city || "",
            state: org.state || "",
            gstNumber: org.gstNumber || "",
            phone: org.phone || "",
            email: org.email || "",
          });
        },
      });

      this.subSvc.getMySubscription().subscribe({
        next: (sub) => this.subData.set(sub),
      });
    }

    this.userSvc.getMyProfile().subscribe({
      next: (u) => {
        this.userData.set(u);
        this.profileForm.patchValue({
          fullName: u.fullName,
          phone: u.phone || "",
          email: u.email || "",
          skill: u.skill || "",
        });
        this.loading.set(false);
      },
      error: () => {
        const currentUserId = this.auth.user()?.userId;
        if (currentUserId) {
          this.userSvc.getById(currentUserId).subscribe({
            next: (u) => {
              this.userData.set(u);
              this.profileForm.patchValue({
                fullName: u.fullName,
                phone: u.phone || "",
                email: u.email || "",
                skill: u.skill || "",
              });
              this.loading.set(false);
            },
            error: () => this.loading.set(false),
          });
        } else {
          this.loading.set(false);
        }
      },
    });
  }

  submitCompany() {
    if (this.companyForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.companyForm.value;
    const dto: UpdateOrganizationDto = {
      name: v.name!,
      address: v.address || undefined,
      city: v.city || undefined,
      state: v.state || undefined,
      gstNumber: v.gstNumber || undefined,
      phone: v.phone || undefined,
      email: v.email || undefined,
    };

    this.orgSvc.updateMyOrganization(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.toast.success("Company profile updated ✓");
        this.loadData();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update company details.");
      },
    });
  }

  submitProfile() {
    if (this.profileForm.invalid) return;
    const current = this.userData();
    if (!current) return;

    this.actionLoading.set(true);
    const v = this.profileForm.value;
    const dto: UpdateUserDto = {
      fullName: v.fullName!,
      phone: v.phone || undefined,
      email: v.email || undefined,
      skill: v.skill || undefined,
      dailyWage: current.dailyWage || 0,
      isActive: current.isActive,
      address: current.address,
      city: current.city,
      state: current.state,
      emergencyContact: current.emergencyContact,
    };

    this.userSvc.updateMyProfile(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.auth.updateCurrentUser({ fullName: v.fullName! });
        this.toast.success("Personal profile updated ✓");
        this.loadData();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update profile.");
      },
    });
  }

  submitPassword() {
    if (this.passwordForm.invalid) return;
    const { currentPassword, newPassword, confirmPassword } = this.passwordForm.value;
    if (newPassword !== confirmPassword) {
      this.toast.error("New passwords do not match.");
      return;
    }

    this.actionLoading.set(true);
    this.auth
      .changePassword({
        currentPassword: currentPassword!,
        newPassword: newPassword!,
      })
      .subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.passwordForm.reset();
          this.toast.success("Password changed successfully ✓");
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Incorrect current password.");
        },
      });
  }
}
