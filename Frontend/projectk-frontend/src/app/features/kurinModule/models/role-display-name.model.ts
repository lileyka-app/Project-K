import { LeadershipRole } from "./enums/leadership-role.enum"

export const ROLE_DISPLAY_NAMES: Record<LeadershipRole, string> = {
    [LeadershipRole.Kurinnuy]:   'Курінний',
    [LeadershipRole.Hurtkoviy]:  'Гуртковий',
    [LeadershipRole.Suddya]:     'Суддя',
    [LeadershipRole.Pysar]:      'Писар',
    [LeadershipRole.Skarbnyk]:   'Скарбник',
    [LeadershipRole.Horunjiy]:   'Хорунжий',
    [LeadershipRole.Gospodar]:   'Господар',
    [LeadershipRole.Hronikar]:   'Хронікар',
    [LeadershipRole.Instruktor]: 'Інструктор',
    [LeadershipRole.Zvyazkovyi]: 'Зв\'язковий',
    [LeadershipRole.Vykhovnyk]: 'Впорядник',
    [LeadershipRole.OtherKurin]: 'Інша курінна роль',
    [LeadershipRole.OtherGroup]: 'Інша гурткова роль',
};

/** The same roles held by a пластунка. A kurin's own name for a role stays one for everyone. */
export const FEMININE_ROLE_DISPLAY_NAMES: Record<LeadershipRole, string> = {
    [LeadershipRole.Kurinnuy]:   'Курінна',
    [LeadershipRole.Hurtkoviy]:  'Гурткова',
    [LeadershipRole.Suddya]:     'Суддя',
    [LeadershipRole.Pysar]:      'Писарка',
    [LeadershipRole.Skarbnyk]:   'Скарбникарка',
    [LeadershipRole.Horunjiy]:   'Хорунжа',
    [LeadershipRole.Gospodar]:   'Господарниця',
    [LeadershipRole.Hronikar]:   'Хронікарка',
    [LeadershipRole.Instruktor]: 'Інструкторка',
    [LeadershipRole.Zvyazkovyi]: 'Зв\'язкова',
    [LeadershipRole.Vykhovnyk]: 'Впорядниця',
    [LeadershipRole.OtherKurin]: 'Інша курінна роль',
    [LeadershipRole.OtherGroup]: 'Інша гурткова роль',
};