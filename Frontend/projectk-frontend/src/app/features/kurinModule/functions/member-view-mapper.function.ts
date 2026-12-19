import { MemberDto } from '../models/member.dto';
import { PlastLevel } from '../models/enums/plast-level.enum';
import { PlastLevelHistoryDto } from '../models/plast-level-history.dto';
import { parseDateOnlyString } from './to-date-only-string.function';

export const PLAST_LEVEL_DISPLAY_MAP: Record<PlastLevel, string> = {
  [PlastLevel.Entry]: 'пл. неім.',
  [PlastLevel.Prykhylnyk]: 'пл. прих.',
  [PlastLevel.Uchasnyk]: 'пл. уч.',
  [PlastLevel.Rozviduvach]: 'пл. розв.',
  [PlastLevel.Skob]: 'пл. скоб',
  [PlastLevel.HetmanskiySkob]: 'пл. гетьм. скоб',
  [PlastLevel.Starshoplastun]: 'ст. пл.',
  [PlastLevel.Senior]: 'пл. сен.',
  [PlastLevel.SeniorPratsi]: 'пл. сен. пр.',
  [PlastLevel.SeniorDovirja]: 'пл. сен. дов.',
  [PlastLevel.SeniorKerivnytstva]: 'пл. сен. кер.'
};

/** The скоб as a пластунка's short names read it: «вірл.», «гетьм. вірл.». */
const FEMININE_SKOB: Record<PlastLevel.Skob | PlastLevel.HetmanskiySkob, string> = {
  [PlastLevel.Skob]: 'вірл.',
  [PlastLevel.HetmanskiySkob]: 'гетьм. вірл.'
};

const STARSHOPLASTUN_SUFFIX_BY_LEVEL: Record<PlastLevel.Skob | PlastLevel.HetmanskiySkob, string> = {
  [PlastLevel.Skob]: 'скоб',
  [PlastLevel.HetmanskiySkob]: 'гетьм. скоб'
};

/**
 * One person's ступінь before their name: a пластунка's скоб is «пл. вірл.», «пл. гетьм. вірл.»; every
 * other short name reads the same for both.
 */
export function plastLevelDisplayName(level: PlastLevel, female = false): string {
  if (female && (level === PlastLevel.Skob || level === PlastLevel.HetmanskiySkob)) {
    return `пл. ${FEMININE_SKOB[level]}`;
  }

  return PLAST_LEVEL_DISPLAY_MAP[level];
}

function toPlastLevel(value: string | null | undefined): PlastLevel | null {
  if (!value) {
    return null;
  }

  return (Object.values(PlastLevel) as string[]).includes(value) ? (value as PlastLevel) : null;
}

function resolveStarshoplastunSuffix(histories: PlastLevelHistoryDto[] | null | undefined, female: boolean): string | null {
  const suffixes = female ? FEMININE_SKOB : STARSHOPLASTUN_SUFFIX_BY_LEVEL;
  if (!histories?.length) {
    return null;
  }

  const hasHetmanskiySkob = histories.some(history => history.plastLevel === PlastLevel.HetmanskiySkob);
  if (hasHetmanskiySkob) {
    return suffixes[PlastLevel.HetmanskiySkob];
  }

  const hasSkob = histories.some(history => history.plastLevel === PlastLevel.Skob);
  if (hasSkob) {
    return suffixes[PlastLevel.Skob];
  }

  return null;
}

/** The person's newest ступінь in their own form: `isPlastunka` makes a скоб «вірл.». */
export function localizeLatestPlastLevel(member: Pick<MemberDto, 'latestPlastLevel' | 'plastLevelHistories' | 'isPlastunka'>): string | null {
  const latestPlastLevel = toPlastLevel(member.latestPlastLevel);
  if (!latestPlastLevel) {
    return null;
  }

  if (latestPlastLevel === PlastLevel.Starshoplastun) {
    const suffix = resolveStarshoplastunSuffix(member.plastLevelHistories, !!member.isPlastunka);
    if (suffix) {
      return `${PLAST_LEVEL_DISPLAY_MAP[latestPlastLevel]} ${suffix}`;
    }
  }

  return plastLevelDisplayName(latestPlastLevel, !!member.isPlastunka) || null;
}

export function mapMemberForView(member: MemberDto): MemberDto {
  const latestPlastLevelDisplay = localizeLatestPlastLevel(member);
  const normalizedMember = {
    ...member,
    dateOfBirth: parseDateOnlyString(member.dateOfBirth),
    plastLevelHistories: (member.plastLevelHistories ?? []).map(history => ({
      ...history,
      dateAchieved: parseDateOnlyString(history.dateAchieved)
    }))
  };

  if (!latestPlastLevelDisplay) {
    return normalizedMember;
  }

  return {
    ...normalizedMember,
    latestPlastLevelDisplay
  };
}
