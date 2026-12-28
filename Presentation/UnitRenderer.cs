using Godot;
using Civilization.Core;
using Civilization.Core.Units;
using Civilization.Core.World;

namespace Civilization.Presentation;

public partial class UnitRenderer : Node2D
{
	private TileMapLayer _terrain = null!;
	private Texture2D _settlerTexture = null!;

	private int? _activeUnitId;
	private Sprite2D? _activeSprite;
	private double _flashTimer;
	private const double FlashPeriod = 0.8;
	private const double VisibleDuration = 0.6;
	private const float DimmedOpacity = 0.35f;

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("../Terrain");
		_settlerTexture = GD.Load<Texture2D>("res://Assets/Units/Settler.png");
	}

	public void Render(GameState game)
	{
		// Remove previously rendered units.
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		foreach (Unit unit in game.Units)
		{
			CreateUnitVisual(unit);
		}

		SetActiveUnit(_activeUnitId);
	}

	private void CreateUnitVisual(Unit unit)
	{
		StoragePosition storage =
			MapCoordinates.ToStoragePosition(unit.Position);

		Vector2I mapPosition = new(
			storage.Column,
			storage.Row
		);

		// Convert map coordinates to the terrain layer's
		// local coordinate system.
		Vector2 terrainPosition =
			_terrain.MapToLocal(mapPosition);

		// Convert into the Units node's coordinate system.
		Vector2 worldPosition =
			_terrain.ToGlobal(terrainPosition);

		Vector2 localPosition =
			ToLocal(worldPosition);

		Node2D unitVisual = new()
		{
			Name = $"Unit_{unit.Id}",
			Position = localPosition
		};

		Sprite2D sprite = new()
		{
			Name = "Sprite2D",
			Texture = _settlerTexture,

			Centered = true,

			// Position the character's feet near the tile centre.
			Position = new Vector2(0, -18),

			TextureFilter =
				CanvasItem.TextureFilterEnum.Nearest
		};

		unitVisual.AddChild(sprite);
		AddChild(unitVisual);
	}

	public void SetActiveUnit(int? unitId)
	{
		// Restore the previous sprite.
		if (GodotObject.IsInstanceValid(_activeSprite))
		{
			_activeSprite!.Modulate = Colors.White;
		}

		_activeUnitId = unitId;
		_activeSprite = null;
		_flashTimer = 0;

		if (unitId is null)
			return;

		Node2D? unitVisual =
			GetNodeOrNull<Node2D>($"Unit_{unitId.Value}");

		if (unitVisual is null)
			return;

		_activeSprite = unitVisual.GetNode<Sprite2D>("Sprite2D");
		_activeSprite.Modulate = Colors.White;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_activeSprite))
			return;

		_flashTimer =
			(_flashTimer + delta) % FlashPeriod;

		float opacity =
			_flashTimer < VisibleDuration
				? 1.0f
				: DimmedOpacity;

		_activeSprite!.Modulate =
			new Color(1, 1, 1, opacity);
	}
}