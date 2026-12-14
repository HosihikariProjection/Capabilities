using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>Builds the vanilla wire JSON for each form kind.</summary>
/// <remarks>
/// The schema is the one the client's form parser accepts (and the one third-party servers use):
/// every visible text travels as <c>{"rawtext":[{"text":…}]}</c>, the divider carries its
/// mandatory-but-unused <c>text</c> as a plain empty string, and a button icon becomes an
/// <c>image</c> of type <c>url</c> for a <c>http(s)</c> value or <c>path</c> otherwise. Two-button
/// forms are a single <c>modal</c> with fixed button slots, so a message and a modal produce the
/// same shape.
/// </remarks>
internal static class FormPayload
{
    /// <summary>Builds an action form and its element-to-button map (-1 for decoration).</summary>
    internal static (string Json, int[] ElementToButton) BuildAction(ActionFormDefinition form)
    {
        var elementToButton = new int[form.Elements.Count];
        var json = Render(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("type", "form");
            writer.WritePropertyName("title");
            WriteText(writer, form.Title);
            writer.WritePropertyName("content");
            WriteText(writer, form.Content);
            writer.WriteStartArray("elements");
            var index = 0;
            var nextButton = 0;
            foreach (var element in form.Elements)
            {
                writer.WriteStartObject();
                switch (element)
                {
                    case ActionButtonDefinition button:
                        writer.WriteString("type", "button");
                        writer.WritePropertyName("text");
                        WriteText(writer, button.Text);
                        if (button.Icon is not null)
                        {
                            writer.WriteStartObject("image");
                            writer.WriteString("type", IsUrl(button.Icon) ? "url" : "path");
                            writer.WriteString("data", button.Icon);
                            writer.WriteEndObject();
                        }

                        elementToButton[index] = nextButton++;
                        break;
                    case ActionFormHeaderDefinition header:
                        writer.WriteString("type", "header");
                        writer.WritePropertyName("text");
                        WriteText(writer, header.Text);
                        elementToButton[index] = -1;
                        break;
                    case ActionFormLabelDefinition label:
                        writer.WriteString("type", "label");
                        writer.WritePropertyName("text");
                        WriteText(writer, label.Text);
                        elementToButton[index] = -1;
                        break;
                    case ActionFormDividerDefinition:
                        writer.WriteString("type", "divider");
                        // Rejected by the client when absent, but unused: the reference codec
                        // sends a bare empty string here rather than the rawtext wrapper.
                        writer.WriteString("text", "");
                        elementToButton[index] = -1;
                        break;
                    default:
                        throw new ArgumentException(
                            $"Unknown element type {element.GetType().Name}.",
                            nameof(form)
                        );
                }

                writer.WriteEndObject();
                ++index;
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        });
        return (json, elementToButton);
    }

    /// <summary>Builds a two-button message form.</summary>
    internal static string BuildMessage(MessageFormDefinition form) =>
        BuildModal(form.Title, form.Content, form.Button1Text, form.Button2Text);

    /// <summary>Builds a two-button modal form.</summary>
    internal static string BuildModal(ModalFormDefinition form) =>
        BuildModal(form.Title, form.Content, form.UpperButtonText, form.LowerButtonText);

    private static string BuildModal(string title, string content, string upper, string lower) =>
        Render(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("type", "modal");
            writer.WritePropertyName("title");
            WriteText(writer, title);
            writer.WritePropertyName("content");
            WriteText(writer, content);
            writer.WritePropertyName("button1");
            WriteText(writer, upper);
            writer.WritePropertyName("button2");
            WriteText(writer, lower);
            writer.WriteEndObject();
        });

    private static bool IsUrl(string icon) =>
        icon.StartsWith("http://", StringComparison.Ordinal)
        || icon.StartsWith("https://", StringComparison.Ordinal);

    private static void WriteText(Utf8JsonWriter writer, string value)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("rawtext");
        writer.WriteStartObject();
        writer.WriteString("text", value);
        writer.WriteEndObject();
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static string Render(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
