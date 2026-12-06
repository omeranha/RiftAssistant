#nullable enable annotations
#nullable disable warnings
namespace RiftAssistant.Modules;

internal class ModulePortraits : Module
{
	public ModulePortraits() : base(true)
	{
	}

	public void Update()
	{
		bool isVisible = Core.Controller.Game.LocalPlayer.SnoArea != null && Overlay.Instance.ActiveMapMode != MapMode.Map && CoreCollector.D3Memory.IsUiHidden;
		if (!UpdateVisibility(isVisible)) {
			return;
		}
		int otherPlayerCount = 0;
		foreach (Player player in CoreCollector.PlayerCollector.PlayersInGame) {
			if (!player.IsMe) {
				otherPlayerCount++;
			}
			int portraitIndex = ((!player.IsMe) ? otherPlayerCount : 0);
			UiElement uiElement = CoreCollector.UiElements.PartyPortraitFrames[portraitIndex];
			Texture? texture = TextureManager.GetTextureById(uiElement.TextureSno);
			UiElement uiElement2 = CoreCollector.UiElements.PartyPortraitIcons[portraitIndex];
			Texture? texture1 = TextureManager.GetTextureById(uiElement2.TextureSno);
			UiElement uiElement3 = CoreCollector.UiElements.PartyPortraitBackgrounds[portraitIndex];
			Texture? texture2 = TextureManager.GetTextureById(uiElement3.TextureSno);
			float portraitY = (float)GameWindowManager.Window.Size.Height * 0.0085f;
			DrawPortrait(portraitY * 1.85f + (float)GameWindowManager.Window.Size.Height * 0.12f * (float)portraitIndex, portraitY, texture, texture1, texture2);
		}
	}

	private void DrawPortrait(float x, float y, Texture? texture, Texture? texture1, Texture? texture2)
	{
		float portraitHeight = (float)GameWindowManager.Window.Size.Height * 0.143f;
		float portraitWidth = texture.Width / texture.Height * portraitHeight;
		float texture2Height = portraitHeight * 0.75f;
		float texture2Width = texture2.Width / texture2.Height * texture2Height;
		texture2.Draw(x + (portraitWidth - texture2Width) * 0.5f, y + (portraitHeight - texture2Height) * 0.9f, texture2Width, texture2Height);
		float texture1Height = portraitHeight * 0.3f;
		float texture1Width = texture1.Width / texture1.Height * texture1Height;
		texture1.Draw(x + (portraitWidth - texture1Width) * 0.52f, y + (portraitHeight - texture1Height) * 0.49f, texture1Width, texture1Height);
		texture.Draw(x, y, portraitWidth, portraitHeight);
	}
}
