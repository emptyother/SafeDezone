using SafeDezone;
using Xunit;

public class CellRuleTests
{
    // Verdier fra Game.Zones.CellFlags (1.7.0f1)
    private const ushort Visible = 0x08;
    private const ushort Occupied = 0x20;
    private const ushort Selected = CellRule.SelectedFlag;
    private const ushort Overridden = 0x10;
    private const ushort Residential = 3;
    private const ushort None = CellRule.NoZone;

    [Fact]
    public void Covered_cell_being_dezoned_is_protected()
        => Assert.True(CellRule.ShouldProtect(Visible | Selected, None, Residential, coveredByObject: true));

    [Fact]
    public void Empty_cell_being_dezoned_is_not_protected()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, None, Residential, coveredByObject: false));

    [Fact]
    public void Occupied_flag_alone_does_not_protect()
        // Spillet sprer Occupied til tomme celler bak og mellom tomter (CellReduction).
        // Bare faktisk objektdekning teller.
        => Assert.False(CellRule.ShouldProtect(Visible | Selected | Occupied, None, Residential, coveredByObject: false));

    [Fact]
    public void Unselected_cell_is_never_touched()
        // ZoneToolSystem.SetZoneTypeJob setter None på ALLE celler, også ikke-valgte.
        => Assert.False(CellRule.ShouldProtect(Visible, None, Residential, coveredByObject: true));

    [Fact]
    public void Zoning_a_covered_cell_is_allowed()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, Residential, 5, coveredByObject: true));

    [Fact]
    public void Already_unzoned_covered_cell_is_left_alone()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, None, None, coveredByObject: true));

    [Fact]
    public void Overridden_covered_cell_is_protected()
        // Signatur-/spesialbygg med OverrideZone.
        => Assert.True(CellRule.ShouldProtect(Visible | Selected | Overridden, None, Residential, coveredByObject: true));

    [Fact]
    public void Protected_state_only_clears_selected()
    {
        ushort state = Visible | Selected | Overridden | Occupied;
        Assert.Equal((ushort)(Visible | Overridden | Occupied), CellRule.ProtectedState(state));
    }

    [Fact]
    public void Flag_constants_match_game_1_7()
    {
        Assert.Equal(0x40, CellRule.SelectedFlag);
        Assert.Equal(0, CellRule.NoZone);
    }
}
