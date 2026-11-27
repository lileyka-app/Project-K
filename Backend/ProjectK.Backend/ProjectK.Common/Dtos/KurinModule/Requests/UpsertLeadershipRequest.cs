namespace ProjectK.Common.Dtos.KurinModule.Requests;

public class UpsertLeadershipRequest
{
    public string? Type { get; set; }
    public Guid? EntityKey { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public IEnumerable<OfficeMemberDto> LeadershipHistories { get; set; } = [];
}
