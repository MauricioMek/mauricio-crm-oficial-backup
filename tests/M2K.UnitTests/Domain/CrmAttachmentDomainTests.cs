using M2K.Domain.Entities;

namespace M2K.UnitTests.Domain;

public class CrmAttachmentDomainTests
{
    [Fact]
    public void Create_WithValidInputs_Succeeds()
    {
        var att = new CrmAttachment(
            "proposal.pdf",
            "application/pdf",
            1048576,
            "tenants/test/proposal.pdf",
            "ABCD1234EFFF",
            "Opportunity",
            Guid.NewGuid(),
            "Client signed proposal");

        Assert.Equal("proposal.pdf", att.FileName);
        Assert.Equal("application/pdf", att.ContentType);
        Assert.Equal(1048576, att.FileSizeBytes);
        Assert.Equal("tenants/test/proposal.pdf", att.StorageKey);
        Assert.Equal("ABCD1234EFFF", att.Sha256Hash);
        Assert.Equal("Opportunity", att.TargetEntityType);
        Assert.NotNull(att.TargetEntityId);
        Assert.Equal("Client signed proposal", att.Description);
    }

    [Fact]
    public void Create_WithNegativeSize_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrmAttachment(
            "invalid.png",
            "image/png",
            -10,
            "tenants/test/invalid.png",
            "HASH"));
    }

    [Fact]
    public void AttachTo_And_Detach_WorksAsExpected()
    {
        var att = new CrmAttachment(
            "avatar.png",
            "image/png",
            5000,
            "key/avatar.png",
            "HASH");

        Assert.Null(att.TargetEntityType);
        Assert.Null(att.TargetEntityId);

        var contactId = Guid.NewGuid();
        att.AttachTo("Contact", contactId);

        Assert.Equal("Contact", att.TargetEntityType);
        Assert.Equal(contactId, att.TargetEntityId);

        att.Detach();

        Assert.Null(att.TargetEntityType);
        Assert.Null(att.TargetEntityId);
    }
}
