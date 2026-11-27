namespace ProjectK.Common.Models.MemberModule;

/// <summary>A shape that carries the values of the край's own card fields.</summary>
public interface ICardExtrasModel
{
    IDictionary<string, string> CardExtras { get; set; }
}
