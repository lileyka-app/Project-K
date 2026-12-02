import { actInKurin, leadershipRoleDisplayName, rememberKurinRoleNames } from './leadership-role-display.function';

describe('leadershipRoleDisplayName', () => {
  afterEach(() => actInKurin(null));

  it('names a пластунка\'s office in the feminine form, but keeps the kurin\'s own name for everyone', () => {
    rememberKurinRoleNames('orden', { Pysar: 'Скриптор' });

    expect(leadershipRoleDisplayName('Vykhovnyk', 'orden', true)).toBe('Впорядниця');
    expect(leadershipRoleDisplayName('Kurinnuy', 'orden', true)).toBe('Курінна');
    expect(leadershipRoleDisplayName('Vykhovnyk', 'orden')).toBe('Впорядник');
    expect(leadershipRoleDisplayName('Pysar', 'orden', true)).toBe('Скриптор');
  });

  it('says the current kurin\'s own name, and the usual one elsewhere', () => {
    rememberKurinRoleNames('orden', { Pysar: 'Скриптор' });
    rememberKurinRoleNames('youth', {});

    actInKurin('orden');
    expect(leadershipRoleDisplayName('Pysar')).toBe('Скриптор');
    expect(leadershipRoleDisplayName('Skarbnyk')).toBe('Скарбник');

    actInKurin('youth');
    expect(leadershipRoleDisplayName('Pysar')).toBe('Писар');
    expect(leadershipRoleDisplayName('Pysar', 'orden')).toBe('Скриптор');
  });

  it('keeps the current kurin\'s names when another kurin\'s are saved', () => {
    rememberKurinRoleNames('orden', { Pysar: 'Скриптор' });
    actInKurin('orden');

    rememberKurinRoleNames('chorty', { Pysar: 'Літописець' });

    expect(leadershipRoleDisplayName('Pysar')).toBe('Скриптор');
  });
});
