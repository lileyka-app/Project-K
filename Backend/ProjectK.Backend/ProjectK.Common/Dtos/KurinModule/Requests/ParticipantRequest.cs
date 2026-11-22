namespace ProjectK.Common.Dtos.KurinModule.Requests;

public class ParticipantRequest
{
    public Guid MemberKey { get; set; }
    public string FullName { get; set; }
    public double RoleWeight { get; set; }
    public List<DateRangeDto> BusyRanges { get; set; } = [];
}
