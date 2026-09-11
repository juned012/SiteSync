namespace SiteSync.API.Common;

/// <summary>
/// Application-wide constants for roles, statuses, and configuration values.
/// </summary>
public static class AppConstants
{
    // ── Roles ──────────────────────────────────────────────────
    public static class Roles
    {
        public const string SuperAdmin = "SUPER_ADMIN";
        public const string CompanyOwner = "COMPANY_OWNER";
        public const string Admin = "ADMIN"; // Retained for backwards-compatibility during migration
        public const string Manager = "MANAGER";
        public const string Supervisor = "SUPERVISOR";
        public const string Labour = "LABOUR";

        public static readonly string[] All = { SuperAdmin, CompanyOwner, Manager, Supervisor, Labour };
        public static readonly string[] OrgRoles = { CompanyOwner, Manager, Supervisor, Labour };
    }

    // ── Plan Names ─────────────────────────────────────────────
    public static class PlanNames
    {
        public const string FreeTrial = "FREE_TRIAL";
        public const string Basic = "BASIC";
        public const string Professional = "PROFESSIONAL";
        public const string Enterprise = "ENTERPRISE";
    }

    // ── Project Statuses ───────────────────────────────────────
    public static class ProjectStatus
    {
        public const string Planned = "PLANNED";
        public const string Active = "ACTIVE";
        public const string OnHold = "ON_HOLD";
        public const string Completed = "COMPLETED";
        public const string Cancelled = "CANCELLED";
    }

    // ── Attendance Statuses ────────────────────────────────────
    public static class AttendanceStatus
    {
        public const string Present = "PRESENT";
        public const string Absent = "ABSENT";
        public const string HalfDay = "HALF_DAY";
        public const string Leave = "LEAVE";
        public const string Late = "LATE";
    }

    // ── Task Statuses ──────────────────────────────────────────
    public static class TaskStatus
    {
        public const string Todo = "TODO";
        public const string InProgress = "IN_PROGRESS";
        public const string Blocked = "BLOCKED";
        public const string Completed = "COMPLETED";
    }

    // ── Task Priorities ────────────────────────────────────────
    public static class TaskPriority
    {
        public const string Low = "LOW";
        public const string Medium = "MEDIUM";
        public const string High = "HIGH";
        public const string Urgent = "URGENT";
    }

    // ── Expense Categories ─────────────────────────────────────
    public static class ExpenseCategory
    {
        public const string Labour = "LABOUR";
        public const string Material = "MATERIAL";
        public const string Equipment = "EQUIPMENT";
        public const string Transport = "TRANSPORT";
        public const string Fuel = "FUEL";
        public const string ContractorPayment = "CONTRACTOR_PAYMENT";
        public const string Maintenance = "MAINTENANCE";
        public const string Food = "FOOD";
        public const string Miscellaneous = "MISCELLANEOUS";
    }

    // ── Payment Types ──────────────────────────────────────────
    public static class PaymentType
    {
        public const string Daily = "DAILY";
        public const string Weekly = "WEEKLY";
        public const string Monthly = "MONTHLY";
        public const string Advance = "ADVANCE";
        public const string Bonus = "BONUS";
        public const string Deduction = "DEDUCTION";
    }

    // ── Payment Methods ────────────────────────────────────────
    public static class PaymentMethod
    {
        public const string Cash = "CASH";
        public const string Upi = "UPI";
        public const string BankTransfer = "BANK_TRANSFER";
        public const string Cheque = "CHEQUE";
        public const string Card = "CARD";
        public const string Other = "OTHER";
    }

    // ── Material Request Statuses ──────────────────────────────
    public static class MaterialRequestStatus
    {
        public const string Pending = "PENDING";
        public const string Approved = "APPROVED";
        public const string Rejected = "REJECTED";
        public const string PartiallyIssued = "PARTIALLY_ISSUED";
        public const string Issued = "ISSUED";
    }

    // ── Issue Statuses ─────────────────────────────────────────
    public static class IssueStatus
    {
        public const string Open = "OPEN";
        public const string InProgress = "IN_PROGRESS";
        public const string Resolved = "RESOLVED";
        public const string Closed = "CLOSED";
    }

    // ── Issue Priorities ───────────────────────────────────────
    public static class IssuePriority
    {
        public const string Low = "LOW";
        public const string Medium = "MEDIUM";
        public const string High = "HIGH";
        public const string Critical = "CRITICAL";
    }

    // ── Organization Statuses ──────────────────────────────────
    public static class OrgStatus
    {
        public const string Active = "ACTIVE";
        public const string Suspended = "SUSPENDED";
        public const string Inactive = "INACTIVE";
    }

    // ── Subscription Statuses ──────────────────────────────────
    public static class SubscriptionStatus
    {
        public const string Active = "ACTIVE";
        public const string Expired = "EXPIRED";
        public const string Cancelled = "CANCELLED";
        public const string Trial = "TRIAL";
        public const string Suspended = "SUSPENDED";

        /// <summary>Returns all valid status values.</summary>
        public static readonly string[] All = { Active, Expired, Cancelled, Trial, Suspended };

        /// <summary>Statuses that represent an active/usable subscription.</summary>
        public static readonly string[] Usable = { Active, Trial };
    }

    // ── Billing Invoice Statuses ────────────────────────────────
    public static class BillingStatus
    {
        public const string Paid = "PAID";
        public const string Pending = "PENDING";
        public const string Waived = "WAIVED";
        public const string Refunded = "REFUNDED";
    }

    // ── Approval Statuses ──────────────────────────────────────
    public static class ApprovalStatus
    {
        public const string Pending = "PENDING";
        public const string Approved = "APPROVED";
        public const string Rejected = "REJECTED";
    }

    // ── Document Categories ────────────────────────────────────
    public static class DocumentCategory
    {
        public const string Drawing = "DRAWING";
        public const string Contract = "CONTRACT";
        public const string Bill = "BILL";
        public const string Invoice = "INVOICE";
        public const string Receipt = "RECEIPT";
        public const string Photo = "PHOTO";
        public const string Report = "REPORT";
        public const string Other = "OTHER";
    }

    // ── Notification Types ─────────────────────────────────────
    public static class NotificationType
    {
        public const string Info = "INFO";
        public const string TaskAssigned = "TASK_ASSIGNED";
        public const string TaskDeadline = "TASK_DEADLINE";
        public const string AttendanceUpdate = "ATTENDANCE_UPDATE";
        public const string PaymentUpdate = "PAYMENT_UPDATE";
        public const string MaterialRequest = "MATERIAL_REQUEST";
        public const string MaterialApproval = "MATERIAL_APPROVAL";
        public const string LowStock = "LOW_STOCK";
        public const string ProjectAssignment = "PROJECT_ASSIGNMENT";
        public const string SiteIssue = "SITE_ISSUE";
        public const string Announcement = "ANNOUNCEMENT";
        public const string AccountUpdate = "ACCOUNT_UPDATE";
        public const string TaskUpdate = "TASK_UPDATE";
    }

    // ── Audit Actions ──────────────────────────────────────────
    public static class AuditAction
    {
        public const string Created = "CREATED";
        public const string Updated = "UPDATED";
        public const string Deleted = "DELETED";
        public const string Login = "LOGIN";
        public const string Logout = "LOGOUT";
        public const string FailedLogin = "FAILED_LOGIN";
        public const string Registered = "REGISTERED";
        public const string PasswordReset = "PASSWORD_RESET";
        public const string StatusChanged = "STATUS_CHANGED";
        public const string Assigned = "ASSIGNED";
        public const string Unassigned = "UNASSIGNED";
        public const string Approved = "APPROVED";
        public const string Rejected = "REJECTED";
        public const string Resolved = "RESOLVED";
        public const string Payment = "PAYMENT";
        public const string StockMovement = "STOCK_MOVEMENT";
        public const string PlanChanged = "PLAN_CHANGED";
        public const string CommentAdded = "COMMENT_ADDED";
        public const string SubscriptionExpired = "SUBSCRIPTION_EXPIRED";
        public const string SubscriptionSuspended = "SUBSCRIPTION_SUSPENDED";
        public const string SubscriptionActivated = "SUBSCRIPTION_ACTIVATED";
        public const string QuotaExceeded = "QUOTA_EXCEEDED";
    }

    // ── Stock Movement Types ───────────────────────────────────
    public static class StockMovementType
    {
        public const string In = "IN";
        public const string Out = "OUT";
    }

    // ── Claims ─────────────────────────────────────────────────
    public static class Claims
    {
        public const string UserId = "UserId";
        public const string OrgId = "OrgId";
        public const string Role = "Role";
        public const string FullName = "FullName";
    }
}
