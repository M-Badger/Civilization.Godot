using Godot;

namespace Civilization.Presentation;

public partial class CameraController : Camera2D
{
	[Export]
	public float ScrollSpeed { get; set; } = 600f;

	[Export]
	public float ZoomStep { get; set; } = 1.2f;

	[Export]
	public float MinZoom { get; set; } = 0.25f;

	[Export]
	public float MaxZoom { get; set; } = 2.0f;

	private TileMapLayer _terrain = null!;

	private bool _isDragging = false;

	private Rect2 _mapBounds;

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("../Terrain");

		// Use the initial zoom configured in the Inspector.
		float initialZoom = Mathf.Clamp(
			Zoom.X,
			MinZoom,
			MaxZoom
		);

		Zoom = new Vector2(initialZoom, initialZoom);

		// We want direct, predictable camera movement.
		PositionSmoothingEnabled = false;

	}
	
	public void RefreshMapBounds()
	{
		UpdateMapBounds();
		CentreOnMap();
	}

	public override void _Process(double delta)
	{
		HandleKeyboardMovement((float)delta);

		ClampCameraPosition();
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton)
		{
			switch (mouseButton.ButtonIndex)
			{
				case MouseButton.Middle:
					_isDragging = mouseButton.Pressed;
					break;

				case MouseButton.WheelUp:
					if (mouseButton.Pressed)
						ChangeZoom(ZoomStep);
					break;

				case MouseButton.WheelDown:
					if (mouseButton.Pressed)
						ChangeZoom(1f / ZoomStep);
					break;
					
				case MouseButton.Right:
					_isDragging = mouseButton.Pressed;
					break;
			}
		}

		if (@event is InputEventMouseMotion mouseMotion
			&& _isDragging)
		{
			// Convert screen movement into world movement.
			GlobalPosition -= mouseMotion.Relative / Zoom;

			ClampCameraPosition();
		}
	}

	private void HandleKeyboardMovement(float delta)
	{
		Vector2 direction = Vector2.Zero;

		if (Input.IsKeyPressed(Key.Left))
			direction.X -= 1;

		if (Input.IsKeyPressed(Key.Right))
			direction.X += 1;

		if (Input.IsKeyPressed(Key.Up))
			direction.Y -= 1;

		if (Input.IsKeyPressed(Key.Down))
			direction.Y += 1;

		if (direction == Vector2.Zero)
			return;

		direction = direction.Normalized();

		// Keep scrolling speed consistent at different zoom levels.
		GlobalPosition +=
			direction * ScrollSpeed * delta / Zoom.X;
	}

	private void ChangeZoom(float factor)
	{
		float newZoom = Mathf.Clamp(
			Zoom.X * factor,
			MinZoom,
			MaxZoom
		);

		Zoom = new Vector2(newZoom, newZoom);

		ClampCameraPosition();
	}

	private void UpdateMapBounds()
	{
		// Get the rectangle containing all generated map cells.
		Rect2I usedRect = _terrain.GetUsedRect();

		if (usedRect.Size.X <= 0 || usedRect.Size.Y <= 0)
		{
			GD.PushWarning("Terrain map is empty.");
			_mapBounds = new Rect2(Vector2.Zero, Vector2.Zero);
			return;
		}

		// Convert the four extreme cell centres to world space.
		int left = usedRect.Position.X;
		int top = usedRect.Position.Y;

		int right = usedRect.End.X - 1;
		int bottom = usedRect.End.Y - 1;

		Vector2[] corners =
		{
			_terrain.ToGlobal(
				_terrain.MapToLocal(new Vector2I(left, top))),

			_terrain.ToGlobal(
				_terrain.MapToLocal(new Vector2I(right, top))),

			_terrain.ToGlobal(
				_terrain.MapToLocal(new Vector2I(left, bottom))),

			_terrain.ToGlobal(
				_terrain.MapToLocal(new Vector2I(right, bottom)))
		};

		Vector2 min = corners[0];
		Vector2 max = corners[0];

		foreach (Vector2 corner in corners)
		{
			min.X = Mathf.Min(min.X, corner.X);
			min.Y = Mathf.Min(min.Y, corner.Y);

			max.X = Mathf.Max(max.X, corner.X);
			max.Y = Mathf.Max(max.Y, corner.Y);
		}

		// Include the outer halves of the diamond tiles.
		Vector2 tileHalfSize =
			new Vector2(
				_terrain.TileSet.TileSize.X / 2f,
				_terrain.TileSet.TileSize.Y / 2f
			);

		min -= tileHalfSize;
		max += tileHalfSize;

		_mapBounds = new Rect2(min, max - min);
	}

	private void CentreOnMap()
	{
		GlobalPosition = _mapBounds.GetCenter();

		ClampCameraPosition();
	}

	private void ClampCameraPosition()
	{
		if (_mapBounds.Size == Vector2.Zero)
			return;

		// Visible world-space size at the current zoom.
		Vector2 visibleSize =
			GetViewportRect().Size / Zoom;

		Vector2 halfVisible = visibleSize / 2f;

		Vector2 min = _mapBounds.Position + halfVisible;
		Vector2 max = _mapBounds.End - halfVisible;

		Vector2 position = GlobalPosition;

		// If the map is narrower than the viewport,
		// keep it centred instead of allowing scrolling.
		if (min.X > max.X)
		{
			position.X = _mapBounds.GetCenter().X;
		}
		else
		{
			position.X = Mathf.Clamp(
				position.X,
				min.X,
				max.X
			);
		}

		// Same logic for the vertical direction.
		if (min.Y > max.Y)
		{
			position.Y = _mapBounds.GetCenter().Y;
		}
		else
		{
			position.Y = Mathf.Clamp(
				position.Y,
				min.Y,
				max.Y
			);
		}

		GlobalPosition = position;
	}
}
