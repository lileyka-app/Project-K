namespace ProjectK.Common.Enums.DuesModule;

/// <summary>
/// When a kurin's вкладка falls due. Stanytsi differ: some pay for the quarter that is starting,
/// others for the one that has just passed. Stored as a number — the values are frozen.
/// </summary>
public enum DuesChargeTiming
{
    /// <summary>
    /// Наперед: a quarter is charged as it begins, so the running one is owed already.
    /// </summary>
    InAdvance = 0,

    /// <summary>
    /// За пройдений квартал: a quarter is charged once it is over, so the running one is not owed yet.
    /// </summary>
    InArrears = 1,
}

/// <summary>The parts of a quarter's вкладка a пільга of the край lowers. Stored as a number.</summary>
[Flags]
public enum DuesParts
{
    None = 0,
    Stanytsia = 1,
    Krai = 2,
    Kurin = 4,
    Group = 8
}

/// <summary>
/// Where the money of a стаття of the вкладка goes. Stored as a number.
/// <para>
/// <see cref="Stanytsia"/> and <see cref="Krai"/> are collected for someone else and forwarded, each
/// with its own transfer; <see cref="Kurin"/> stays in the kurin's box. A край fee set before
/// <see cref="Krai"/> existed was a станиця стаття and stays one until the kurin moves it.
/// </para>
/// </summary>
public enum DuesRecipient
{
    Stanytsia = 0,
    Kurin = 1,
    Krai = 2
}

/// <summary>
/// Where the person stands towards a box. The registers list accounts in this order, so it is the
/// order on the screen too.
/// </summary>
public enum DuesAccountStanding
{
    /// <summary>A youth of this гурток today.</summary>
    Current,

    /// <summary>Moved to another гурток of the kurin, with quarters still owed here.</summary>
    Moved,

    /// <summary>Left the kurin, with quarters still owed here.</summary>
    Left
}
