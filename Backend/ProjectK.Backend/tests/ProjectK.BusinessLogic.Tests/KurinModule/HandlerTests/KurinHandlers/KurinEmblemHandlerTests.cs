using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.KurinHandlers;

public class KurinEmblemHandlerTests
{
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IPhotoService> _photos = new();
    private readonly IBlobReadLinkService _links;

    public KurinEmblemHandlerTests()
    {
        _unitOfWork.Setup(u => u.Kurins).Returns(_kurins.Object);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _photos.Setup(p => p.UploadPhotoAsync(It.IsAny<byte[]>(), It.IsAny<string>(), BlobUploadContextModel.KurinEmblem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PhotoUploadModel("kurin-emblems/new.png", "image/png"));
        _links = FakeBlobReadLinks.Instance;
    }

    private UploadKurinEmblemCommandHandler Uploader() => new(_unitOfWork.Object, _photos.Object, _links, Mock.Of<IBackendCacheService>(), Mock.Of<IMembershipService>());

    private Kurin Given(Kurin kurin)
    {
        _kurins.Setup(r => r.GetByKeyAsync(kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(kurin);
        return kurin;
    }

    [Fact]
    public async Task Upload_ShouldRefuse_AYouthKurin_WhichKeepsItsPlate()
    {
        var youth = Given(new Kurin(47));

        var result = await Uploader().Handle(new UploadKurinEmblemCommand(youth.KurinKey, [1, 2, 3], "e.png"), default);

        result.ErrorCode.Should().Be(KurinErrors.EmblemForSeniorKurins);
        youth.EmblemBlobName.Should().BeNull();
        _photos.Verify(p => p.UploadPhotoAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<BlobUploadContextModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Upload_ShouldReplaceASeniorKurinsEmblem_AndDropTheOldPicture()
    {
        var senior = Given(new Kurin(5, Ulad.USP) { EmblemBlobName = "kurin-emblems/old.png" });

        var result = await Uploader().Handle(new UploadKurinEmblemCommand(senior.KurinKey, [1, 2, 3], "e.png"), default);

        result.Type.Should().Be(ResultType.Success);
        senior.EmblemBlobName.Should().Be("kurin-emblems/new.png");
        result.Data!.EmblemUrl.Should().NotBeNullOrEmpty();
        _photos.Verify(p => p.DeletePhotoAsync("kurin-emblems/old.png", It.IsAny<CancellationToken>()), Times.Once);
    }
}
