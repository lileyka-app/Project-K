import { KurinBranch } from '../models/enums/kurin-branch.enum';
import { signedInRoleTag } from './account-role-tag.function';

describe('signedInRoleTag', () => {
  const plain = { isAdmin: () => false, canManageWholeKurin: () => false, canLeadGroups: () => false };

  it('calls a member with no office what the membership calls them in the kurin', () => {
    expect(signedInRoleTag(plain, [], KurinBranch.UPYu).label).toBe('Учасник');
    expect(signedInRoleTag(plain, [], KurinBranch.USP).label).toBe('Член куреня');
    expect(signedInRoleTag(plain, [], KurinBranch.UPS).label).toBe('Член куреня');
    expect(signedInRoleTag(plain, []).label).toBe('Учасник');
  });

  it('calls a пластунка with no office «Учасниця», «Членкиня куреня»', () => {
    expect(signedInRoleTag(plain, [], KurinBranch.UPYu, true).label).toBe('Учасниця');
    expect(signedInRoleTag(plain, [], KurinBranch.USP, true).label).toBe('Членкиня куреня');
  });

  it('names the office of a пластунка in the feminine form', () => {
    expect(signedInRoleTag(plain, ['KV.Vykhovnyk'], KurinBranch.UPYu, true).label).toBe('Впорядниця');
    expect(signedInRoleTag(plain, ['KV.Vykhovnyk'], KurinBranch.UPYu).label).toBe('Впорядник');
  });

  it('keeps the tier above the member word in a senior kurin', () => {
    expect(signedInRoleTag({ ...plain, canManageWholeKurin: () => true }, [], KurinBranch.USP).label).toBe('Провід куреня');
  });
});
