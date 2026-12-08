using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.UI;

/// <summary>Shows carrier-native forms to players.</summary>
public interface IUiService
{
    /// <summary>Whether the carrier can show forms.</summary>
    bool IsAvailable { get; }

    /// <summary>Shows an action form to a player.</summary>
    /// <param name="player">The target; its <c>NativeView</c> must come from this adapter.</param>
    /// <param name="form">The form to show.</param>
    /// <param name="onSubmit">Called on the carrier's thread with the clicked button.</param>
    /// <param name="onClose">Called when the player closes the form without choosing.</param>
    /// <returns>The handle; its <see cref="IFormHandle.IsLive"/> is already false in the callbacks.</returns>
    IFormHandle ShowActionForm(
        IPlayerView player,
        ActionFormDefinition form,
        Action<ActionFormResponse>? onSubmit = null,
        Action? onClose = null
    );

    /// <summary>Shows a two-button message form to a player.</summary>
    /// <param name="player">The target; its <c>NativeView</c> must come from this adapter.</param>
    /// <param name="form">The form to show; its close handler travels with it.</param>
    /// <param name="onSubmit">Called on the carrier's thread with the clicked button.</param>
    /// <returns>The handle; its <see cref="IFormHandle.IsLive"/> is already false in the callbacks.</returns>
    IFormHandle ShowMessageForm(
        IPlayerView player,
        MessageFormDefinition form,
        Action<MessageFormResponse>? onSubmit = null
    );

    /// <summary>Shows a two-button modal form to a player.</summary>
    /// <param name="player">The target; its <c>NativeView</c> must come from this adapter.</param>
    /// <param name="form">The form to show; its close handler travels with it.</param>
    /// <param name="onSubmit">Called on the carrier's thread with the clicked button.</param>
    /// <returns>The handle; its <see cref="IFormHandle.IsLive"/> is already false in the callbacks.</returns>
    IFormHandle ShowModalForm(
        IPlayerView player,
        ModalFormDefinition form,
        Action<ModalFormResponse>? onSubmit = null
    );
}
