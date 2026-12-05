export interface RescheduleEventRequest {
  newStartDateTime: string;
  newEndDateTime: string;
  justification: string;
  location?: string;
  pickupDetails?: string;
}

export interface RescheduleEventResponse {
  eventId: string;
  title: string;
  status: string;
  startDateTime: string;
  endDateTime: string;
  location: string;
  notes: string | null;
  activeStaffingCycleId: string;
  cycleNumber: number;
  version: string;
  rescheduledAt: string;
  notificationsDispatched: number;
  pickupDetails?: string | null;
  rosterPreserved?: boolean;
}
