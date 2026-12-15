using UnityEngine;

/// <summary>
/// Single source of truth for Parking Master's bright, low-poly daytime palette
/// across environment materials, lighting, and HUD UI.
/// </summary>
public static class ParkingPalette
{
    // Environment surfaces
    public static readonly Color Asphalt = Hex("#3A4047");
    public static readonly Color AsphaltLane = Hex("#31373E");
    public static readonly Color ConcreteLight = Hex("#C9CDD2");
    public static readonly Color ConcreteDark = Hex("#8C97A4");
    public static readonly Color WallPlaster = Hex("#DCE1E7");
    public static readonly Color WallPlinth = Hex("#5A6572");

    // Road markings & target bay
    public static readonly Color LineWhite = Hex("#F4F6F8");
    public static readonly Color SafetyYellow = Hex("#F5C438");
    public static readonly Color TargetGreen = Hex("#2ECC71");
    public static readonly Color TargetGreenGlow = Hex("#22E57A");
    public static readonly Color TargetReadyCyan = Hex("#38BDF8");

    // Safety props & obstacles
    public static readonly Color SafetyOrange = Hex("#FF6B2B");
    public static readonly Color ConeBaseDark = Hex("#232830");
    public static readonly Color MetalPole = Hex("#48525E");
    public static readonly Color LampEmissive = Hex("#FFF3D1");

    // Muted parked cars (keeps bright blue player car unmistakably distinct)
    public static readonly Color ParkedSlate = Hex("#4A5568");
    public static readonly Color ParkedSilver = Hex("#8A94A3");
    public static readonly Color ParkedTaupe = Hex("#6B6259");
    public static readonly Color ParkedNavy = Hex("#3C4B5E");
    public static readonly Color CarGlass = Hex("#1F2A38");
    public static readonly Color CarTire = Hex("#1D2025");
    public static readonly Color CarHeadlight = Hex("#FFF6D6");
    public static readonly Color CarTaillight = Hex("#D9383A");

    // Scenery & greenery
    public static readonly Color FoliageMain = Hex("#4B8B54");
    public static readonly Color FoliageLight = Hex("#62A868");
    public static readonly Color TreeTrunk = Hex("#6E503B");
    public static readonly Color BuildingWarm = Hex("#D8CFC2");
    public static readonly Color BuildingCool = Hex("#C5D1DC");
    public static readonly Color BuildingRoof = Hex("#7A8491");

    // Lighting
    public static readonly Color SunWarm = Hex("#FFF2DC");
    public static readonly Color AmbientSky = Hex("#8EB8E5");
    public static readonly Color AmbientEquator = Hex("#C8C2B8");
    public static readonly Color AmbientGround = Hex("#3B3835");
    public static readonly Color SkyHorizon = Hex("#C9E2F5");
    public static readonly Color SkyZenith = Hex("#5B9CE6");

    // UI tokens
    public static readonly Color UiPanelDark = WithAlpha(Hex("#141923"), 0.88f);
    public static readonly Color UiPanelCard = WithAlpha(Hex("#1B2230"), 0.92f);
    public static readonly Color UiBorder = WithAlpha(Hex("#3B4861"), 0.85f);
    public static readonly Color UiTextPrimary = Hex("#F5F7FA");
    public static readonly Color UiTextSecondary = Hex("#A8B3C5");
    public static readonly Color UiAccentSuccess = Hex("#2ECC71");
    public static readonly Color UiAccentWarning = Hex("#F5B727");
    public static readonly Color UiAccentDanger = Hex("#EF4444");
    public static readonly Color UiAccentInfo = Hex("#38BDF8");
    public static readonly Color UiBarTrack = WithAlpha(Hex("#0C1018"), 0.90f);

    public static Color Hex(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, alpha);
    }
}
