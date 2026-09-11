using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface ISubscriptionRepository
{
    // ── Plans ──────────────────────────────────────────────
    Task<SubscriptionPlan?> GetPlanByIdAsync(int id);
    Task<SubscriptionPlan?> GetPlanByNameAsync(string name);
    Task<IEnumerable<SubscriptionPlan>> GetAllPlansAsync(bool includeInactive = false);
    Task<int> CreatePlanAsync(SubscriptionPlan plan);
    Task<bool> UpdatePlanAsync(SubscriptionPlan plan);
    Task<int> CountSubscriptionsByPlanIdAsync(int planId, bool activeOnly = false);
    Task<int> CountScheduledDowngradesByPlanIdAsync(int planId);
    Task<int> CountInvoicesByPlanIdAsync(int planId);
    Task<bool> DeletePlanAsync(int id);

    // ── Platform Features ──────────────────────────────────
    Task<IEnumerable<SubscriptionFeature>> GetAllFeaturesAsync(bool includeInactive = false);
    Task<SubscriptionFeature?> GetFeatureByIdAsync(int id);
    Task<SubscriptionFeature?> GetFeatureByKeyAsync(string key);
    Task<int> CreateFeatureAsync(SubscriptionFeature feature);
    Task<bool> UpdateFeatureAsync(SubscriptionFeature feature);
    Task<bool> DeleteFeatureAsync(int id);
    Task<int> CountPlansUsingFeatureKeyAsync(string key);

    // ── Subscriptions ──────────────────────────────────────
    Task<Subscription?> GetByOrgIdAsync(int orgId);                         // Most recent subscription for org
    Task<Subscription?> GetActiveByOrgIdAsync(int orgId);                   // Only ACTIVE or TRIAL
    Task<IEnumerable<Subscription>> GetSubscriptionHistoryByOrgIdAsync(int orgId);
    Task<IEnumerable<Subscription>> GetAllSubscriptionsAsync();             // Super Admin: basic list
    Task<IEnumerable<SubscriptionDetailDto>> GetAllSubscriptionsWithDetailsAsync(string? search, string? statusFilter);
    Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync();
    Task<int> CreateSubscriptionAsync(Subscription subscription);
    Task<bool> UpdateSubscriptionStatusAsync(int id, string status);
    Task<bool> HasOrgEverUsedTrialAsync(int orgId);
    Task<bool> ScheduleDowngradeAsync(int subscriptionId, int targetPlanId, DateTime scheduledAt);
    Task<bool> CancelScheduledDowngradeAsync(int subscriptionId);
    Task<int> ExpireOverdueSubscriptionsAsync();                             // Bulk expiry & downgrade rollover for background service

    // ── Billing Invoices ───────────────────────────────────
    Task<int> CreateBillingInvoiceAsync(BillingInvoice invoice);
    Task<IEnumerable<BillingInvoice>> GetBillingHistoryByOrgAsync(int orgId);
    Task<IEnumerable<BillingInvoice>> GetAllBillingHistoryAsync(int? orgId = null);

    // ── Usage Queries ──────────────────────────────────────
    Task<int> GetProjectCountByOrgAsync(int orgId);
    Task<int> GetActiveUserCountByOrgAsync(int orgId);                      // Non-admin active users
    Task<long> GetTotalStorageBytesByOrgAsync(int orgId);

    // ── Concurrency-Safe Storage Reservations ───────────────
    Task<(bool Allowed, Guid? ReservationId, long CurrentBytes, long MaxBytes, string Message)> EnforceAndReserveStorageQuotaAsync(int orgId, long additionalBytes, TimeSpan? duration = null);
    Task ReleaseStorageReservationAsync(Guid reservationId);
    Task PurgeExpiredReservationsAsync(int? orgId = null);

    // ── Razorpay Integration Mappings ──────────────────────
    Task<bool> UpdatePlanRazorpayIdsAsync(int planId, string? monthlyPlanId, string? yearlyPlanId);
    Task<bool> UpdateSubscriptionRazorpayDetailsAsync(int subscriptionId, string razorpaySubscriptionId, string? customerId, string? billingCycle, DateTime? nextBillingDate);
    Task<Subscription?> GetSubscriptionByRazorpayIdAsync(string razorpaySubscriptionId);

    // ── Razorpay Payment Transactions ──────────────────────
    Task<int> CreateSubscriptionPaymentAsync(SubscriptionPayment payment);
    Task<bool> UpdateSubscriptionPaymentStatusAsync(int id, string status, string? paymentId, string? method, string? failureReason, DateTime? paidAt);
    Task<SubscriptionPayment?> GetSubscriptionPaymentByIdAsync(int id);
    Task<SubscriptionPayment?> GetSubscriptionPaymentByRazorpayPaymentIdAsync(string razorpayPaymentId);
    Task<SubscriptionPayment?> GetSubscriptionPaymentByRazorpayOrderIdAsync(string razorpayOrderId);
    Task<IEnumerable<SubscriptionPayment>> GetSubscriptionPaymentsByOrgAsync(int orgId);
    Task<IEnumerable<SubscriptionPayment>> GetAllSubscriptionPaymentsAsync();

    // ── Razorpay Webhook Idempotency Ledger ────────────────
    Task<RazorpayWebhookEvent?> GetWebhookEventByEventIdAsync(string eventId);
    Task<int> CreateWebhookEventAsync(RazorpayWebhookEvent webhookEvent);
    Task<bool> UpdateWebhookEventStatusAsync(string eventId, string status, string? errorMessage);
}

