using M2K.Domain.Entities;
using M2K.Domain.Enums;

namespace M2K.UnitTests.Domain;

public class CustomFieldDomainTests
{
    [Fact]
    public void CreateDefinition_WithValidInputs_Succeeds()
    {
        var def = new CustomFieldDefinition(
            "Lead",
            "medical_specialty",
            "Medical Specialty",
            CustomFieldType.Select,
            isRequired: true,
            optionsJson: "[\"Cardiology\",\"Dermatology\"]",
            defaultValue: "Cardiology");

        Assert.Equal("Lead", def.EntityType);
        Assert.Equal("medical_specialty", def.FieldKey);
        Assert.Equal("Medical Specialty", def.Label);
        Assert.Equal(CustomFieldType.Select, def.DataType);
        Assert.True(def.IsRequired);
        Assert.Equal("[\"Cardiology\",\"Dermatology\"]", def.OptionsJson);
        Assert.Equal("Cardiology", def.DefaultValue);
    }

    [Fact]
    public void UpdateDefinition_UpdatesFieldsCorrectly()
    {
        var def = new CustomFieldDefinition(
            "Contact",
            "tax_id",
            "Tax ID",
            CustomFieldType.Text);

        def.Update("CPF / CNPJ", true, null, "000.000.000-00");

        Assert.Equal("CPF / CNPJ", def.Label);
        Assert.True(def.IsRequired);
        Assert.Equal("000.000.000-00", def.DefaultValue);
    }

    [Fact]
    public void CustomFieldValue_Set_UpdatesValue()
    {
        var defId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var val = new CustomFieldValue(defId, "Lead", entityId, "Initial");
        Assert.Equal("Initial", val.Value);

        val.SetValue("Updated Value");
        Assert.Equal("Updated Value", val.Value);
    }
}
