using System.ComponentModel.DataAnnotations;

namespace ProjectK.Common.Dtos.MemberModule;

public sealed class VerifyMemberProfileRequest
{
    [MaxLength(1000)]
    public string? Note { get; set; }
}
