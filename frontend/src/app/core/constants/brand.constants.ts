// src/app/core/constants/brand.constants.ts

/**
 * ============================================================================
 * SiteSync — Single Source of Truth Brand Configuration
 * ============================================================================
 * Centralized brand tokens, legal identifiers, metadata, and product naming.
 * Modifying values here safely propagates across the entire platform.
 * ============================================================================
 */

export interface BrandConfiguration {
  /** Primary public brand name */
  readonly name: string;
  /** Legal entity name */
  readonly legalName: string;
  /** Formal product category tagline */
  readonly tagline: string;
  /** Short punchy descriptor */
  readonly descriptor: string;
  /** Comprehensive product overview */
  readonly description: string;
  /** Official support channel */
  readonly supportEmail: string;
  /** Public domain name */
  readonly domain: string;
  /** Standard copyright statement */
  readonly copyright: string;
  /** Short name for badges and pills */
  readonly shortName: string;
  /** Brand name for document/CAD vault */
  readonly vaultName: string;
  /** Standard prefix for exported files (CSV/PDF) */
  readonly reportsPrefix: string;
  /** Default evaluation trial period in days */
  readonly defaultTrialDays: number;
  /** Brand identity version */
  readonly version: string;
}

export const BRAND_CONFIG: BrandConfiguration = {
  name: 'SiteSync',
  legalName: 'SiteSync Technologies Inc.',
  tagline: 'Civil & Construction Operations Platform',
  descriptor: 'Construction & Operations Management',
  description:
    'SiteSync is the modern enterprise operations and construction management platform for civil contractors, project tracking, workforce scheduling, materials, and jobsite intelligence.',
  supportEmail: 'support@sitesync.com',
  domain: 'sitesync.com',
  copyright: `© ${new Date().getFullYear()} SiteSync Technologies Inc. All rights reserved.`,
  shortName: 'SiteSync',
  vaultName: 'SiteSync Vault',
  reportsPrefix: 'SiteSync',
  defaultTrialDays: 14,
  version: '2.0.0',
} as const;
