import { MemberDto } from '../models/member.dto';
import { PlastLevel } from '../models/enums/plast-level.enum';
import { localizeLatestPlastLevel, mapMemberForView } from './member-view-mapper.function';

function createMember(partial: Partial<MemberDto>): MemberDto {
  return {
    memberKey: 'm1',
    groupKey: 'g1',
    kurinKey: 'k1',
    firstName: 'Test',
    middleName: 'T',
    lastName: 'User',
    email: 'test@example.com',
    phoneNumber: '123',
    dateOfBirth: null,
    plastLevelHistories: [],
    leadershipHistories: [],
    profilePhotoUrl: null,
    ...partial
  };
}

describe('memberViewMapper', () => {
  it('localizeLatestPlastLevel should localize regular level', () => {
    const member = createMember({ latestPlastLevel: PlastLevel.Uchasnyk });

    const result = localizeLatestPlastLevel(member);

    expect(result).toBe('пл. уч.');
  });

  it('localizeLatestPlastLevel should return st. pl. skob for Starshoplastun with Skob history', () => {
    const member = createMember({
      latestPlastLevel: PlastLevel.Starshoplastun,
      plastLevelHistories: [
        { plastLevel: PlastLevel.Entry },
        { plastLevel: PlastLevel.Skob }
      ]
    });

    const result = localizeLatestPlastLevel(member);

    expect(result).toBe('ст. пл. скоб');
  });

  it('localizeLatestPlastLevel should prioritize HetmanskiySkob suffix', () => {
    const member = createMember({
      latestPlastLevel: PlastLevel.Starshoplastun,
      plastLevelHistories: [
        { plastLevel: PlastLevel.Skob },
        { plastLevel: PlastLevel.HetmanskiySkob }
      ]
    });

    const result = localizeLatestPlastLevel(member);

    expect(result).toBe('ст. пл. гетьм. скоб');
  });

  it('localizeLatestPlastLevel names the скоб of a пластунка «вірл.»', () => {
    expect(localizeLatestPlastLevel(createMember({ latestPlastLevel: PlastLevel.Skob, isPlastunka: true }))).toBe('пл. вірл.');
    expect(localizeLatestPlastLevel(createMember({ latestPlastLevel: PlastLevel.HetmanskiySkob, isPlastunka: true }))).toBe('пл. гетьм. вірл.');
    expect(localizeLatestPlastLevel(createMember({
      latestPlastLevel: PlastLevel.Starshoplastun,
      isPlastunka: true,
      plastLevelHistories: [{ plastLevel: PlastLevel.Skob }]
    }))).toBe('ст. пл. вірл.');
    expect(localizeLatestPlastLevel(createMember({ latestPlastLevel: PlastLevel.Uchasnyk, isPlastunka: true }))).toBe('пл. уч.');
    expect(localizeLatestPlastLevel(createMember({ latestPlastLevel: PlastLevel.Skob }))).toBe('пл. скоб');
  });

  it('mapMemberForView should inject latestPlastLevelDisplay', () => {
    const member = createMember({ latestPlastLevel: PlastLevel.SeniorDovirja });

    const result = mapMemberForView(member);

    expect(result.latestPlastLevelDisplay).toBe('пл. сен. дов.');
    expect(result.latestPlastLevel).toBe(PlastLevel.SeniorDovirja);
  });
});