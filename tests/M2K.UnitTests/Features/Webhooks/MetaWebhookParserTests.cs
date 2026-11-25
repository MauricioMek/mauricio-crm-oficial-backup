using System.Text.Json;
using M2K.Application.Features.Webhooks.WhatsApp;
using Xunit;

namespace M2K.UnitTests.Features.Webhooks;

public class MetaWebhookParserTests
{
    [Fact]
    public void IsMetaPayload_ReturnsTrue_OnlyForWhatsAppBusinessAccount()
    {
        using var valid = JsonDocument.Parse("""{"object": "whatsapp_business_account"}""");
        using var invalidObj = JsonDocument.Parse("""{"object": "instagram"}""");
        using var missingObj = JsonDocument.Parse("""{"entry": []}""");

        Assert.True(MetaWebhookParser.IsMetaPayload(valid.RootElement));
        Assert.False(MetaWebhookParser.IsMetaPayload(invalidObj.RootElement));
        Assert.False(MetaWebhookParser.IsMetaPayload(missingObj.RootElement));
    }

    [Fact]
    public void Parse_ExtractsTextInboundMessageCorrectly()
    {
        var json = """
        {
          "object": "whatsapp_business_account",
          "entry": [
            {
              "id": "WHATSAPP_BUSINESS_ACCOUNT_ID",
              "changes": [
                {
                  "value": {
                    "messaging_product": "whatsapp",
                    "metadata": {
                      "display_phone_number": "5511999998888",
                      "phone_number_id": "100500200"
                    },
                    "contacts": [
                      {
                        "profile": { "name": "Maria Silva" },
                        "wa_id": "5511988887777"
                      }
                    ],
                    "messages": [
                      {
                        "from": "5511988887777",
                        "id": "wamid.HBgLMDExOTg4ODg3Nzc3FQIAEhggM0E=",
                        "timestamp": "1700000000",
                        "text": { "body": "Olá! Gostaria de consultar o catálogo de serviços." },
                        "type": "text"
                      }
                    ]
                  },
                  "field": "messages"
                }
              ]
            }
          ]
        }
        """;

        using var doc = JsonDocument.Parse(json);
        var messages = MetaWebhookParser.Parse(doc.RootElement);

        Assert.Single(messages);
        var msg = messages[0];
        Assert.Equal("100500200", msg.PhoneNumberId);
        Assert.Equal("5511988887777", msg.From);
        Assert.Equal("Maria Silva", msg.ProfileName);
        Assert.Equal("text", msg.Type);
        Assert.Equal("Olá! Gostaria de consultar o catálogo de serviços.", msg.Text);
        Assert.Equal("wamid.HBgLMDExOTg4ODg3Nzc3FQIAEhggM0E=", msg.MessageId);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1700000000), msg.Timestamp);
    }

    [Fact]
    public void Parse_ExtractsInteractiveAndButtonReplies()
    {
        var json = """
        {
          "object": "whatsapp_business_account",
          "entry": [
            {
              "changes": [
                {
                  "value": {
                    "metadata": { "phone_number_id": "100500200" },
                    "messages": [
                      {
                        "from": "5511988887777",
                        "id": "wamid.BTN1",
                        "type": "button",
                        "button": { "text": "Falar com atendente" }
                      },
                      {
                        "from": "5511988887777",
                        "id": "wamid.INT1",
                        "type": "interactive",
                        "interactive": {
                          "button_reply": { "id": "btn_1", "title": "Confirmar Pedido" }
                        }
                      }
                    ]
                  }
                }
              ]
            }
          ]
        }
        """;

        using var doc = JsonDocument.Parse(json);
        var messages = MetaWebhookParser.Parse(doc.RootElement);

        Assert.Equal(2, messages.Count);
        Assert.Equal("Falar com atendente", messages[0].Text);
        Assert.Equal("Confirmar Pedido", messages[1].Text);
    }

    [Fact]
    public void Parse_IgnoresDeliveryAndReadReceiptStatuses_DoesNotExtractMessages()
    {
        var json = """
        {
          "object": "whatsapp_business_account",
          "entry": [
            {
              "id": "WHATSAPP_BUSINESS_ACCOUNT_ID",
              "changes": [
                {
                  "value": {
                    "messaging_product": "whatsapp",
                    "metadata": {
                      "display_phone_number": "5511999998888",
                      "phone_number_id": "100500200"
                    },
                    "statuses": [
                      {
                        "id": "wamid.HBgLMDExOTg4ODg3Nzc3FQIAEhggM0E=",
                        "status": "delivered",
                        "timestamp": "1700000005",
                        "recipient_id": "5511988887777"
                      },
                      {
                        "id": "wamid.HBgLMDExOTg4ODg3Nzc3FQIAEhggM0E=",
                        "status": "read",
                        "timestamp": "1700000010",
                        "recipient_id": "5511988887777"
                      }
                    ]
                  },
                  "field": "messages"
                }
              ]
            }
          ]
        }
        """;

        using var doc = JsonDocument.Parse(json);

        Assert.True(MetaWebhookParser.HasStatuses(doc.RootElement));
        var messages = MetaWebhookParser.Parse(doc.RootElement);
        Assert.Empty(messages); // Statuses do NOT produce messages and do NOT trigger conversational AI.
    }

    [Fact]
    public void Parse_ReturnsEmpty_ForMalformedOrNonMetaPayloads()
    {
        using var emptyObj = JsonDocument.Parse("{}");
        using var nonMeta = JsonDocument.Parse("""{"object": "unknown", "entry": []}""");
        using var missingMetadata = JsonDocument.Parse("""{"object": "whatsapp_business_account", "entry": [{"changes": [{"value": {"messages": [{"from": "11988887777"}]}}]}]}""");

        Assert.Empty(MetaWebhookParser.Parse(emptyObj.RootElement));
        Assert.Empty(MetaWebhookParser.Parse(nonMeta.RootElement));
        Assert.Empty(MetaWebhookParser.Parse(missingMetadata.RootElement));
    }
}
