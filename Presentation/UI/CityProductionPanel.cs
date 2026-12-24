using System;

using Godot;
using Civilization.Core.Cities;

namespace Civilization.Presentation.UI;

public partial class CityProductionPanel : PanelContainer
{
	private Label _cityNameLabel = null!;
	private Label _populationLabel = null!;
	private Label _productionLabel = null!;
	private ProgressBar _productionProgress = null!;
	private Label _shieldsLabel = null!;
	private Label _turnsRemainingLabel = null!;

	public override void _Ready()
	{
		_cityNameLabel =
			GetNode<Label>("VBoxContainer/CityNameLabel");

		_populationLabel =
			GetNode<Label>("VBoxContainer/PopulationLabel");

		_productionLabel =
			GetNode<Label>("VBoxContainer/ProductionLabel");

		_productionProgress =
			GetNode<ProgressBar>("VBoxContainer/ProductionProgress");

		_shieldsLabel =
			GetNode<Label>("VBoxContainer/ShieldsLabel");

		_turnsRemainingLabel =
			GetNode<Label>("VBoxContainer/TurnsRemainingLabel");

		Clear();
	}

	public void DisplayCity(City city)
	{
		ArgumentNullException.ThrowIfNull(city);

		var production = city.Production;

		_cityNameLabel.Text = city.Name;

		_populationLabel.Text =
			$"Population: {city.Population}";

		_productionLabel.Text =
			$"Producing: {production.Target}";

		_productionProgress.MaxValue =
			production.RequiredShields;

		_productionProgress.Value =
			Math.Min(
				production.AccumulatedShields,
				production.RequiredShields
			);

		_shieldsLabel.Text =
			$"{production.AccumulatedShields} / " +
			$"{production.RequiredShields} shields";

		const int shieldsPerTurn = 4;

		int remainingShields = Math.Max(
			0,
			production.RequiredShields -
			production.AccumulatedShields
		);

		int turnsRemaining =
			(remainingShields + shieldsPerTurn - 1) /
			shieldsPerTurn;

		_turnsRemainingLabel.Text =
			$"Turns remaining: {turnsRemaining}";

		Show();
	}

	public void Clear()
	{
		Hide();
	}
}
