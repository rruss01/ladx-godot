using Godot;

public partial class Player
{
	// --- Palettes ---
	public int HurtFlashPeriod = 4;
	private ShaderMaterial _paletteMat;
	private SpritePalette _tunicPalette = SpritePalette.RedTunic;
	private int _flashTicks;
	private bool _showingHurt;

	// --- Taking damage ---
	private const int InvincibleTicks = 80;
	private const int KnockbackTicks = 16;
	private const int KnockbackSpeed = 20;
	private int _invincibleTicks, _knockbackTicks;
	private Vector2I _knockback;
	public bool IsInvincible => _invincibleTicks > 0;

	private void OnInventoryChanged() => SetTunic((int)Inventory.Instance.Tunic);

	private void SetupPalette()
	{
		if (PaletteShader == null) return;
		_paletteMat = new ShaderMaterial { Shader = PaletteShader };
		_sprite.Material = _paletteMat;   // body
		RefreshPalette();
	}

	public void SetTunic(int tunicType)
	{
		_tunicPalette = SpritePalette.ForTunic(tunicType);
		RefreshPalette();
	}

	public void StartHurtFlash(int ticks) => _flashTicks = ticks;

	public bool Hurt(int halfHearts, Vector2 source, int knockbackSpeed = 20)
	{
		if (_invincibleTicks > 0 || IsGettingItem || IsInHazard) return false;

		Inventory.Instance.TakeDamage(halfHearts);
		PlayOneShot(HurtSound);
		_invincibleTicks = InvincibleTicks;
		StartHurtFlash(InvincibleTicks);
		ResetBoots();

		Vector2 away = (GlobalPosition - source).Normalized() * knockbackSpeed;
		_knockback = new Vector2I(Mathf.RoundToInt(away.X), Mathf.RoundToInt(away.Y));
		_knockbackTicks = KnockbackTicks;
		return true;
	}

	private void RefreshPalette()
	{
		if (_paletteMat == null) return;
		(_showingHurt ? SpritePalette.Hurt : _tunicPalette).Apply(_paletteMat);
	}

	private void UpdatePaletteFlash()
	{
		bool wantHurt = _flashTicks > 0 && ((_flashTicks / HurtFlashPeriod) & 1) == 0;
		if (_flashTicks > 0) _flashTicks--;

		if (wantHurt == _showingHurt) return;   // only touch the material on change
		_showingHurt = wantHurt;
		RefreshPalette();
	}
}
