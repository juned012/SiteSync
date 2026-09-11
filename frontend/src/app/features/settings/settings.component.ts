import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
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
  SubscriptionUsageDto,
  BillingInvoiceDto,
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
import { RouterLink } from "@angular/router";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { strongPasswordValidator } from "../../core/utils/password.validator";
import { formatStorage, formatBytesToStorage } from "../../core/utils/storage.utils";

@Component({
  selector: "ss-settings",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    RouterLink,
    ReactiveFormsModule,
    AvatarComponent,
    BadgeComponent,
    ProgressBarComponent,
    EmptyStateComponent,
    SkeletonComponent,
    SsDatePipe,
    InrFormatPipe,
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
  usageData = signal<SubscriptionUsageDto | null>(null);
  billingHistory = signal<BillingInvoiceDto[]>([]);
  subscriptionHistory = signal<SubscriptionResponseDto[]>([]);
  historySubTab = signal<"invoices" | "timeline">("invoices");
  userData = signal<UserResponseDto | null>(null);

  readonly formatStorage = formatStorage;
  readonly formatBytesToStorage = formatBytesToStorage;

  storageUsagePercent = computed(() => {
    const u = this.usageData();
    if (u?.storageUsagePercent !== undefined && u?.storageUsagePercent !== null) {
      return u.storageUsagePercent;
    }
    if (!u || !u.maxStorageMB || u.maxStorageMB <= 0) return 0;
    const currentBytes = u.currentStorageBytes || 0;
    const maxBytes = u.maxStorageMB * 1024 * 1024;
    return Number(((currentBytes / maxBytes) * 100).toFixed(2));
  });

  storageUsedMB = computed(() => {
    const u = this.usageData();
    if (!u) return 0;
    return Number(((u.currentStorageBytes || 0) / (1024 * 1024)).toFixed(1));
  });

  storageUsedFormatted = computed(() => {
    const u = this.usageData();
    return u?.currentStorageFormatted || formatBytesToStorage(u?.currentStorageBytes || 0);
  });

  storageMaxFormatted = computed(() => {
    const u = this.usageData();
    return u?.maxStorageFormatted || formatStorage(u?.maxStorageMB || 500);
  });

  storageRemainingFormatted = computed(() => {
    const u = this.usageData();
    if (u?.remainingStorageFormatted) return u.remainingStorageFormatted;
    const maxBytes = (u?.maxStorageMB || 500) * 1024 * 1024;
    const usedBytes = u?.currentStorageBytes || 0;
    const remBytes = Math.max(0, maxBytes - usedBytes);
    return formatBytesToStorage(remBytes);
  });

  parsedFeatures = computed<string[]>(() => {
    const u = this.usageData();
    const raw = u?.features || this.subData()?.planFeatures;
    if (!raw) return [];
    try {
      if (raw.trim().startsWith('[')) {
        const arr = JSON.parse(raw);
        if (Array.isArray(arr)) return arr.map((f: any) => String(f).trim()).filter(Boolean);
      }
      return raw.split(',').map((f: string) => f.trim()).filter(Boolean);
    } catch {
      return raw.split(',').map((f: string) => f.trim()).filter(Boolean);
    }
  });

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
    username: [
      "",
      [
        Validators.required,
        Validators.minLength(3),
        Validators.maxLength(50),
        Validators.pattern(/^[a-zA-Z0-9._-]+$/),
      ],
    ],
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

      this.subSvc.getMyUsage().subscribe({
        next: (usage) => this.usageData.set(usage),
      });

      this.subSvc.getMyBillingHistory().subscribe({
        next: (invoices) => this.billingHistory.set(invoices || []),
      });

      this.subSvc.getMySubscriptionHistory().subscribe({
        next: (history) => this.subscriptionHistory.set(history || []),
      });
    }

    this.userSvc.getMyProfile().subscribe({
      next: (u) => {
        this.userData.set(u);
        this.profileForm.patchValue({
          fullName: u.fullName,
          username: u.username || "",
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
                username: u.username || "",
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
        this.toast.success("Company profile updated successfully.");
        this.loadData();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update company details.");
      },
    });
  }

  submitProfile() {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }
    const current = this.userData();
    if (!current) return;

    this.actionLoading.set(true);
    const v = this.profileForm.value;
    const cleanUsername = v.username ? v.username.trim() : undefined;

    const dto: UpdateUserDto = {
      fullName: v.fullName!.trim(),
      username: cleanUsername,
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
      next: (res: any) => {
        this.actionLoading.set(false);
        const resolvedUsername = cleanUsername || current.username;
        this.auth.updateCurrentUser({
          fullName: v.fullName!.trim(),
          username: resolvedUsername,
          ...(res?.token ? { token: res.token } : {}),
        });
        this.userData.update((prev) =>
          prev ? { ...prev, fullName: v.fullName!.trim(), username: resolvedUsername } : prev
        );
        this.toast.success("Profile updated successfully.");
        this.loadData();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        const errorMsg = err?.error?.message || "Failed to update profile.";
        if (errorMsg.toLowerCase().includes("username")) {
          this.profileForm.get("username")?.setErrors({ serverError: errorMsg });
        }
        this.toast.error(errorMsg);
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
          this.toast.success("Password changed successfully.");
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Incorrect current password.");
        },
      });
  }

  cancellingDowngrade = signal(false);

  cancelDowngrade() {
    this.cancellingDowngrade.set(true);
    this.subSvc.cancelScheduledDowngrade().subscribe({
      next: () => {
        this.cancellingDowngrade.set(false);
        this.toast.success("Scheduled downgrade cancelled. Your current plan will renew normally.");
        this.loadData();
      },
      error: (err: any) => {
        this.cancellingDowngrade.set(false);
        this.toast.error(err?.error?.message || "Failed to cancel scheduled downgrade.");
      },
    });
  }
}
