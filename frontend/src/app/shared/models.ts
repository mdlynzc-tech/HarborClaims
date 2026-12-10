export type Role = 'Claimant' | 'ClaimsOfficer' | 'Manager';
export type Status = 'Submitted' | 'UnderReview' | 'InformationRequested' | 'UnderAssessment' | 'Approved' | 'Rejected' | 'Settled';
export const STATUSES: Status[] = ['Submitted', 'UnderReview', 'InformationRequested', 'UnderAssessment', 'Approved', 'Rejected', 'Settled'];
export interface User { id: string; name: string; email: string; role: Role; }
export interface LoginResponse { accessToken: string; expiresAt: string; user: User; }
export interface Page<T> { items: T[]; total: number; pageNumber: number; pageSize: number; }
export interface ClaimSummary { id: string; claimReference: string; claimType: 'Motor' | 'Property'; marketCode: string; currencyCode: string; estimatedClaimAmount: number; status: Status; createdAt: string; assignedOfficerName: string | null; }
export interface InfoRequest { id: string; requestDescription: string; response: string | null; requestedAt: string; respondedAt: string | null; }
export interface Assessment { id: string; estimatedLiability: number; recommendedSettlement: number; assessmentNotes: string; assessedAt: string; assessedBy: string; }
export interface ClaimDetail extends ClaimSummary {
  claimantId: string; claimantName: string; policyReference: string; incidentDate: string; incidentLocation: string; incidentDescription: string; assignedOfficerId: string | null; updatedAt: string;
  statusHistory: { id: string; previousStatus: Status | null; newStatus: Status; reason: string; changedAt: string; changedBy: string; }[];
  informationRequests: InfoRequest[]; assessments: Assessment[];
  decision: { decision: 'Approved' | 'Rejected'; decisionReason: string; approvedAmount: number; decidedAt: string; decidedBy: string; } | null;
  settlement: { amount: number; settlementReference: string; settledAt: string; } | null;
  processedEvents: { eventType: string; message: string; processedAt: string; }[];
}
export interface Overview { totalClaims: number; claimsByStatus: Record<Status, number>; unassignedClaims: number; }
export interface Workload { officerId: string; officerName: string; assignedClaims: number; outstandingClaims: number; completedClaims: number; awaitingOfficerAction: number; awaitingClaimant: number; awaitingSettlement: number; }
export interface Liability { currencyCode: string; estimatedOutstandingExposure: number; approvedUnpaidLiability: number; }
export interface Performance { decidedClaims: number; averageProcessingHours: number | null; officers: { officerName: string; processedClaims: number; averageProcessingHours: number | null; }[]; outstandingByStatus: Record<string, number>; definition: string; }
export interface Audit { id: string; actorName: string | null; action: string; entityType: string; entityId: string; details: string; timestamp: string; }
export const label = (value: string): string => value.replace(/([a-z])([A-Z])/g, '$1 $2');
export const homeFor = (role: Role): string => role === 'Claimant' ? '/claimant' : role === 'ClaimsOfficer' ? '/officer' : '/manager';
export function friendlyError(error: unknown): string {
  const e = error as { status?: number; error?: { detail?: string; title?: string; errors?: Record<string, string[]> }; message?: string };
  if (e.status === 0) return 'The local API is unavailable. Check that the backend is running on port 5099.';
  if (e.error?.errors) return Object.values(e.error.errors).flat().join(' ');
  return e.error?.detail || e.error?.title || 'The operation could not be completed. Please try again.';
}
