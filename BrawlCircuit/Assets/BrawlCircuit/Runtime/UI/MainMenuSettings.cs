// =============================================================================
// MainMenuSettings.cs - an asset holding the title screen and main menu's tuning (Runtime/UI/GameUI.Title.cs): the
// title-to-menu transition's timings, the hover / click feel, the sounds, the pointing-hand cursor, which boxes are
// still "in progress", and a UnityEvent per box. The game loads Resources/BrawlCircuit/MainMenuSettings (defaults if
// it's missing). Create another with Assets > Create > Brawl Circuit > Main Menu Settings.
// =============================================================================
using UnityEngine;
using UnityEngine.Events;

namespace BrawlCircuit
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Main Menu Settings", fileName = "MainMenuSettings")]
    public class MainMenuSettings : ScriptableObject
    {
        [Header("Title to menu (seconds, unscaled time)")]
        [Tooltip("The title swelling when start is pressed.")]
        public float confirmGrowTime = 0.12f;
        [Tooltip("How big the title swells (1 = not at all).")]
        public float confirmGrowScale = 1.04f;
        [Tooltip("The red sweep, across and away. The screens swap half way, fully covered.")]
        public float sweepTime = 0.45f;
        public Color sweepColor = new Color(0.9f, 0.08f, 0.16f);
        public Color sweepEdgeColor = Color.white;
        [Tooltip("Each box sliding and fading in.")]
        public float tileEnterTime = 0.24f;
        [Tooltip("Between one box starting in and the next.")]
        public float tileStagger = 0.045f;
        [Tooltip("How far a box slides in from (menu units: 1920 x 1080).")]
        public float tileSlide = 70f;
        [Tooltip("A page change (BRAWL / GAMES / OPTIONS and back): each box wiping away before the new page's slide in.")]
        public float tileLeaveTime = 0.18f;

        [Header("Menu to fighter select (BRAWL, TRAINING, DEV MODE)")]
        [Tooltip("The red sweep to the fighter select, across and away. The screens swap half way, fully covered.")]
        public float selectSweepTime = 0.75f;
        public string selectSound = "ui/system_fixed_l";
        [Range(0, 1)] public float selectVolume = 0.9f;

        [Header("Reduced motion")]
        [Tooltip("A short fade in place of the swell, the sweep and the sliding boxes. Also on when SETTINGS > REDUCED MOTION is.")]
        public bool reducedMotion;
        [Tooltip("That fade, out and in; also the menu fading up when coming back to it.")]
        public float fadeTime = 0.2f;

        [Header("Hover and click")]
        public float hoverInTime = 0.1f;
        public float hoverOutTime = 0.14f;
        [Tooltip("How much white is laid over a hovered box's picture (0..1).")]
        [Range(0, 0.5f)] public float hoverBrighten = 0.1f;
        [Tooltip("How much a hovered box and its word grow (1 = not at all).")]
        public float hoverScale = 1.012f;
        public float hoverLabelScale = 1.04f;
        [Tooltip("A clicked box's squeeze; its action goes when it ends.")]
        public float pressTime = 0.16f;
        public float pressScale = 0.965f;
        [Tooltip("An 'in progress' box's shake when clicked.")]
        public float deniedTime = 0.32f;

        [Header("PRESS START")]
        public float promptPulseSpeed = 3.2f;
        [Range(0, 1)] public float promptMinAlpha = 0.55f;

        [Header("Sounds (StreamingAssets/sounds/<id>.wav; empty: silent)")]
        public string startSound = "ui/system_fixed_l";
        [Range(0, 1)] public float startVolume = 0.9f;
        public string hoverSound = "sfx/UI/rollover2";
        [Range(0, 1)] public float hoverVolume = 0.3f;
        public string clickSound = "ui/system_fixed_s";
        [Range(0, 1)] public float clickVolume = 0.8f;
        public string deniedSound = "sfx/UI/click1";
        [Range(0, 1)] public float deniedVolume = 0.5f;
        public string backSound = "sfx/UI/switch7";
        [Range(0, 1)] public float backVolume = 0.4f;

        [Header("Cursor")]
        [Tooltip("The pointing hand. Empty: StreamingAssets/ui/menu/cursor_hand.png. A texture set here must be imported as Texture Type: Cursor.")]
        public Texture2D cursorTexture;
        [Tooltip("The fingertip, in the texture's pixels from its top left.")]
        public Vector2 cursorHotspot = new Vector2(17, 3);
        [Tooltip("A controller's stick moves the pointer this fast (menu units a second).")]
        public float stickPointerSpeed = 1500f;

        [Header("Boxes still in progress (taped off; a click shakes them and says the line)")]
        public bool onlineInProgress = false;
        public string onlineLine = "ONLINE: the servers are still doing push-ups.";
        public bool vaultInProgress = true;
        public string vaultLine = "VAULT: we lost the key. Be right back.";
        public bool dataInProgress = true;
        public string dataLine = "DATA: still counting the K.O.s.";
        public bool shopInProgress = true;
        public string shopLine = "SHOP: shelves empty. Your wallet is safe.";

        [Header("Actions (after the game's own: BRAWL the fighter select, GAMES its modes, OPTIONS the settings)")]
        public UnityEvent onBrawl = new UnityEvent();
        public UnityEvent onGames = new UnityEvent();
        public UnityEvent onOnline = new UnityEvent();
        public UnityEvent onOptions = new UnityEvent();
        public UnityEvent onVault = new UnityEvent();
        public UnityEvent onData = new UnityEvent();
        public UnityEvent onShop = new UnityEvent();

        public static MainMenuSettings Load()
        {
            var s = Resources.Load<MainMenuSettings>("BrawlCircuit/MainMenuSettings");
            return s != null ? s : CreateInstance<MainMenuSettings>();
        }
    }
}
