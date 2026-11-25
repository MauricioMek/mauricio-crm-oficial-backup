using M2K.Domain.Entities;
using Xunit;

namespace M2K.UnitTests.Domain;

public class FormDomainTests
{
    [Fact]
    public void CrmForm_Creation_GeneratesValidTokenAndDefaults()
    {
        var form = new CrmForm(
            "Landing Contact Form",
            "landing-contact",
            "[{\"id\":\"f1\",\"label\":\"Name\",\"type\":\"text\",\"required\":true}]");

        Assert.Equal("Landing Contact Form", form.Title);
        Assert.Equal("landing-contact", form.Slug);
        Assert.True(form.IsActive);
        Assert.False(string.IsNullOrWhiteSpace(form.PublicToken));
        Assert.Equal(0, form.SubmissionsCount);
    }

    [Fact]
    public void CrmForm_ActivationDeactivation_UpdatesState()
    {
        var form = new CrmForm("Form", "slug", "[]");
        Assert.True(form.IsActive);

        form.Deactivate();
        Assert.False(form.IsActive);

        form.Activate();
        Assert.True(form.IsActive);
    }

    [Fact]
    public void CrmForm_IncrementSubmissionsCount_Increments()
    {
        var form = new CrmForm("Form", "slug", "[]");
        Assert.Equal(0, form.SubmissionsCount);

        form.IncrementSubmissionsCount();
        Assert.Equal(1, form.SubmissionsCount);
    }

    [Fact]
    public void FormSubmission_Creation_SetsPayloadAndLead()
    {
        var formId = Guid.NewGuid();
        var leadId = Guid.NewGuid();
        var submission = new FormSubmission(formId, DateTimeOffset.UtcNow, "{\"email\":\"test@test.com\"}", leadId);

        Assert.Equal(formId, submission.FormId);
        Assert.Equal(leadId, submission.CreatedLeadId);
        Assert.Equal("{\"email\":\"test@test.com\"}", submission.PayloadJson);
    }
}
