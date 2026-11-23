using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

/// <summary>
/// Sets the kurin's статті of the вкладка from a quarter on, for every гурток of the kurin. A rate
/// already set from that quarter is replaced. In a senior kurin every quarter from it that is not
/// paid in full is priced again: the rate may change whose tag counts.
/// </summary>
public sealed record SetKurinDuesRateCommand(Guid KurinKey, SetKurinDuesRateRequest Request) : IRequest<ServiceResult<Unit>>;

internal sealed class SetKurinDuesRateCommandValidator : AbstractValidator<SetKurinDuesRateCommand>
{
    public SetKurinDuesRateCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request.FromQuarter.Number).InclusiveBetween(1, 4);
        RuleFor(c => c.Request.FromQuarter.Year).InclusiveBetween(2000, 2100);

        When(c => c.Request.Articles is not null, () =>
        {
            RuleForEach(c => c.Request.Articles!).NotNull();
            RuleFor(c => c.Request.Articles!)
                .NotEmpty().WithMessage("A rate needs at least one стаття.")
                .Must(a => a.Count <= KurinDuesArticleRules.MaxCount)
                .WithMessage($"No more than {KurinDuesArticleRules.MaxCount} статей.")
                .Must(a => a.Select(x => x?.Name?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == a.Count)
                .WithMessage("Two статті cannot have the same name.");
            RuleForEach(c => c.Request.Articles!).ChildRules(article =>
            {
                article.RuleFor(a => a.Name).NotEmpty().Must(n => n?.Trim().Length > 0)
                    .MaximumLength(KurinDuesArticleRules.MaxNameLength);
                article.RuleFor(a => a.Recipient).IsInEnum();
                article.RuleFor(a => a.Amount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, ignoreTrailingZeros: true);
                article.RuleFor(a => a.ReducedAmount!.Value).GreaterThanOrEqualTo(0)
                    .PrecisionScale(18, 2, ignoreTrailingZeros: true)
                    .When(a => a.ReducedAmount.HasValue);
                article.RuleFor(a => a.ReducedAmount!.Value).LessThanOrEqualTo(a => a.Amount)
                    .When(a => a.ReducedAmount.HasValue)
                    .WithMessage("The пільгова amount cannot be above the full one.");
            });
        });

        When(c => c.Request.Articles is null, () =>
        {
            RuleFor(c => c.Request.StanytsiaFull).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, ignoreTrailingZeros: true);
            RuleFor(c => c.Request.StanytsiaReduced).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, ignoreTrailingZeros: true);
            RuleFor(c => c.Request.StanytsiaReduced).LessThanOrEqualTo(c => c.Request.StanytsiaFull)
                .WithMessage("The пільгова rate cannot be above the full one.");
            RuleFor(c => c.Request.KurinShare).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, ignoreTrailingZeros: true);
        });
    }
}

internal sealed class SetKurinDuesRateCommandHandler : IRequestHandler<SetKurinDuesRateCommand, ServiceResult<Unit>>
{
    private readonly ICurrentUserContext _currentUser;
    private readonly IKraiModule _profiles;
    private readonly IDuesKurinShapeService _shape;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDuesAccrualService _accrual;
    private readonly DuesKraiService _krai;

    public SetKurinDuesRateCommandHandler(
        ICurrentUserContext currentUser,
        IKraiModule profiles,
        IDuesKurinShapeService shape,
        IUnitOfWork unitOfWork,
        IDuesAccrualService accrual, DuesKraiService krai)
    {
        _accrual = accrual;
        _currentUser = currentUser;
        _profiles = profiles;
        _shape = shape;
        _unitOfWork = unitOfWork;
        _krai = krai;
    }

    public async Task<ServiceResult<Unit>> Handle(SetKurinDuesRateCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != request.KurinKey)
        {
            return DuesErrors.Refused<Unit>();
        }

        var tagKey = request.Request.TagKey;
        if (tagKey is { } tag)
        {
            // Tags stand in for гуртки only where there are none.
            if (!await _shape.IsSeniorAsync(request.KurinKey, cancellationToken))
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, DuesErrors.TagRatesOff, "Rates by tag are for kurins without гуртки.");
            }

            if (!await _shape.TagsOnAsync(request.KurinKey, cancellationToken))
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, DuesErrors.TagsOff, "The kurin has its tags off.");
            }

            if (!(await _unitOfWork.KurinTags.GetForKurinAsync(request.KurinKey, cancellationToken)).Any(t => t.KurinTagKey == tag))
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, DuesErrors.TagNotFound, "The kurin has no such tag.");
            }
        }

        var from = new DuesQuarterModel(request.Request.FromQuarter.Year, request.Request.FromQuarter.Number).Index;
        var rates = (await _unitOfWork.KurinDuesRates.GetForKurinAsync(request.KurinKey, cancellationToken))
            .Where(r => r.TagKey == tagKey)
            .ToList();
        var existing = rates.FirstOrDefault(r => r.FromQuarter == from);
        var krai = await _krai.ForKurinAsync(request.KurinKey, cancellationToken);

        IReadOnlyList<KurinDuesArticle> articles;
        if (request.Request.Articles is { } sent)
        {
            articles = sent.Select(a => new KurinDuesArticle
            {
                Name = a.Name.Trim(),
                Recipient = a.Recipient,
                Amount = a.Amount,
                ReducedAmount = a.ReducedAmount ?? a.Amount
            }).ToList();

            // The край decides where its kurins hand money up; a стаття cannot send it elsewhere.
            if (articles.FirstOrDefault(a => !krai.Takes(a.Recipient)) is { } stray)
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, DuesErrors.DuesRecipientOff,
                    $"The край does not take вкладка that way: «{stray.Name}».");
            }
        }
        else
        {
            // Three amounts from a client that does not know статті: they would wipe the kurin's own.
            var inForce = rates.LastOrDefault(r => r.FromQuarter <= from);
            if (inForce is not null && !KurinDuesArticleRules.AreStandard(inForce.Articles))
            {
                return ServiceResult<Unit>.Failure(ResultType.Conflict, DuesErrors.DuesArticlesInUse,
                    "The kurin has its own статті of the вкладка; change them where they can be named.");
            }

            articles = KurinDuesArticleRules.Standard(
                request.Request.StanytsiaFull, request.Request.StanytsiaReduced, request.Request.KurinShare, paysKrai: !krai.Dues.PaysStanytsia);
        }

        if (existing is null)
        {
            var rate = new KurinDuesRate
            {
                KurinKey = request.KurinKey,
                TagKey = tagKey,
                FromQuarter = from,
                SetByUserKey = _currentUser.UserId
            };
            rate.SetArticles(articles);
            _unitOfWork.KurinDuesRates.Create(rate, cancellationToken);
        }
        else
        {
            existing.SetArticles(articles);
            existing.SetByUserKey = _currentUser.UserId;
            existing.UpdatedDate = DateTime.UtcNow;
            _unitOfWork.KurinDuesRates.Update(existing, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _accrual.RepriceKurinAsync(request.KurinKey, DuesQuarterModel.FromIndex(from), cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
