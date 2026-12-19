import { ScoreAlgorithm, ScoreSource } from '../../scoreModule/models/score.enums';
import { KurinBranch } from '../../kurinModule/models/enums/kurin-branch.enum';
import { AgendaItemStatus, AgendaRsvpStatus } from '../../kurinModule/models/agenda';

/** The kurin a row belongs to; named on screen only when the person stands in more than one. */
export interface MyKurinRefDto {
  kurinKey: string;
  /** Null for a підготовчий курінь. */
  kurinNumber: number | null;
  namedAfter: string | null;
  isCurrent: boolean;
}

export interface MyEventDto {
  agendaItemKey: string;
  kurin: MyKurinRefDto;
  title: string;
  startUtc: string;
  endUtc: string | null;
  isAllDay: boolean;
  isRecurring: boolean;
  location: string | null;
  categoryName: string | null;
  categoryColorHex: string | null;
  categoryIcon: string | null;
  rsvpRequired: boolean;
  myResponse: AgendaRsvpStatus | null;
}

export interface MyTaskDto {
  agendaItemKey: string;
  kurin: MyKurinRefDto;
  title: string;
  status: AgendaItemStatus;
  startUtc: string | null;
  endUtc: string | null;
  canChangeStatus: boolean;
}

export type MyProbeStatus = 'NotStarted' | 'InProgress' | 'Completed' | 'Verified';
export type MyBadgeStatus = 'Draft' | 'Submitted' | 'Confirmed' | 'Rejected';

export interface MyProbePointDto {
  pointId: string;
  sectionCode: string;
  title: string;
}

export interface MyProbeDto {
  probeId: string;
  title: string;
  status: MyProbeStatus;
  signedPoints: number;
  totalPoints: number;
  /** The next few points still to be signed, in the order of the проба. */
  nextPoints: MyProbePointDto[];
}

export interface MyBadgeDto {
  badgeId: string;
  title: string;
  imagePath: string | null;
  status: MyBadgeStatus;
  submittedAtUtc: string | null;
  reviewedAtUtc: string | null;
}

export interface MyBadgesDto {
  onReview: MyBadgeDto[];
  inWork: MyBadgeDto[];
  confirmed: MyBadgeDto[];
  confirmedCount: number;
}

/** Empty, with the flag off, for anyone whose own branch is not УПЮ. */
export interface MyGrowthDto {
  memberKey: string;
  hasYouthProgram: boolean;
  /** The person's улад across the kurins they stand in, from their confirmed ступені. */
  ulad?: KurinBranch;
  /** Whether the person is 18 or older; false without a date of birth. */
  isAdult?: boolean;
  /** The проба in hand or the next to start; null once every проба is verified. */
  probe: MyProbeDto | null;
  badges: MyBadgesDto;
}

export interface MyDuesDto {
  kurin: MyKurinRefDto;
  groupName: string | null;
  /** ISO 4217 code of what the amounts are counted in: the край's currency. */
  currency: string;
  /** How the край writes numbers, such as uk-UA. */
  numberLocale: string;
  quarterYear: number;
  quarterNumber: number;
  /** Negative is debt, positive a surplus. */
  balance: number;
  quarterRate: number | null;
  isConcession: boolean;
  /** The край's пільги the person holds this quarter. */
  concessionNames: string[];
}

export interface MyScoreDto {
  kurin: MyKurinRefDto;
  groupKey: string;
  groupName: string;
  periodLabel: string;
  total: number;
  bySource: Partial<Record<ScoreSource, number>>;
  groupPlace: number;
  groupCount: number;
  groupScore: number;
  algorithm: ScoreAlgorithm;
}

export type MyDutyKind = 'BadgesToReview' | 'TransfersToConfirm' | 'EntriesToVerify' | 'EventWithoutAttendance' | 'LevelsToConfirm';

export interface MyDutyDto {
  kind: MyDutyKind;
  kurin: MyKurinRefDto;
  count: number;
  groupKey: string | null;
  groupName: string | null;
  agendaItemKey: string | null;
  occurrenceStartUtc: string | null;
  /** An event's title; for waiting ступені, the person's name. */
  title: string | null;
  /** For waiting ступені: whose card they are on. */
  memberKey?: string | null;
  /** For an event: whether the viewer may say it did not take place. */
  canSayNotHeld?: boolean;
  /** Which duty this is, the same on every read: what hiding it names. Empty from a server that cannot hide. */
  key: string;
  /** How big it is now; hidden, it comes back when this grows. */
  fingerprint: string;
}

/** «Справи»: what waits, less what the person hid, and how many they hid. */
export interface MyDutiesDto {
  items: MyDutyDto[];
  hiddenCount: number;
}

/** The «Я» page in one read; a part the server could not read is null. */
export interface MyDashboardDto {
  events: MyEventDto[] | null;
  tasks: MyTaskDto[] | null;
  groups: MyGroupDto[] | null;
  growth: MyGrowthDto | null;
  dues: MyDuesDto[] | null;
  score: MyScoreDto[] | null;
  duties: MyDutiesDto | null;
}

/** A гурток the person is in as a youth, or leads. */
export interface MyGroupDto {
  groupKey: string;
  kurin: MyKurinRefDto;
  name: string;
  silhouetteUrl: string | null;
  isOwn: boolean;
  isLed: boolean;
}
