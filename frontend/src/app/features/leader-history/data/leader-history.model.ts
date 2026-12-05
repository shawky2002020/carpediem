export interface LeaderHistoryEntry {
  assignmentId: string;
  eventId: string;
  eventTitle: string;
  staffingCycleNumber: number;
  effectiveEventDate: string;
  isCurrentCycle: boolean;
  assignmentStatus: string;
  assignedAt: string;
  cancelledAt: string | null;
  attendanceOutcome: 'Attended' | 'NoShow' | null;
  selfCancelled: boolean;
}

export interface LeaderHistory {
  userId: string;
  userName: string;
  eventsAttended: number;
  noShows: number;
  selfCancellations: number;
  events: LeaderHistoryEntry[];
  profile?: LeaderProfileDetails | null;
  activity?: LeaderActivityMetrics | null;
  ratings?: ReceivedLeaderRating[] | null;
  reviewedIncidents?: ReviewedLeaderIncident[] | null;
}

interface LeaderProfileDetails {
  fullName: string | null;
  phone: string | null;
  email: string | null;
  roles: string[];
  joinedAt: string | null;
  location: string | null;
  skills: string | null;
  languages: string | null;
  school: string | null;
  schoolNotApplicable: boolean;
  university: string | null;
  universityNotApplicable: boolean;
  hasPhoto: boolean;
}

interface LeaderActivityMetrics {
  announcements: number; invitations: number; timesAvailable: number; timesSelected: number;
  confirmedPlacements: number; lastEventDate: string | null; attendanceRate: number | null; commitmentRate: number | null;
}

interface ReceivedLeaderRating {
  id: string; eventId: string; eventTitle: string; rating: number; sharedComment: string | null; submittedAt: string;
}

interface ReviewedLeaderIncident {
  id: string; eventId: string; eventTitle: string; title: string; description: string; occurredAt: string; reviewedAt: string;
}
