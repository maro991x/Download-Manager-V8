using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
// ============================================================================
// Download Manager V9.2 - Network & Storage Telemetry Simulator
// Copyright (c) 2026 Marwan Hamada (https://github.com/maro991x/Download-Manager-V9.2)
// Licensed under the MIT License.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SandboxDownloadManagerPro
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // Native Windows DWM Rounded Corners & Shadow Helper
    public static class NativeWindowEffects
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct MARGINS
        {
            public int leftWidth;
            public int rightWidth;
            public int topHeight;
            public int bottomHeight;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        public static void ApplyRoundedWindowAndShadow(IntPtr handle)
        {
            try
            {
                int preference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
            }
            catch { }

            try
            {
                MARGINS margins = new MARGINS();
                margins.leftWidth = 1;
                margins.rightWidth = 1;
                margins.topHeight = 1;
                margins.bottomHeight = 1;
                DwmExtendFrameIntoClientArea(handle, ref margins);
            }
            catch { }
        }
    }

    // Windows Taskbar Live Progress COM Interop (ITaskbarList3)
    public enum TaskbarProgressState
    {
        NoProgress = 0x0,
        Indeterminate = 0x1,
        Normal = 0x2,
        Error = 0x4,
        Paused = 0x8
    }

    [ComImport]
    [Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ITaskbarList3
    {
        [PreserveSig] int HrInit();
        [PreserveSig] int AddTab(IntPtr hwnd);
        [PreserveSig] int DeleteTab(IntPtr hwnd);
        [PreserveSig] int ActivateTab(IntPtr hwnd);
        [PreserveSig] int SetActiveAlt(IntPtr hwnd);
        [PreserveSig] int MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fFullscreen);
        [PreserveSig] int SetProgressValue(IntPtr hwnd, ulong ullCompleted, ulong ullTotal);
        [PreserveSig] int SetProgressState(IntPtr hwnd, TaskbarProgressState tbpFlags);
    }

    [ComImport]
    [Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
    [ClassInterface(ClassInterfaceType.None)]
    internal class CTaskbarList
    {
    }

    public static class TaskbarProgressHelper
    {
        private static ITaskbarList3 taskbarInstance = null;
        private static bool initAttempted = false;

        private static ITaskbarList3 Instance
        {
            get
            {
                if (!initAttempted)
                {
                    initAttempted = true;
                    try
                    {
                        taskbarInstance = (ITaskbarList3)new CTaskbarList();
                        taskbarInstance.HrInit();
                    }
                    catch
                    {
                        taskbarInstance = null;
                    }
                }
                return taskbarInstance;
            }
        }

        public static void SetState(IntPtr hwnd, TaskbarProgressState state)
        {
            try
            {
                if (Instance != null && hwnd != IntPtr.Zero)
                {
                    Instance.SetProgressState(hwnd, state);
                }
            }
            catch { }
        }

        public static void SetValue(IntPtr hwnd, ulong completed, ulong total)
        {
            try
            {
                if (Instance != null && hwnd != IntPtr.Zero)
                {
                    Instance.SetProgressValue(hwnd, completed, total);
                }
            }
            catch { }
        }
    }

    public static class ModernTypography
    {
        private static string cachedDisplayFamily = null;

        public static string DisplayFamily
        {
            get
            {
                if (cachedDisplayFamily != null) return cachedDisplayFamily;
                try
                {
                    foreach (FontFamily ff in FontFamily.Families)
                    {
                        if (ff.Name.Equals("Bahnschrift", StringComparison.OrdinalIgnoreCase))
                        {
                            cachedDisplayFamily = "Bahnschrift";
                            return cachedDisplayFamily;
                        }
                    }
                }
                catch { }
                cachedDisplayFamily = "Segoe UI";
                return cachedDisplayFamily;
            }
        }

        public static Font Display(float size, FontStyle style)
        {
            return new Font(DisplayFamily, size, style);
        }

        public static Font Ui(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style);
        }
    }

    public static class RoundedGdi
    {
        public static GraphicsPath CreateRoundRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (rect.Width <= 0f || rect.Height <= 0f) return path;

            float r = Math.Max(0f, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f));
            if (r < 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundRect(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            using (GraphicsPath path = CreateRoundRect(rect, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRoundRect(Graphics g, Pen pen, RectangleF rect, float radius)
        {
            using (GraphicsPath path = CreateRoundRect(rect, radius))
            {
                g.DrawPath(pen, path);
            }
        }
    }

    public class ThemePreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public bool IsDynamicCoverSync { get; set; }
        public Color BgWindow { get; set; }
        public Color BgTitle { get; set; }
        public Color BgSidebar { get; set; }
        public Color BgCard { get; set; }
        public Color BgInput { get; set; }
        public Color BorderColor { get; set; }
        public Color AccentPrimary { get; set; }
        public Color AccentPrimaryHover { get; set; }
        public Color AccentSecondary { get; set; }
        public Color AccentIce { get; set; }
        public Color AccentGreen { get; set; }
        public Color AccentAmber { get; set; }
        public Color TextPrimary { get; set; }
        public Color TextMuted { get; set; }
        public Color NavSelectedBg { get; set; }
        public Color NavHoverBg { get; set; }
        public Color BadgeBg { get; set; }
    }

    public class DownloadTaskItem
    {
        public string Name { get; set; }
        public double TotalBytes { get; set; }
        public double DownloadedBytes { get; set; }
        public string CrcHash { get; set; }
        public DateTime CompletedAt { get; set; }
        public Image CustomCover { get; set; }
        public int CoverSeed { get; set; }

        public DownloadTaskItem(string name, double totalBytes, int seed)
        {
            Name = name;
            TotalBytes = totalBytes;
            DownloadedBytes = 0;
            CoverSeed = seed;
            CrcHash = GenerateRandomHash(seed);
        }

        private static string GenerateRandomHash(int seed)
        {
            Random r = new Random(seed * 7919 + Environment.TickCount);
            return string.Format("{0:X8}", r.Next(0x10000000, 0x7FFFFFFF));
        }
    }

    public partial class MainForm : Form
    {
        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        // Active Dynamic Palette (Initialized to Vice Sunset)
        private Color BgWindow = Color.FromArgb(14, 17, 23);
        private Color BgTitle = Color.FromArgb(11, 13, 18);
        private Color BgSidebar = Color.FromArgb(17, 21, 29);
        private Color BgCard = Color.FromArgb(21, 26, 36);
        private Color BgInput = Color.FromArgb(13, 16, 23);
        private Color BorderColor = Color.FromArgb(38, 46, 62);
        private Color AccentBlue = Color.FromArgb(0, 122, 245);
        private Color AccentBlueHover = Color.FromArgb(25, 142, 255);
        private Color AccentCyan = Color.FromArgb(0, 204, 255);
        private Color AccentIce = Color.FromArgb(0, 191, 253);
        private Color AccentGreen = Color.FromArgb(34, 197, 94);
        private Color AccentAmber = Color.FromArgb(245, 158, 11);
        private Color TextPrimary = Color.FromArgb(244, 247, 252);
        private Color TextMuted = Color.FromArgb(138, 153, 175);
        private Color NavSelectedBg = Color.FromArgb(24, 42, 68);
        private Color NavHoverBg = Color.FromArgb(24, 30, 42);
        private Color BadgeBg = Color.FromArgb(16, 42, 58);

        private List<ThemePreset> themes = new List<ThemePreset>();
        private string activeThemeId = "vicesunset";
        private List<ThemeCardControl> themeCards = new List<ThemeCardControl>();

        // Simulation State (Completely Zeroed on Startup)
        private DownloadTaskItem activeItem;
        private List<DownloadTaskItem> queueItems = new List<DownloadTaskItem>();
        private List<DownloadTaskItem> completedItems = new List<DownloadTaskItem>();

        private double baseTargetSpeedMBs = 0.0;
        private double currentNetMBs = 0;
        private double currentDiskMBs = 0;
        private double currentBufferMB = 0;
        private double peakSpeedMBs = 0;
        private double speedSumMBs = 0;
        private long speedSamplesCount = 0;
        private double totalSessionDownloadedBytes = 0;

        // Bursty Chunk Delivery & Realism Phases
        private double pendingPacketBytes = 0;
        private double burstCooldownSec = 0;
        private double uiReadoutCooldownSec = 0;
        private double subFileCooldownSec = 0;

        private bool isDownloading = false;
        private bool isHandshaking = false;
        private double handshakeProgress = 0;
        private bool isPreAllocating = false;
        private double preAllocProgress = 0;
        private double rampUpFactor = 0;
        private bool isMergingChunks = false;
        private double mergeProgress = 0;
        private bool isVerifyingCrc = false;
        private double verifyProgress = 0;

        private bool isTurboOn = false;
        private double jitterLevel = 0.25;
        private int ispThrottleCounter = 0;
        private bool ispThrottlingActive = false;
        private int currentServerPingMs = 14;

        // Massive Multi-Engine & Package Stream Catalog (84 Distinct Entries + Shuffle Bag)
        private readonly string[] subFileTemplates = new string[]
        {
            // Rockstar RAGE & Open-World Archives
            "x64a.rpf [RAGE-VFS]",
            "x64w.rpf [World-Streaming]",
            "update2.rpf [DayOne-Patch]",
            "dlc_vice_beach_district.rpf",
            "levels_leonida_wetlands.rpf",
            "vehicles_exotic_superpack.rpf",
            "peds_4k_crowd_ai_rig.rpf",
            "radiostations_master_lossless.awc",
            "cutscenes_mocap_hdr.rpf",
            "navmesh_city_grid_08.bin",
            "weather_volumetric_cycles.rpf",
            "weapon_ballistics_phys.rpf",

            // Unreal Engine 5 (Nanite, Lumen, Chaos, World Partition)
            "pakchunk0-WindowsNoEditor.pak",
            "pakchunk1-NaniteVirtualGeo.ucas",
            "pakchunk2-LumenGlobalIllum.utoc",
            "pakchunk3-MetaHumanFacialRig.ucas",
            "pakchunk4-ChaosDestruction.pak",
            "pakchunk5-WorldPartition_Grid.utoc",
            "pakchunk6-NiagaraFluidVFX.ucas",
            "GlobalShaderCache-PCD3D_SM6.bin",
            "ShaderArchive-DX12_PSO.ushaderbytecode",
            "Landscape_Heightmap_16K.ucas",

            // Frostbite, RE Engine & REDengine Archives
            "cas_04.cas [Frostbite-Bundle]",
            "superbundle_stadium_crowd.sb",
            "layout_toc_manifest.toc",
            "re_chunk_000.pak.patch_002.pak",
            "re_raytracing_denoise.pak",
            "basegame_4_nightcity_geo.archive",
            "basegame_5_pathtracing_rt.archive",
            "memoryresident_core.archive",

            // Ultra-HD Textures, Ray Tracing & Rendering
            "textures_ultra_8k_bc7.bin",
            "pbr_surface_normalmaps.dds.pack",
            "raytracing_bvh_accel_struct.dat",
            "reflection_probes_cubemap_hdr.bin",
            "volumetric_fog_clouds_lut.bin",
            "foliage_wind_vertex_anim.pack",
            "skin_subsurface_scattering.tex",
            "shadow_cascade_atlas_4k.bin",
            "cinematics_hdr10_60fps.bk2",
            "intro_prerendered_4k.webm",

            // Audio, Spatial Sound & Multi-Language Banks
            "audio_english_atmos_7_1.bnk",
            "dialogue_campaign_master.pck",
            "sfx_engines_exhaust_dyno.wem.pack",
            "sfx_weapons_supersonic.bnk",
            "music_interactive_stems.bnk",
            "spatial_hrtf_reverb_ir.dat",
            "voiceover_lip_sync_phonemes.bin",
            "localization_multi28_utf8.loc",

            // DirectStorage, GPU Upscalers & Engine Binaries
            "dstorage_core_nvme_queue.dll",
            "d3d12_agility_sdk_1_614.bin",
            "nvngx_dlss_3_7_framegen.dll",
            "nvngx_dlssd_ray_reconstruct.dll",
            "amd_fidelityfx_fsr3_framegen.dll",
            "intel_xess_1_3_upscaler.dll",
            "PhysX3Gpu_x64_Release.dll",
            "HavokCloth_Simulation.bin",

            // Repacks, Installers & Compressed Volumes
            "fg-01.bin [LZMA2-Ultra]",
            "fg-02.bin [XTool-Precomp]",
            "fg-03.bin [SREP-Dedupe]",
            "fg-optional-4k-videos.bin",
            "setup-multi-01.arc [ZSTD-19]",
            "setup-multi-02.arc [LZ4-Turbo]",
            "data_compressed_depot.vol",
            "redist_vc2022_dx12_runtime.cab",
            "patch_v1.04_hotfix.xdelta",

            // Platform Depots, Anti-Cheat & Network Manifests
            "steam_depot_271590_manifest.vdf",
            "xbox_gdk_package_container.xvc",
            "psn_pkg_decrypted_layer0.pkg",
            "EasyAntiCheat_EOS_Runtime.pak",
            "BattlEye_Kernel_Module.bin",
            "telemetry_netcode_rollback.bin",
            "dedicated_server_tick128.pak",
            "matchmaking_elo_tables.dat",
            "cloud_save_sync_schema.json.bin",
            "drm_ticket_sha256_verified.lic",
            "modloader_script_hook_v.asi.pack",
            "user_custom_shaders_reshade.fx.bin"
        };

        private readonly string[] streamProtocolTags = new string[]
        {
            "HTTP/3 QUIC • 32 Sockets",
            "TLS 1.3 AES-256 • DirectStorage",
            "CDN Edge HIT • Zero-Copy I/O",
            "Multi-Stream • Pipeline Active",
            "ZSTD Decompress • NVMe Queue",
            "TCP BBRv3 • 32 Parallel Threads",
            "Chunk Checksum • Ring Buffer OK"
        };

        private List<int> shuffledStreamBag = new List<int>();
        private int lastStreamIndex = -1;

        private DateTime lastTick;
        private int graphTickCounter = 0;
        private Random rng = new Random();
        private string currentTab = "Active";

        // System Tray Notification
        private NotifyIcon trayIcon;

        // Top & Sidebar Containers
        private Panel titleBar;
        private Label lblTitle;
        private Button btnClose;
        private Button btnMin;
        private Button btnMax;
        private Panel sidebar;
        private Panel sidebarSep;
        private RoundedCardPanel serverBox;
        private Label lblSrvTitle;
        private Label lblSidePresets;
        private List<ModernButton> sidebarPresetButtons = new List<ModernButton>();

        // Sidebar Navigation
        private List<SidebarNavButton> navButtons = new List<SidebarNavButton>();
        private SidebarNavButton navActive;
        private SidebarNavButton navQueue;
        private SidebarNavButton navCompleted;
        private SidebarNavButton navTurbo;
        private SidebarNavButton navCdn;
        private SidebarNavButton navConfig;
        private SidebarNavButton navAnalytics;
        private SidebarNavButton navCustom;
        private SidebarNavButton navThemes;
        private ComboBox cmbServer;
        private Label lblServerPing;

        // View Containers
        private Panel pnlMainContainer;
        private Panel pnlActiveView;
        private Panel pnlCustomView;
        private Panel pnlThemesView;
        private Panel pnlSecondaryView;
        private Label lblSecondaryHeader;
        private ListBox lstSecondaryItems;
        private ModernButton btnSecondaryAction1;
        private ModernButton btnSecondaryAction2;

        // Active View Controls
        private RoundedCardPanel heroCard;
        private RoundedCardPanel graphCard;
        private RoundedCardPanel threadsCard;
        private RoundedCardPanel queueBar;
        private Label lblGraphHdr;
        private Label lblLegend;
        private Label lblThreadsTitle;
        private Label lblArrow;
        private List<Label> metricTitleLabels = new List<Label>();

        private CoverArtBox picGameCover;
        private Label lblHeroTitle;
        private Label lblSubFileStream;
        private Label lblHeroSizeProgress;
        private RoundedBadgeLabel lblStatusBadge;
        private Label lblPercentBig;
        private Label lblEtaSmall;
        private SegmentedProgressBar mainProgressBar;
        private ThreadVisualizer threadVisualizer;
        private MultiTelemetryGraph telemetryGraph;

        // 6 Telemetry Metrics
        private Label lblValDownloaded;
        private Label lblValNetSpeed;
        private Label lblValDiskWrite;
        private Label lblValPeakSpeed;
        private Label lblValAvgSpeed;
        private Label lblValBuffer;

        // Custom Tab Controls
        private List<RoundedCardPanel> customCards = new List<RoundedCardPanel>();
        private List<Label> customSmallLabels = new List<Label>();
        private List<Label> customJitterLabels = new List<Label>();
        private List<ModernButton> customSpeedPills = new List<ModernButton>();
        private Label lblCustomHeader;
        private Label lblCustomSubHeader;
        private RoundedTextBox txtCustomName;
        private RoundedTextBox txtCustomSize;
        private ComboBox cmbSizeUnit;
        private RoundedTextBox txtCustomSpeed;
        private ModernSlider sliderSpeed;
        private Label lblSliderSpeedReadout;
        private ModernSlider sliderJitter;
        private ModernButton btnSelectCover;
        private ModernButton btnClearCover;
        private ModernButton btnCustomDone;
        private ModernButton btnCustomClearAll;
        private Label lblDevCreditCustom;

        // Checkboxes
        private CheckBox chkPlaySound;
        private CheckBox chkAutoShutdown;
        private CheckBox chkVerifyCrc;
        private CheckBox chkIspThrottle;

        // Themes Tab Controls
        private Label lblThemesHeader;
        private Label lblThemesSubHeader;
        private Label lblDevCreditThemes;

        // Queue Strip & Bottom Buttons
        private Label lblUpcomingQueue;
        private ModernButton btnPauseResume;
        private ModernButton btnTurboToggle;
        private ModernButton btnReset;
        private ModernButton btnInstantComplete;
        private ModernButton btnAddDownload;

        private Timer simTimer;

        public MainForm()
        {
            this.Text = "DOWNLOAD MANAGER V9.2";
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            this.Size = new Size(1160, 776);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = BgWindow;
            this.DoubleBuffered = true;

            InitializeThemes();
            this.BackColor = BgWindow;
            InitializeTrayIcon();
            InitializeEmptyState();
            BuildLayout();
            var startTheme = themes.Find(t => t.Id == activeThemeId);
            if (startTheme != null) ApplyTheme(startTheme);
            this.BackColor = BgWindow;
            this.Invalidate(true);
            StartSimulation();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeWindowEffects.ApplyRoundedWindowAndShadow(this.Handle);
            TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.NoProgress);
        }

        private void InitializeThemes()
        {
            themes.Add(new ThemePreset
            {
                Id = "midnight",
                Name = "Midnight Blue",
                Subtitle = "Epic Launcher Dark — Deep navy slate with electric blue & cyan accents",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(14, 17, 23),
                BgTitle = Color.FromArgb(11, 13, 18),
                BgSidebar = Color.FromArgb(17, 21, 29),
                BgCard = Color.FromArgb(21, 26, 36),
                BgInput = Color.FromArgb(13, 16, 23),
                BorderColor = Color.FromArgb(38, 46, 62),
                AccentPrimary = Color.FromArgb(0, 122, 245),
                AccentPrimaryHover = Color.FromArgb(25, 142, 255),
                AccentSecondary = Color.FromArgb(0, 204, 255),
                AccentIce = Color.FromArgb(0, 191, 253),
                AccentGreen = Color.FromArgb(34, 197, 94),
                AccentAmber = Color.FromArgb(245, 158, 11),
                TextPrimary = Color.FromArgb(244, 247, 252),
                TextMuted = Color.FromArgb(138, 153, 175),
                NavSelectedBg = Color.FromArgb(24, 42, 68),
                NavHoverBg = Color.FromArgb(24, 30, 42),
                BadgeBg = Color.FromArgb(16, 42, 58)
            });

            themes.Add(new ThemePreset
            {
                Id = "emerald",
                Name = "Emerald Stealth",
                Subtitle = "Matte Carbon & Matrix Green — Clean tactical dark mode",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(11, 16, 14),
                BgTitle = Color.FromArgb(8, 12, 10),
                BgSidebar = Color.FromArgb(14, 21, 18),
                BgCard = Color.FromArgb(18, 27, 23),
                BgInput = Color.FromArgb(11, 17, 14),
                BorderColor = Color.FromArgb(34, 52, 44),
                AccentPrimary = Color.FromArgb(16, 185, 129),
                AccentPrimaryHover = Color.FromArgb(32, 205, 146),
                AccentSecondary = Color.FromArgb(52, 211, 153),
                AccentIce = Color.FromArgb(110, 231, 183),
                AccentGreen = Color.FromArgb(56, 189, 248),
                AccentAmber = Color.FromArgb(245, 158, 11),
                TextPrimary = Color.FromArgb(242, 250, 246),
                TextMuted = Color.FromArgb(134, 162, 149),
                NavSelectedBg = Color.FromArgb(20, 52, 40),
                NavHoverBg = Color.FromArgb(22, 36, 30),
                BadgeBg = Color.FromArgb(16, 48, 38)
            });

            themes.Add(new ThemePreset
            {
                Id = "crimson",
                Name = "Crimson Obsidian",
                Subtitle = "ROG Republic — Dark obsidian charcoal with crimson red highlights",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(17, 12, 14),
                BgTitle = Color.FromArgb(13, 9, 11),
                BgSidebar = Color.FromArgb(22, 16, 19),
                BgCard = Color.FromArgb(28, 20, 24),
                BgInput = Color.FromArgb(16, 11, 13),
                BorderColor = Color.FromArgb(56, 38, 45),
                AccentPrimary = Color.FromArgb(225, 29, 72),
                AccentPrimaryHover = Color.FromArgb(244, 50, 92),
                AccentSecondary = Color.FromArgb(251, 113, 133),
                AccentIce = Color.FromArgb(253, 164, 175),
                AccentGreen = Color.FromArgb(52, 211, 153),
                AccentAmber = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(252, 244, 246),
                TextMuted = Color.FromArgb(172, 142, 150),
                NavSelectedBg = Color.FromArgb(58, 22, 34),
                NavHoverBg = Color.FromArgb(38, 24, 30),
                BadgeBg = Color.FromArgb(54, 20, 32)
            });

            themes.Add(new ThemePreset
            {
                Id = "violet",
                Name = "Cyber Violet",
                Subtitle = "Modern Neon Dark — Deep indigo base with electric violet & lavender",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(14, 12, 24),
                BgTitle = Color.FromArgb(10, 9, 18),
                BgSidebar = Color.FromArgb(18, 16, 31),
                BgCard = Color.FromArgb(24, 21, 41),
                BgInput = Color.FromArgb(14, 12, 25),
                BorderColor = Color.FromArgb(46, 41, 74),
                AccentPrimary = Color.FromArgb(124, 58, 237),
                AccentPrimaryHover = Color.FromArgb(142, 78, 250),
                AccentSecondary = Color.FromArgb(192, 132, 252),
                AccentIce = Color.FromArgb(216, 180, 254),
                AccentGreen = Color.FromArgb(52, 211, 153),
                AccentAmber = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(246, 244, 255),
                TextMuted = Color.FromArgb(150, 144, 182),
                NavSelectedBg = Color.FromArgb(42, 30, 74),
                NavHoverBg = Color.FromArgb(30, 26, 52),
                BadgeBg = Color.FromArgb(38, 26, 68)
            });

            // 4 NEW THEMES (Total 8 Themes)
            themes.Add(new ThemePreset
            {
                Id = "vicesunset",
                Name = "Vice Sunset",
                Subtitle = "Leonida Twilight — Deep plum dark with neon magenta & warm sunset orange",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(18, 10, 26),
                BgTitle = Color.FromArgb(13, 7, 19),
                BgSidebar = Color.FromArgb(23, 13, 33),
                BgCard = Color.FromArgb(31, 18, 44),
                BgInput = Color.FromArgb(17, 9, 25),
                BorderColor = Color.FromArgb(62, 34, 86),
                AccentPrimary = Color.FromArgb(255, 42, 133),
                AccentPrimaryHover = Color.FromArgb(255, 72, 152),
                AccentSecondary = Color.FromArgb(255, 140, 66),
                AccentIce = Color.FromArgb(253, 186, 116),
                AccentGreen = Color.FromArgb(52, 211, 153),
                AccentAmber = Color.FromArgb(250, 204, 21),
                TextPrimary = Color.FromArgb(253, 244, 252),
                TextMuted = Color.FromArgb(184, 152, 204),
                NavSelectedBg = Color.FromArgb(64, 24, 68),
                NavHoverBg = Color.FromArgb(42, 22, 56),
                BadgeBg = Color.FromArgb(58, 22, 62)
            });

            themes.Add(new ThemePreset
            {
                Id = "solargold",
                Name = "Solar Gold",
                Subtitle = "Carbon Luxury — Pitch obsidian with 24K gold & warm amber accents",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(15, 14, 11),
                BgTitle = Color.FromArgb(11, 10, 8),
                BgSidebar = Color.FromArgb(20, 18, 14),
                BgCard = Color.FromArgb(27, 24, 19),
                BgInput = Color.FromArgb(14, 13, 10),
                BorderColor = Color.FromArgb(56, 49, 36),
                AccentPrimary = Color.FromArgb(234, 179, 8),
                AccentPrimaryHover = Color.FromArgb(250, 204, 21),
                AccentSecondary = Color.FromArgb(251, 191, 36),
                AccentIce = Color.FromArgb(254, 240, 138),
                AccentGreen = Color.FromArgb(74, 222, 128),
                AccentAmber = Color.FromArgb(249, 115, 22),
                TextPrimary = Color.FromArgb(252, 250, 242),
                TextMuted = Color.FromArgb(172, 162, 140),
                NavSelectedBg = Color.FromArgb(58, 48, 22),
                NavHoverBg = Color.FromArgb(38, 34, 24),
                BadgeBg = Color.FromArgb(52, 43, 19)
            });

            themes.Add(new ThemePreset
            {
                Id = "arcticice",
                Name = "Arctic Ice",
                Subtitle = "Glacial Slate — Deep frost navy with crisp sky cyan & ice white",
                IsDynamicCoverSync = false,
                BgWindow = Color.FromArgb(11, 18, 26),
                BgTitle = Color.FromArgb(8, 14, 20),
                BgSidebar = Color.FromArgb(14, 23, 33),
                BgCard = Color.FromArgb(19, 31, 44),
                BgInput = Color.FromArgb(11, 18, 26),
                BorderColor = Color.FromArgb(36, 58, 82),
                AccentPrimary = Color.FromArgb(14, 165, 233),
                AccentPrimaryHover = Color.FromArgb(56, 189, 248),
                AccentSecondary = Color.FromArgb(125, 211, 252),
                AccentIce = Color.FromArgb(224, 242, 254),
                AccentGreen = Color.FromArgb(45, 212, 191),
                AccentAmber = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(240, 249, 255),
                TextMuted = Color.FromArgb(142, 172, 198),
                NavSelectedBg = Color.FromArgb(20, 48, 72),
                NavHoverBg = Color.FromArgb(22, 38, 54),
                BadgeBg = Color.FromArgb(18, 44, 66)
            });

            themes.Add(new ThemePreset
            {
                Id = "chameleon",
                Name = "Chameleon Cover-Sync",
                Subtitle = "Adaptive Engine — Automatically extracts & syncs UI colors from active cover art",
                IsDynamicCoverSync = true,
                BgWindow = Color.FromArgb(17, 13, 21),
                BgTitle = Color.FromArgb(13, 10, 16),
                BgSidebar = Color.FromArgb(22, 17, 27),
                BgCard = Color.FromArgb(29, 22, 36),
                BgInput = Color.FromArgb(16, 12, 20),
                BorderColor = Color.FromArgb(58, 44, 72),
                AccentPrimary = Color.FromArgb(215, 55, 135),
                AccentPrimaryHover = Color.FromArgb(236, 75, 155),
                AccentSecondary = Color.FromArgb(244, 114, 182),
                AccentIce = Color.FromArgb(251, 207, 232),
                AccentGreen = Color.FromArgb(52, 211, 153),
                AccentAmber = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(250, 245, 255),
                TextMuted = Color.FromArgb(172, 154, 186),
                NavSelectedBg = Color.FromArgb(56, 26, 54),
                NavHoverBg = Color.FromArgb(38, 26, 44),
                BadgeBg = Color.FromArgb(50, 24, 48)
            });
        }

        private static int ClampByte(double val)
        {
            if (val < 0) return 0;
            if (val > 255) return 255;
            return (int)Math.Round(val);
        }

        private static Color BlendColor(Color baseDark, Color tint, double ratio)
        {
            return Color.FromArgb(
                ClampByte(baseDark.R * (1.0 - ratio) + tint.R * ratio),
                ClampByte(baseDark.G * (1.0 - ratio) + tint.G * ratio),
                ClampByte(baseDark.B * (1.0 - ratio) + tint.B * ratio));
        }

        private void SyncChameleonPresetWithCover(Color dom)
        {
            ThemePreset cham = null;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].IsDynamicCoverSync)
                {
                    cham = themes[i];
                    break;
                }
            }
            if (cham == null) return;

            Color pureDark = Color.FromArgb(11, 12, 16);
            cham.BgWindow = BlendColor(pureDark, dom, 0.07);
            cham.BgTitle = BlendColor(Color.FromArgb(8, 9, 12), dom, 0.06);
            cham.BgSidebar = BlendColor(pureDark, dom, 0.10);
            cham.BgCard = BlendColor(Color.FromArgb(16, 18, 24), dom, 0.14);
            cham.BgInput = BlendColor(Color.FromArgb(10, 11, 15), dom, 0.08);
            cham.BorderColor = BlendColor(Color.FromArgb(34, 38, 48), dom, 0.28);

            cham.AccentPrimary = Color.FromArgb(
                ClampByte(Math.Max((int)dom.R, 45)),
                ClampByte(Math.Max((int)dom.G, 45)),
                ClampByte(Math.Max((int)dom.B, 45)));
            cham.AccentPrimaryHover = BlendColor(cham.AccentPrimary, Color.White, 0.18);
            cham.AccentSecondary = BlendColor(cham.AccentPrimary, Color.White, 0.35);
            cham.AccentIce = BlendColor(cham.AccentPrimary, Color.White, 0.58);
            cham.NavSelectedBg = BlendColor(cham.BgCard, dom, 0.30);
            cham.NavHoverBg = BlendColor(cham.BgCard, dom, 0.16);
            cham.BadgeBg = BlendColor(cham.BgCard, dom, 0.26);

            for (int i = 0; i < themeCards.Count; i++)
            {
                if (themeCards[i].Preset.IsDynamicCoverSync)
                {
                    themeCards[i].Invalidate();
                }
            }
        }

        private string GetNextSurpriseStreamLine()
        {
            if (shuffledStreamBag.Count == 0)
            {
                for (int i = 0; i < subFileTemplates.Length; i++)
                {
                    shuffledStreamBag.Add(i);
                }
                for (int i = shuffledStreamBag.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    int tmp = shuffledStreamBag[i];
                    shuffledStreamBag[i] = shuffledStreamBag[j];
                    shuffledStreamBag[j] = tmp;
                }
                if (shuffledStreamBag.Count > 1 && shuffledStreamBag[shuffledStreamBag.Count - 1] == lastStreamIndex)
                {
                    int swapIdx = rng.Next(0, shuffledStreamBag.Count - 1);
                    int tmp = shuffledStreamBag[shuffledStreamBag.Count - 1];
                    shuffledStreamBag[shuffledStreamBag.Count - 1] = shuffledStreamBag[swapIdx];
                    shuffledStreamBag[swapIdx] = tmp;
                }
            }

            int pickIdx = shuffledStreamBag[shuffledStreamBag.Count - 1];
            shuffledStreamBag.RemoveAt(shuffledStreamBag.Count - 1);
            lastStreamIndex = pickIdx;

            string fileTemplate = subFileTemplates[pickIdx];
            string protoTag = streamProtocolTags[rng.Next(streamProtocolTags.Length)];
            int sectorNum = rng.Next(1024, 65530);
            return string.Format("Stream: {0}  •  seg_{1:X4}  •  {2}", fileTemplate, sectorNum, protoTag);
        }

        private void InitializeTrayIcon()
        {
            trayIcon = new NotifyIcon();
            trayIcon.Icon = this.Icon != null ? this.Icon : SystemIcons.Application;
            trayIcon.Text = "Download Manager V9.2 — by Marwan";
            trayIcon.Visible = true;
            trayIcon.Click += delegate
            {
                if (this.WindowState == FormWindowState.Minimized)
                {
                    this.WindowState = FormWindowState.Normal;
                }
                this.Activate();
            };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.NoProgress);
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            base.OnFormClosing(e);
        }

        private void InitializeEmptyState()
        {
            activeItem = new DownloadTaskItem("No Active Download", 0, 1);
            activeItem.DownloadedBytes = 0;
            pendingPacketBytes = 0;
        }

        private void BuildLayout()
        {
            // 1. Top Title Bar
            titleBar = new Panel();
            titleBar.Dock = DockStyle.Top;
            titleBar.Height = 38;
            titleBar.BackColor = BgTitle;
            titleBar.MouseDown += TitleBar_MouseDown;
            this.Controls.Add(titleBar);

            lblTitle = new Label();
            lblTitle.Text = "DOWNLOAD MANAGER V9.2";
            lblTitle.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            lblTitle.ForeColor = TextPrimary;
            lblTitle.BackColor = BgTitle;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 10);
            lblTitle.MouseDown += TitleBar_MouseDown;
            titleBar.Controls.Add(lblTitle);

            btnClose = CreateTitleButton("✕", Color.FromArgb(220, 38, 38));
            btnClose.Location = new Point(this.Width - 44, 0);
            btnClose.Click += delegate { this.Close(); };
            titleBar.Controls.Add(btnClose);

            btnMax = CreateTitleButton("\u25A1", Color.FromArgb(32, 39, 52));
            btnMax.Location = new Point(this.Width - 88, 0);
            btnMax.Click += delegate
            {
                if (this.WindowState == FormWindowState.Normal)
                {
                    this.MaximizedBounds = Screen.FromHandle(this.Handle).WorkingArea;
                    this.WindowState = FormWindowState.Maximized;
                    btnMax.Text = "\u2750";
                }
                else
                {
                    this.WindowState = FormWindowState.Normal;
                    btnMax.Text = "\u25A1";
                }
            };
            titleBar.Controls.Add(btnMax);

            btnMin = CreateTitleButton("—", Color.FromArgb(32, 39, 52));
            btnMin.Location = new Point(this.Width - 132, 0);
            btnMin.Click += delegate { this.WindowState = FormWindowState.Minimized; };
            titleBar.Controls.Add(btnMin);

int lastGraphInnerW = 0;
            this.Resize += delegate
            {
                if (titleBar != null) titleBar.Width = this.ClientSize.Width;
                if (btnClose != null) btnClose.Left = this.ClientSize.Width - 44;
                if (btnMax != null)
                {
                    btnMax.Left = this.ClientSize.Width - 88;
                    btnMax.Text = (this.WindowState == FormWindowState.Maximized) ? "\u2750" : "\u25A1";
                }
                if (btnMin != null) btnMin.Left = this.ClientSize.Width - 132;
                if (sidebar != null) sidebar.Height = this.ClientSize.Height - 38;

                if (pnlMainContainer != null)
                    pnlMainContainer.Size = new Size(this.ClientSize.Width - 195, this.ClientSize.Height - 38);

                if (pnlMainContainer != null && heroCard != null && graphCard != null)
                {
                    int padX = 16;
                    int cardW = pnlMainContainer.Width - (padX * 2);

                    heroCard.Width = cardW;
                    if (lblHeroTitle != null) lblHeroTitle.Width = cardW - 285;
                    if (lblSubFileStream != null) lblSubFileStream.Width = cardW - 285;
                    if (lblPercentBig != null) lblPercentBig.Left = cardW - 172;
                    if (lblEtaSmall != null) lblEtaSmall.Left = cardW - 172;
                    if (mainProgressBar != null) mainProgressBar.Width = cardW - 122;

                    graphCard.Width = cardW;
                    if (lblLegend != null) lblLegend.Left = cardW - 285;
                    if (telemetryGraph != null)
                    {
                        if (lastGraphInnerW == 0) lastGraphInnerW = telemetryGraph.Width;
                        telemetryGraph.Width = cardW - 28;
                    }

                    int newColW = (cardW - 28) / 6;
                    int oldColW = Math.Max(1, lastGraphInnerW / 6);
                    int[] colOffsets = new int[] { 0, 22, 16, 10, 4, 0 };
                    foreach (Control gc in graphCard.Controls)
                    {
                        if (gc is Label && gc.Top >= 265)
                        {
                            int idx = Math.Min(5, Math.Max(0, (gc.Left - 14) / oldColW));
                            gc.Left = 14 + newColW * idx + colOffsets[idx];
                            gc.Width = (idx == 0) ? newColW + 25 : (idx == 5 ? newColW - 4 : newColW);
                        }
                    }
                    lastGraphInnerW = cardW - 28;

                    if (threadsCard != null) threadsCard.Width = cardW;
                    if (threadVisualizer != null) threadVisualizer.Width = cardW - 28;

                    if (queueBar != null) queueBar.Width = cardW;
                    if (lblArrow != null) lblArrow.Left = cardW - 24;

                    int gap = 12;
                    int availW = cardW - (gap * 4);
                    int w1 = (int)(availW * 0.223);
                    int w2 = (int)(availW * 0.217);
                    int w3 = (int)(availW * 0.137);
                    int w4 = (int)(availW * 0.217);
                    int w5 = availW - (w1 + w2 + w3 + w4);

                    if (btnPauseResume != null) { btnPauseResume.Left = padX; btnPauseResume.Width = w1; }
                    if (btnTurboToggle != null) { btnTurboToggle.Left = padX + w1 + gap; btnTurboToggle.Width = w2; }
                    if (btnReset != null) { btnReset.Left = padX + w1 + w2 + (gap * 2); btnReset.Width = w3; }
                    if (btnInstantComplete != null) { btnInstantComplete.Left = padX + w1 + w2 + w3 + (gap * 3); btnInstantComplete.Width = w4; }
                    if (btnAddDownload != null) { btnAddDownload.Left = padX + w1 + w2 + w3 + w4 + (gap * 4); btnAddDownload.Width = w5; }

                    if (btnPauseResume != null)
                    {
                        int newBtnY = Math.Max(646, pnlMainContainer.Height - 64);
                        int deltaY = newBtnY - btnPauseResume.Top;
                        if (deltaY != 0)
                        {
                            graphCard.Height += deltaY;
                            if (telemetryGraph != null) telemetryGraph.Height += deltaY;
                            foreach (Control gc in graphCard.Controls)
                            {
                                if (gc is Label && gc.Top >= 265)
                                    gc.Top += deltaY;
                            }
                            if (threadsCard != null) threadsCard.Top += deltaY;
                            if (queueBar != null) queueBar.Top += deltaY;
                            btnPauseResume.Top += deltaY;
                            if (btnTurboToggle != null) btnTurboToggle.Top += deltaY;
                            if (btnReset != null) btnReset.Top += deltaY;
                            if (btnAddDownload != null) btnAddDownload.Top += deltaY;
                            if (btnInstantComplete != null) btnInstantComplete.Top += deltaY;
                        }
                    }

                    if (pnlActiveView != null) pnlActiveView.Invalidate(true);
                }

                if (pnlMainContainer != null && customCards != null && customCards.Count >= 3)
                {
                    int cPadX = 20;
                    int cCardW = pnlMainContainer.Width - (cPadX * 2);

                    for (int i = 0; i < customCards.Count; i++)
                    {
                        customCards[i].Width = cCardW;
                    }

                    if (txtCustomSpeed != null) txtCustomSpeed.Width = Math.Max(140, cCardW - 758);
                    if (sliderJitter != null) sliderJitter.Width = Math.Max(160, cCardW - 532);

                    int jSpan = Math.Max(60, (cCardW - 532) / 3);
                    for (int i = 0; i < customJitterLabels.Count; i++)
                    {
                        customJitterLabels[i].Left = 516 + i * jSpan - (i == 3 ? 38 : (i > 0 ? 25 : 0));
                    }

                    int chkSpan = (cCardW - 32) / 4;
                    if (chkPlaySound != null) chkPlaySound.Left = 16;
                    if (chkAutoShutdown != null) chkAutoShutdown.Left = 16 + chkSpan;
                    if (chkVerifyCrc != null) chkVerifyCrc.Left = 16 + chkSpan * 2;
                    if (chkIspThrottle != null) chkIspThrottle.Left = 16 + chkSpan * 3;

                    int cBtnY = Math.Max(646, pnlMainContainer.Height - 64);
                    if (btnCustomDone != null) btnCustomDone.Top = cBtnY;
                    if (btnCustomClearAll != null) btnCustomClearAll.Top = cBtnY;
                    if (lblDevCreditCustom != null)
                    {
                        lblDevCreditCustom.Left = cPadX + cCardW - 340;
                        lblDevCreditCustom.Top = cBtnY + 12;
                    }

                    if (pnlCustomView != null) pnlCustomView.Invalidate(true);
                }

                if (pnlMainContainer != null && themeCards != null && themeCards.Count > 0)
                {
                    int tPadX = 20;
                    int tTotalW = pnlMainContainer.Width - (tPadX * 2);
                    int tCardW = (tTotalW - 20) / 2;
                    int tAvailH = Math.Max(560, pnlMainContainer.Height - 125);
                    int tCardH = Math.Min(155, Math.Max(132, (tAvailH - 36) / 4));

                    for (int i = 0; i < themeCards.Count; i++)
                    {
                        int col = i % 2;
                        int row = i / 2;
                        themeCards[i].Size = new Size(tCardW, tCardH);
                        themeCards[i].Location = new Point(tPadX + col * (tCardW + 20), 68 + row * (tCardH + 12));
                    }

                    if (lblDevCreditThemes != null)
                    {
                        lblDevCreditThemes.Left = tPadX + tTotalW - 360;
                        lblDevCreditThemes.Top = Math.Max(658, pnlMainContainer.Height - 52);
                    }

                    if (pnlThemesView != null) pnlThemesView.Invalidate(true);
                }

                if (pnlMainContainer != null && lstSecondaryItems != null)
                {
                    lstSecondaryItems.Size = new Size(pnlMainContainer.Width - 40, Math.Max(560, pnlMainContainer.Height - 150));
                    int sBtnY = Math.Max(640, pnlMainContainer.Height - 70);
                    if (btnSecondaryAction1 != null) btnSecondaryAction1.Top = sBtnY;
                    if (btnSecondaryAction2 != null) btnSecondaryAction2.Top = sBtnY;
                    if (pnlSecondaryView != null) pnlSecondaryView.Invalidate(true);
                }

                ResizeLibraryAndAchievementsLayout();
                if (currentTab == "Achievements") RebuildAchievementsGrid();
            };

            // 2. Left Sidebar
            sidebar = new Panel();
            sidebar.Location = new Point(0, 38);
            sidebar.Size = new Size(195, this.Height - 38);
            sidebar.BackColor = BgSidebar;
            sidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(BorderColor, 1))
                {
                    e.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };
            this.Controls.Add(sidebar);

            int navY = 10;
            navActive = AddNavButton(sidebar, "↓   Active (0)", true, ref navY, delegate { SwitchTab("Active"); });
            navQueue = AddNavButton(sidebar, "⏳  Queue (0)", false, ref navY, delegate { SwitchTab("Queue"); });
            navCompleted = AddNavButton(sidebar, "✓   Completed (0)", false, ref navY, delegate { SwitchTab("Completed"); });

            sidebarSep = new Panel();
            sidebarSep.Location = new Point(14, navY + 4);
            sidebarSep.Size = new Size(167, 1);
            sidebarSep.BackColor = BorderColor;
            sidebar.Controls.Add(sidebarSep);
            navY += 12;

            navTurbo = AddNavButton(sidebar, "⚡  Turbo Boosters", false, ref navY, delegate { ToggleTurboMode(); });
            navCdn = AddNavButton(sidebar, "🌐  CDN Servers", false, ref navY, delegate { cmbServer.DroppedDown = true; });
            navConfig = AddNavButton(sidebar, "⚙   Sandbox Config", false, ref navY, delegate { SwitchTab("Custom"); txtCustomName.Focus(); });
            navAnalytics = AddNavButton(sidebar, "📊  Analytics", false, ref navY, delegate { SwitchTab("Analytics"); });
            navCustom = AddNavButton(sidebar, "≡   Custom", false, ref navY, delegate { SwitchTab("Custom"); });
            navThemes = AddNavButton(sidebar, "◐   Themes (8)", false, ref navY, delegate { SwitchTab("Themes"); });
            navLibrary = AddNavButton(sidebar, "\uD83C\uDFAE  Library (103)", false, ref navY, delegate { SwitchTab("Library"); });
            navAchievements = AddNavButton(sidebar, "\uD83C\uDFC6  Achievements", false, ref navY, delegate { SwitchTab("Achievements"); });

            // Server Widget in Sidebar (Rounded Card)
            serverBox = CreateCard(12, navY + 8, 171, 76, BgSidebar, 8f);
            sidebar.Controls.Add(serverBox);

            lblSrvTitle = new Label();
            lblSrvTitle.Text = "SERVER NODE";
            lblSrvTitle.Font = ModernTypography.Display(7.5f, FontStyle.Bold);
            lblSrvTitle.ForeColor = TextMuted;
            lblSrvTitle.BackColor = BgCard;
            lblSrvTitle.AutoSize = true;
            lblSrvTitle.Location = new Point(10, 7);
            serverBox.Controls.Add(lblSrvTitle);

            cmbServer = new ComboBox();
            cmbServer.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbServer.Items.AddRange(new object[]
            {
                "Frankfurt #2",
                "Cairo Edge #1",
                "London Cloud #4",
                "New York Core #1",
                "Tokyo Fiber #3"
            });
            cmbServer.SelectedIndex = 0;
            cmbServer.Font = ModernTypography.Ui(8.5f, FontStyle.Bold);
            cmbServer.BackColor = BgInput;
            cmbServer.ForeColor = TextPrimary;
            cmbServer.FlatStyle = FlatStyle.Flat;
            cmbServer.Location = new Point(10, 24);
            cmbServer.Size = new Size(151, 24);
            cmbServer.SelectedIndexChanged += delegate
            {
                int[] pings = new int[] { 14, 6, 28, 88, 142 };
                currentServerPingMs = pings[cmbServer.SelectedIndex];
                lblServerPing.Text = string.Format("● Connected ({0}ms)", currentServerPingMs);
            };
            serverBox.Controls.Add(cmbServer);

            lblServerPing = new Label();
            lblServerPing.Text = "● Connected (14ms)";
            lblServerPing.Font = ModernTypography.Ui(7.5f, FontStyle.Regular);
            lblServerPing.ForeColor = AccentGreen;
            lblServerPing.BackColor = BgCard;
            lblServerPing.AutoSize = true;
            lblServerPing.Location = new Point(10, 53);
            serverBox.Controls.Add(lblServerPing);

            // Speed Preset Quick-Buttons in Sidebar
            int presetsTopY = serverBox.Bottom + 12;
            lblSidePresets = new Label();
            lblSidePresets.Text = "SPEED PRESETS";
            lblSidePresets.Font = ModernTypography.Display(7.5f, FontStyle.Bold);
            lblSidePresets.ForeColor = TextMuted;
            lblSidePresets.BackColor = BgSidebar;
            lblSidePresets.AutoSize = true;
            lblSidePresets.Location = new Point(12, presetsTopY);
            sidebar.Controls.Add(lblSidePresets);

            string[] sideNames = new string[]
            {
                "56K Dial-up", "ADSL 4MB",
                "Fiber 100M", "1 Gbps Gigabit",
                "10 Gbps Fiber", "Infinite Mode"
            };
            double[] sideSpeeds = new double[]
            {
                0.05, 0.5,
                12.5, 125.0,
                1250.0, 5000.0
            };

            for (int i = 0; i < sideNames.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                double spd = sideSpeeds[i];
                ModernButton b = new ModernButton();
                b.Text = sideNames[i];
                b.Size = new Size(82, 34);
                b.Location = new Point(12 + col * 89, presetsTopY + 20 + row * 40);
                b.ParentColor = BgSidebar;
                b.BaseColor = BgCard;
                b.HoverColor = AccentBlue;
                b.BorderColor = BorderColor;
                b.CornerRadius = 7f;
                b.Font = ModernTypography.Ui(7.5f, FontStyle.Bold);
                b.Click += delegate { SetTargetSpeed(spd); };
                sidebar.Controls.Add(b);
                sidebarPresetButtons.Add(b);
            }

            // 3. Main Content Area
            pnlMainContainer = new Panel();
            pnlMainContainer.Location = new Point(195, 38);
            pnlMainContainer.Size = new Size(this.Width - 195, this.Height - 38);
            pnlMainContainer.BackColor = BgWindow;
            this.Controls.Add(pnlMainContainer);

            BuildActiveDashboard();
            BuildCustomTabView();
            BuildThemesTabView();
            BuildSecondaryView();
            BuildLibraryAndAchievementsViews();
            UpdateSidebarCounts();
        }

        // CLEAN ACTIVE DASHBOARD (WITH AMBIENT COVER GLOW + SPECULAR PROGRESS + INTERACTIVE GRAPH)
        private void BuildActiveDashboard()
        {
            pnlActiveView = new Panel();
            pnlActiveView.Dock = DockStyle.Fill;
            pnlActiveView.BackColor = BgWindow;
            pnlMainContainer.Controls.Add(pnlActiveView);

            int padX = 16;
            int cardW = pnlMainContainer.Width - (padX * 2);

            // CARD 1: HERO DOWNLOAD CARD (WITH AMBIENT COVER GLOW)
            heroCard = CreateCard(padX, 12, cardW, 138, BgWindow, 8f);
            heroCard.EnableAmbientGlow = true;
            heroCard.AmbientColor = Color.FromArgb(200, 50, 125);
            pnlActiveView.Controls.Add(heroCard);

            picGameCover = new CoverArtBox();
            picGameCover.Location = new Point(14, 19);
            picGameCover.Size = new Size(75, 100);
            picGameCover.BackColor = Color.Transparent;
            picGameCover.BorderColor = BorderColor;
            picGameCover.CornerRadius = 7f;
            picGameCover.Cursor = Cursors.Hand;
            picGameCover.Click += delegate { ChooseCustomCoverImage(); };
            picGameCover.DominantColorChanged += delegate(Color domColor)
            {
                heroCard.AmbientColor = domColor;
                heroCard.Invalidate(true);
                SyncChameleonPresetWithCover(domColor);
                if (activeThemeId == "chameleon")
                {
                    for (int i = 0; i < themes.Count; i++)
                    {
                        if (themes[i].IsDynamicCoverSync)
                        {
                            ApplyTheme(themes[i]);
                            break;
                        }
                    }
                }
            };
            picGameCover.ImageDropped += delegate(Image droppedImg)
            {
                activeItem.CustomCover = droppedImg;
                picGameCover.SetSeed(activeItem.CoverSeed, droppedImg);
            };
            heroCard.Controls.Add(picGameCover);

            lblHeroTitle = new Label();
            lblHeroTitle.Text = "No Active Download";
            lblHeroTitle.Font = ModernTypography.Display(14.5f, FontStyle.Bold);
            lblHeroTitle.ForeColor = TextPrimary;
            lblHeroTitle.BackColor = Color.Transparent;
            lblHeroTitle.AutoSize = false;
            lblHeroTitle.Size = new Size(620, 28);
            lblHeroTitle.Location = new Point(102, 14);
            heroCard.Controls.Add(lblHeroTitle);

            lblSubFileStream = new Label();
            lblSubFileStream.Text = "Stream: Idle — Waiting for package details";
            lblSubFileStream.Font = ModernTypography.Ui(8.2f, FontStyle.Regular);
            lblSubFileStream.ForeColor = TextMuted;
            lblSubFileStream.BackColor = Color.Transparent;
            lblSubFileStream.AutoSize = false;
            lblSubFileStream.Size = new Size(640, 18);
            lblSubFileStream.Location = new Point(104, 43);
            heroCard.Controls.Add(lblSubFileStream);

            lblHeroSizeProgress = new Label();
            lblHeroSizeProgress.Text = "0.00 GB  /  0.00 GB";
            lblHeroSizeProgress.Font = ModernTypography.Display(11.5f, FontStyle.Bold);
            lblHeroSizeProgress.ForeColor = AccentIce;
            lblHeroSizeProgress.BackColor = Color.Transparent;
            lblHeroSizeProgress.AutoSize = true;
            lblHeroSizeProgress.Location = new Point(104, 66);
            heroCard.Controls.Add(lblHeroSizeProgress);

            lblStatusBadge = new RoundedBadgeLabel();
            lblStatusBadge.Font = ModernTypography.Display(7.8f, FontStyle.Bold);
            lblStatusBadge.ForeColor = AccentCyan;
            lblStatusBadge.BadgeColor = BadgeBg;
            lblStatusBadge.BackColor = Color.Transparent;
            lblStatusBadge.CornerRadius = 6f;
            lblStatusBadge.Text = "READY";
            lblStatusBadge.Location = new Point(280, 64);
            heroCard.Controls.Add(lblStatusBadge);

            lblPercentBig = new Label();
            lblPercentBig.Text = "0.0%";
            lblPercentBig.Font = ModernTypography.Display(21f, FontStyle.Bold);
            lblPercentBig.ForeColor = TextPrimary;
            lblPercentBig.BackColor = Color.Transparent;
            lblPercentBig.TextAlign = ContentAlignment.MiddleRight;
            lblPercentBig.Size = new Size(155, 36);
            lblPercentBig.Location = new Point(cardW - 172, 14);
            heroCard.Controls.Add(lblPercentBig);

            lblEtaSmall = new Label();
            lblEtaSmall.Text = "--:--:--";
            lblEtaSmall.Font = ModernTypography.Display(10f, FontStyle.Regular);
            lblEtaSmall.ForeColor = TextMuted;
            lblEtaSmall.BackColor = Color.Transparent;
            lblEtaSmall.TextAlign = ContentAlignment.MiddleRight;
            lblEtaSmall.Size = new Size(155, 20);
            lblEtaSmall.Location = new Point(cardW - 172, 53);
            heroCard.Controls.Add(lblEtaSmall);

            mainProgressBar = new SegmentedProgressBar();
            mainProgressBar.Location = new Point(104, 96);
            mainProgressBar.Size = new Size(cardW - 122, 25);
            mainProgressBar.BackColor = Color.Transparent;
            mainProgressBar.CornerRadius = 6f;
            heroCard.Controls.Add(mainProgressBar);

            // CARD 2: EXPANDED LIVE NETWORK & DISK TELEMETRY (WITH INTERACTIVE CROSSHAIR)
            graphCard = CreateCard(padX, 162, cardW, 322, BgWindow, 8f);
            pnlActiveView.Controls.Add(graphCard);

            lblGraphHdr = new Label();
            lblGraphHdr.Text = "LIVE NETWORK & DISK TELEMETRY — 120s HISTORY (HOVER TO INSPECT)";
            lblGraphHdr.Font = ModernTypography.Display(8f, FontStyle.Bold);
            lblGraphHdr.ForeColor = TextMuted;
            lblGraphHdr.BackColor = BgCard;
            lblGraphHdr.AutoSize = true;
            lblGraphHdr.Location = new Point(14, 10);
            graphCard.Controls.Add(lblGraphHdr);

            lblLegend = new Label();
            lblLegend.Text = "● Network    ● Disk Write    ● Cache/RAM";
            lblLegend.Font = ModernTypography.Ui(8f, FontStyle.Bold);
            lblLegend.ForeColor = AccentCyan;
            lblLegend.BackColor = BgCard;
            lblLegend.AutoSize = true;
            lblLegend.Location = new Point(cardW - 285, 10);
            graphCard.Controls.Add(lblLegend);

            telemetryGraph = new MultiTelemetryGraph();
            telemetryGraph.Location = new Point(14, 32);
            telemetryGraph.Size = new Size(cardW - 28, 228);
            telemetryGraph.ParentColor = BgCard;
            telemetryGraph.CornerRadius = 6f;
            graphCard.Controls.Add(telemetryGraph);

            // 6 Metric Columns below Graph
            int colW = (cardW - 28) / 6;
            lblValDownloaded = CreateMetricCol(graphCard, "DOWNLOADED", "0.00 GB / 0.00 GB", 14 + colW * 0, 272, colW + 25, AccentIce);
            lblValNetSpeed = CreateMetricCol(graphCard, "NETWORK SPEED", "0.0 MB/s", 14 + colW * 1 + 22, 272, colW, AccentCyan);
            lblValDiskWrite = CreateMetricCol(graphCard, "DISK WRITE", "0.0 MB/s", 14 + colW * 2 + 16, 272, colW, AccentGreen);
            lblValPeakSpeed = CreateMetricCol(graphCard, "PEAK SPEED", "0.0 MB/s", 14 + colW * 3 + 10, 272, colW, TextPrimary);
            lblValAvgSpeed = CreateMetricCol(graphCard, "AVG SPEED", "0.0 MB/s", 14 + colW * 4 + 4, 272, colW, TextPrimary);
            lblValBuffer = CreateMetricCol(graphCard, "BUFFER", "0 MB RAM", 14 + colW * 5, 272, colW - 4, AccentAmber);

            // CARD 3: MULTI-STREAM CONNECTIONS (32 THREADS)
            threadsCard = CreateCard(padX, 496, cardW, 82, BgWindow, 8f);
            pnlActiveView.Controls.Add(threadsCard);

            lblThreadsTitle = new Label();
            lblThreadsTitle.Text = "MULTI-STREAM CONNECTIONS (32 THREADS)";
            lblThreadsTitle.Font = ModernTypography.Display(7.8f, FontStyle.Bold);
            lblThreadsTitle.ForeColor = TextMuted;
            lblThreadsTitle.BackColor = BgCard;
            lblThreadsTitle.AutoSize = true;
            lblThreadsTitle.Location = new Point(14, 8);
            threadsCard.Controls.Add(lblThreadsTitle);

            threadVisualizer = new ThreadVisualizer();
            threadVisualizer.Location = new Point(14, 28);
            threadVisualizer.Size = new Size(cardW - 28, 42);
            threadVisualizer.BackColor = BgCard;
            threadsCard.Controls.Add(threadVisualizer);

            // CARD 4: UPCOMING IN QUEUE BAR
            queueBar = CreateCard(padX, 590, cardW, 42, BgWindow, 8f);
            queueBar.Cursor = Cursors.Hand;
            queueBar.Click += delegate { SwitchTab("Queue"); };
            pnlActiveView.Controls.Add(queueBar);

            lblUpcomingQueue = new Label();
            lblUpcomingQueue.Font = ModernTypography.Ui(8.5f, FontStyle.Regular);
            lblUpcomingQueue.ForeColor = TextMuted;
            lblUpcomingQueue.BackColor = BgCard;
            lblUpcomingQueue.AutoSize = true;
            lblUpcomingQueue.Location = new Point(12, 12);
            lblUpcomingQueue.Click += delegate { SwitchTab("Queue"); };
            queueBar.Controls.Add(lblUpcomingQueue);

            lblArrow = new Label();
            lblArrow.Text = ">";
            lblArrow.Font = ModernTypography.Display(10f, FontStyle.Bold);
            lblArrow.ForeColor = TextMuted;
            lblArrow.BackColor = BgCard;
            lblArrow.AutoSize = true;
            lblArrow.Location = new Point(cardW - 24, 11);
            lblArrow.Click += delegate { SwitchTab("Queue"); };
            queueBar.Controls.Add(lblArrow);

            // BOTTOM ACTION BUTTONS BAR
            int btnY = 646;
            btnPauseResume = new ModernButton();
            btnPauseResume.Text = "▶  START DOWNLOAD";
            btnPauseResume.Size = new Size(195, 48);
            btnPauseResume.Location = new Point(padX, btnY);
            btnPauseResume.ParentColor = BgWindow;
            btnPauseResume.BaseColor = AccentBlue;
            btnPauseResume.HoverColor = AccentBlueHover;
            btnPauseResume.CornerRadius = 8f;
            btnPauseResume.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnPauseResume.Click += BtnPauseResume_Click;
            pnlActiveView.Controls.Add(btnPauseResume);

            btnTurboToggle = new ModernButton();
            btnTurboToggle.Text = "⚡ TURBO BOOST OFF";
            btnTurboToggle.Size = new Size(190, 48);
            btnTurboToggle.Location = new Point(padX + 207, btnY);
            btnTurboToggle.ParentColor = BgWindow;
            btnTurboToggle.BaseColor = BgCard;
            btnTurboToggle.HoverColor = Color.FromArgb(62, 48, 22);
            btnTurboToggle.BorderColor = BorderColor;
            btnTurboToggle.ForeColor = TextMuted;
            btnTurboToggle.PulseColor = AccentAmber;
            btnTurboToggle.CornerRadius = 8f;
            btnTurboToggle.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnTurboToggle.Click += delegate { ToggleTurboMode(); };
            pnlActiveView.Controls.Add(btnTurboToggle);

            btnReset = new ModernButton();
            btnReset.Text = "↻  RESET";
            btnReset.Size = new Size(120, 48);
            btnReset.Location = new Point(padX + 409, btnY);
            btnReset.ParentColor = BgWindow;
            btnReset.BaseColor = BgCard;
            btnReset.HoverColor = NavHoverBg;
            btnReset.BorderColor = BorderColor;
            btnReset.CornerRadius = 8f;
            btnReset.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnReset.Click += BtnReset_Click;
            pnlActiveView.Controls.Add(btnReset);

            btnAddDownload = new ModernButton();
            btnAddDownload.Text = "+  ADD DOWNLOAD";
            btnAddDownload.Size = new Size(180, 48);
            btnAddDownload.Location = new Point(padX + cardW - 180, btnY);
            btnAddDownload.ParentColor = BgWindow;
            btnAddDownload.BaseColor = BgCard;
            btnAddDownload.HoverColor = AccentBlue;
            btnAddDownload.BorderColor = BorderColor;
            btnAddDownload.CornerRadius = 8f;
            btnAddDownload.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnAddDownload.Click += delegate { ShowAddDownloadDialog(); };
            pnlActiveView.Controls.Add(btnAddDownload);

            btnInstantComplete = new ModernButton();
            btnInstantComplete.Text = "⚡ INSTANT COMPLETE";
            btnInstantComplete.Size = new Size(190, 48);
            btnInstantComplete.Location = new Point(padX + cardW - 382, btnY);
            btnInstantComplete.ParentColor = BgWindow;
            btnInstantComplete.BaseColor = BgCard;
            btnInstantComplete.HoverColor = AccentGreen;
            btnInstantComplete.BorderColor = BorderColor;
            btnInstantComplete.CornerRadius = 8f;
            btnInstantComplete.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnInstantComplete.Click += delegate
            {
                if (activeItem.TotalBytes <= 0) return;
                ResetAllPhaseFlags();
                pendingPacketBytes = 0;
                activeItem.DownloadedBytes = activeItem.TotalBytes;
                UpdateAllUI(true);
                isMergingChunks = true;
                mergeProgress = 0;
            };
            pnlActiveView.Controls.Add(btnInstantComplete);

            UpdateQueueBannerText();
        }

        // DEDICATED CUSTOM CONFIGURATION TAB
        private void BuildCustomTabView()
        {
            pnlCustomView = new Panel();
            pnlCustomView.Dock = DockStyle.Fill;
            pnlCustomView.BackColor = BgWindow;
            pnlCustomView.Visible = false;
            pnlMainContainer.Controls.Add(pnlCustomView);

            int padX = 20;
            int cardW = pnlMainContainer.Width - (padX * 2);

            lblCustomHeader = new Label();
            lblCustomHeader.Text = "CUSTOM SANDBOX CONFIGURATION";
            lblCustomHeader.Font = ModernTypography.Display(14.5f, FontStyle.Bold);
            lblCustomHeader.ForeColor = TextPrimary;
            lblCustomHeader.BackColor = BgWindow;
            lblCustomHeader.AutoSize = true;
            lblCustomHeader.Location = new Point(padX, 16);
            pnlCustomView.Controls.Add(lblCustomHeader);

            lblCustomSubHeader = new Label();
            lblCustomSubHeader.Text = "Configure package name, file size, cover art, bandwidth throttle, and network realism before returning to Active view.";
            lblCustomSubHeader.Font = ModernTypography.Ui(8.8f, FontStyle.Regular);
            lblCustomSubHeader.ForeColor = TextMuted;
            lblCustomSubHeader.BackColor = BgWindow;
            lblCustomSubHeader.AutoSize = true;
            lblCustomSubHeader.Location = new Point(padX, 44);
            pnlCustomView.Controls.Add(lblCustomSubHeader);

            // Card A: Package Name, Size, Speed & Cover
            RoundedCardPanel cardPackage = CreateCard(padX, 78, cardW, 134, BgWindow, 8f);
            pnlCustomView.Controls.Add(cardPackage);
            customCards.Add(cardPackage);

            AddCustomSmallLabel(cardPackage, "CUSTOM GAME / FILE NAME", 16, 14);
            txtCustomName = CreateDarkBox("", 16, 35, 480);
            txtCustomName.TextChanged += delegate
            {
                activeItem.Name = string.IsNullOrWhiteSpace(txtCustomName.Text) ? "No Active Download" : txtCustomName.Text;
                lblHeroTitle.Text = activeItem.Name;
                UpdateSidebarCounts();
            };
            cardPackage.Controls.Add(txtCustomName);

            AddCustomSmallLabel(cardPackage, "CUSTOM SIZE (MB / GB / TB)", 516, 14);
            txtCustomSize = CreateDarkBox("", 516, 35, 130);
            txtCustomSize.TextChanged += delegate { ApplyCustomSizeInput(); };
            cardPackage.Controls.Add(txtCustomSize);

            cmbSizeUnit = new ComboBox();
            cmbSizeUnit.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSizeUnit.Items.AddRange(new object[] { "MB", "GB", "TB" });
            cmbSizeUnit.SelectedIndex = 1;
            cmbSizeUnit.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            cmbSizeUnit.BackColor = BgInput;
            cmbSizeUnit.ForeColor = TextPrimary;
            cmbSizeUnit.FlatStyle = FlatStyle.Flat;
            cmbSizeUnit.Location = new Point(652, 35);
            cmbSizeUnit.Size = new Size(72, 26);
            cmbSizeUnit.SelectedIndexChanged += delegate { ApplyCustomSizeInput(); };
            cardPackage.Controls.Add(cmbSizeUnit);

            AddCustomSmallLabel(cardPackage, "CUSTOM SPEED (MB/s)", 742, 14);
            txtCustomSpeed = CreateDarkBox("", 742, 35, cardW - 758);
            txtCustomSpeed.TextChanged += delegate
            {
                double v;
                if (double.TryParse(txtCustomSpeed.Text, out v) && v >= 0)
                {
                    baseTargetSpeedMBs = v;
                    sliderSpeed.SetValueSilently(Math.Min(v, sliderSpeed.Maximum));
                    lblSliderSpeedReadout.Text = FormatSpeed(GetEffectiveTargetSpeed());
                }
                else if (string.IsNullOrWhiteSpace(txtCustomSpeed.Text))
                {
                    baseTargetSpeedMBs = 0;
                    sliderSpeed.SetValueSilently(0);
                    lblSliderSpeedReadout.Text = "0.0 MB/s";
                }
            };
            cardPackage.Controls.Add(txtCustomSpeed);

            btnSelectCover = new ModernButton();
            btnSelectCover.Text = "🖼  CHOOSE COVER IMAGE";
            btnSelectCover.Size = new Size(210, 36);
            btnSelectCover.Location = new Point(16, 80);
            btnSelectCover.ParentColor = BgCard;
            btnSelectCover.BaseColor = BgInput;
            btnSelectCover.HoverColor = AccentBlue;
            btnSelectCover.BorderColor = BorderColor;
            btnSelectCover.CornerRadius = 7f;
            btnSelectCover.Font = ModernTypography.Display(8.8f, FontStyle.Bold);
            btnSelectCover.Click += delegate { ChooseCustomCoverImage(); };
            cardPackage.Controls.Add(btnSelectCover);

            btnClearCover = new ModernButton();
            btnClearCover.Text = "✕  RESET COVER";
            btnClearCover.Size = new Size(150, 36);
            btnClearCover.Location = new Point(238, 80);
            btnClearCover.ParentColor = BgCard;
            btnClearCover.BaseColor = BgInput;
            btnClearCover.HoverColor = NavHoverBg;
            btnClearCover.BorderColor = BorderColor;
            btnClearCover.CornerRadius = 7f;
            btnClearCover.Font = ModernTypography.Display(8.8f, FontStyle.Bold);
            btnClearCover.Click += delegate
            {
                activeItem.CustomCover = null;
                picGameCover.SetSeed(activeItem.CoverSeed, null);
            };
            cardPackage.Controls.Add(btnClearCover);

            // Card B: Speed Throttle & Network Jitter
            RoundedCardPanel cardThrottle = CreateCard(padX, 226, cardW, 152, BgWindow, 8f);
            pnlCustomView.Controls.Add(cardThrottle);
            customCards.Add(cardThrottle);

            AddCustomSmallLabel(cardThrottle, "SPEED THROTTLE", 16, 16);
            lblSliderSpeedReadout = new Label();
            lblSliderSpeedReadout.Text = "0.0 MB/s";
            lblSliderSpeedReadout.Font = ModernTypography.Display(10f, FontStyle.Bold);
            lblSliderSpeedReadout.ForeColor = TextPrimary;
            lblSliderSpeedReadout.BackColor = BgCard;
            lblSliderSpeedReadout.TextAlign = ContentAlignment.MiddleRight;
            lblSliderSpeedReadout.Size = new Size(130, 20);
            lblSliderSpeedReadout.Location = new Point(352, 14);
            cardThrottle.Controls.Add(lblSliderSpeedReadout);

            sliderSpeed = new ModernSlider();
            sliderSpeed.Location = new Point(16, 42);
            sliderSpeed.Size = new Size(466, 26);
            sliderSpeed.Minimum = 0.0;
            sliderSpeed.Maximum = 2048.0;
            sliderSpeed.SetValueSilently(0.0);
            sliderSpeed.ValueChanged += delegate
            {
                baseTargetSpeedMBs = Math.Round(sliderSpeed.Value, 1);
                txtCustomSpeed.Text = baseTargetSpeedMBs.ToString("0.0");
                lblSliderSpeedReadout.Text = FormatSpeed(GetEffectiveTargetSpeed());
            };
            cardThrottle.Controls.Add(sliderSpeed);

            double[] pillVals = new double[] { 1, 3, 50, 250, 500, 1024, 2048 };
            string[] pillText = new string[] { "1 MB/s", "3 MB/s", "50 MB/s", "250 MB/s", "500 MB/s", "1 GB/s", "2 GB/s" };
            int px = 16;
            for (int i = 0; i < pillVals.Length; i++)
            {
                double sVal = pillVals[i];
                ModernButton pill = new ModernButton();
                pill.Text = pillText[i];
                pill.Size = new Size(62, 28);
                pill.Location = new Point(px, 84);
                pill.ParentColor = BgCard;
                pill.BaseColor = BgInput;
                pill.HoverColor = AccentBlue;
                pill.BorderColor = BorderColor;
                pill.CornerRadius = 6f;
                pill.Font = ModernTypography.Display(8f, FontStyle.Bold);
                pill.Click += delegate { SetTargetSpeed(sVal); };
                cardThrottle.Controls.Add(pill);
                customSpeedPills.Add(pill);
                px += 67;
            }

            AddCustomSmallLabel(cardThrottle, "NETWORK JITTER / NOISE", 516, 16);
            sliderJitter = new ModernSlider();
            sliderJitter.Location = new Point(516, 42);
            sliderJitter.Size = new Size(cardW - 532, 26);
            sliderJitter.Minimum = 0.0;
            sliderJitter.Maximum = 1.0;
            sliderJitter.SetValueSilently(0.25);
            sliderJitter.ValueChanged += delegate { jitterLevel = sliderJitter.Value; };
            cardThrottle.Controls.Add(sliderJitter);

            string[] jitterLabels = new string[] { "Stable", "Realistic WiFi", "Storm Drop", "Extreme" };
            int jSpan = (cardW - 532) / 3;
            for (int i = 0; i < jitterLabels.Length; i++)
            {
                Label jl = new Label();
                jl.Text = jitterLabels[i];
                jl.Font = ModernTypography.Ui(8f, FontStyle.Regular);
                jl.ForeColor = TextMuted;
                jl.BackColor = BgCard;
                jl.AutoSize = true;
                int lx = 516 + i * jSpan - (i == 3 ? 38 : (i > 0 ? 25 : 0));
                jl.Location = new Point(lx, 86);
                cardThrottle.Controls.Add(jl);
                customJitterLabels.Add(jl);
            }

            // Card C: Realism Checkboxes
            RoundedCardPanel cardRealism = CreateCard(padX, 392, cardW, 108, BgWindow, 8f);
            pnlCustomView.Controls.Add(cardRealism);
            customCards.Add(cardRealism);

            AddCustomSmallLabel(cardRealism, "SIMULATION REALISM & POST-COMPLETION BEHAVIOR", 16, 14);

            chkPlaySound = CreateDarkCheckBox("Play Sound on Finish", true, 16, 48);
            chkAutoShutdown = CreateDarkCheckBox("Auto-Shutdown PC", false, 235, 48);
            chkVerifyCrc = CreateDarkCheckBox("Verify File Hash (CRC32)", true, 465, 48);
            chkIspThrottle = CreateDarkCheckBox("Simulate ISP Throttling", false, 705, 48);
            cardRealism.Controls.Add(chkPlaySound);
            cardRealism.Controls.Add(chkAutoShutdown);
            cardRealism.Controls.Add(chkVerifyCrc);
            cardRealism.Controls.Add(chkIspThrottle);

            // Bottom Actions on Custom Tab
            btnCustomDone = new ModernButton();
            btnCustomDone.Text = "✓  APPLY & BACK TO ACTIVE";
            btnCustomDone.Size = new Size(240, 48);
            btnCustomDone.Location = new Point(padX, 646);
            btnCustomDone.ParentColor = BgWindow;
            btnCustomDone.BaseColor = AccentBlue;
            btnCustomDone.HoverColor = AccentBlueHover;
            btnCustomDone.CornerRadius = 8f;
            btnCustomDone.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnCustomDone.Click += delegate { SwitchTab("Active"); };
            pnlCustomView.Controls.Add(btnCustomDone);

            btnCustomClearAll = new ModernButton();
            btnCustomClearAll.Text = "↻  CLEAR FIELDS";
            btnCustomClearAll.Size = new Size(165, 48);
            btnCustomClearAll.Location = new Point(padX + 254, 646);
            btnCustomClearAll.ParentColor = BgWindow;
            btnCustomClearAll.BaseColor = BgCard;
            btnCustomClearAll.HoverColor = NavHoverBg;
            btnCustomClearAll.BorderColor = BorderColor;
            btnCustomClearAll.CornerRadius = 8f;
            btnCustomClearAll.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnCustomClearAll.Click += delegate
            {
                txtCustomName.Text = "";
                txtCustomSize.Text = "";
                txtCustomSpeed.Text = "";
                activeItem.CustomCover = null;
                picGameCover.SetSeed(activeItem.CoverSeed, null);
                BtnReset_Click(null, EventArgs.Empty);
            };
            pnlCustomView.Controls.Add(btnCustomClearAll);

            lblDevCreditCustom = new Label();
            lblDevCreditCustom.Text = "Developed by Marwan  •  Download Manager V9.2";
            lblDevCreditCustom.Font = ModernTypography.Display(8.5f, FontStyle.Bold);
            lblDevCreditCustom.ForeColor = TextMuted;
            lblDevCreditCustom.BackColor = BgWindow;
            lblDevCreditCustom.TextAlign = ContentAlignment.MiddleRight;
            lblDevCreditCustom.Size = new Size(340, 24);
            lblDevCreditCustom.Location = new Point(padX + cardW - 340, 658);
            pnlCustomView.Controls.Add(lblDevCreditCustom);
        }

        // DEDICATED THEMES TAB (8 MODERN ROUNDED THEME CARDS IN 2x4 GRID)
        private void BuildThemesTabView()
        {
            pnlThemesView = new Panel();
            pnlThemesView.Dock = DockStyle.Fill;
            pnlThemesView.BackColor = BgWindow;
            pnlThemesView.Visible = false;
            pnlMainContainer.Controls.Add(pnlThemesView);

            int padX = 20;
            int totalW = pnlMainContainer.Width - (padX * 2);
            int cardW = (totalW - 20) / 2;

            lblThemesHeader = new Label();
            lblThemesHeader.Text = "INTERFACE THEMES (8 PRESETS)";
            lblThemesHeader.Font = ModernTypography.Display(14.5f, FontStyle.Bold);
            lblThemesHeader.ForeColor = TextPrimary;
            lblThemesHeader.BackColor = BgWindow;
            lblThemesHeader.AutoSize = true;
            lblThemesHeader.Location = new Point(padX, 14);
            pnlThemesView.Controls.Add(lblThemesHeader);

            lblThemesSubHeader = new Label();
            lblThemesSubHeader.Text = "Select from 7 handcrafted launcher themes or Chameleon Cover-Sync to adapt colors directly from your cover art.";
            lblThemesSubHeader.Font = ModernTypography.Ui(8.6f, FontStyle.Regular);
            lblThemesSubHeader.ForeColor = TextMuted;
            lblThemesSubHeader.BackColor = BgWindow;
            lblThemesSubHeader.AutoSize = true;
            lblThemesSubHeader.Location = new Point(padX, 40);
            pnlThemesView.Controls.Add(lblThemesSubHeader);

            for (int i = 0; i < themes.Count; i++)
            {
                ThemePreset preset = themes[i];
                int col = i % 2;
                int row = i / 2;

                ThemeCardControl tc = new ThemeCardControl(preset);
                tc.Size = new Size(cardW, 132);
                tc.Location = new Point(padX + col * (cardW + 20), 68 + row * 144);
                tc.ParentColor = BgWindow;
                tc.IsActive = (preset.Id == activeThemeId);
                tc.Click += delegate
                {
                    if (preset.IsDynamicCoverSync)
                    {
                        SyncChameleonPresetWithCover(picGameCover.DominantColor);
                    }
                    ApplyTheme(preset);
                };
                pnlThemesView.Controls.Add(tc);
                themeCards.Add(tc);
            }

            lblDevCreditThemes = new Label();
            lblDevCreditThemes.Text = "Developed by Marwan  •  Download Manager V9.2";
            lblDevCreditThemes.Font = ModernTypography.Display(8.8f, FontStyle.Bold);
            lblDevCreditThemes.ForeColor = TextMuted;
            lblDevCreditThemes.BackColor = BgWindow;
            lblDevCreditThemes.TextAlign = ContentAlignment.MiddleRight;
            lblDevCreditThemes.Size = new Size(360, 24);
            lblDevCreditThemes.Location = new Point(padX + totalW - 360, 658);
            pnlThemesView.Controls.Add(lblDevCreditThemes);
        }

        private void ApplyTheme(ThemePreset t)
        {
            activeThemeId = t.Id;
            BgWindow = t.BgWindow;
            BgTitle = t.BgTitle;
            BgSidebar = t.BgSidebar;
            BgCard = t.BgCard;
            BgInput = t.BgInput;
            BorderColor = t.BorderColor;
            AccentBlue = t.AccentPrimary;
            AccentBlueHover = t.AccentPrimaryHover;
            AccentCyan = t.AccentSecondary;
            AccentIce = t.AccentIce;
            AccentGreen = t.AccentGreen;
            AccentAmber = t.AccentAmber;
            TextPrimary = t.TextPrimary;
            TextMuted = t.TextMuted;
            NavSelectedBg = t.NavSelectedBg;
            NavHoverBg = t.NavHoverBg;
            BadgeBg = t.BadgeBg;

            this.BackColor = BgWindow;
            titleBar.BackColor = BgTitle;
            lblTitle.BackColor = BgTitle;
            lblTitle.ForeColor = TextPrimary;
            btnClose.BackColor = BgTitle;
            btnClose.ForeColor = TextPrimary;
            btnMin.BackColor = BgTitle;
            btnMin.ForeColor = TextPrimary;
            btnMax.BackColor = BgTitle;
            btnMax.ForeColor = TextPrimary;

            sidebar.BackColor = BgSidebar;
            sidebarSep.BackColor = BorderColor;
            serverBox.UpdateColors(BgSidebar, BgCard, BorderColor);
            lblSrvTitle.BackColor = BgCard;
            lblSrvTitle.ForeColor = TextMuted;
            cmbServer.BackColor = BgInput;
            cmbServer.ForeColor = TextPrimary;
            lblServerPing.BackColor = BgCard;
            lblServerPing.ForeColor = AccentGreen;
            lblSidePresets.BackColor = BgSidebar;
            lblSidePresets.ForeColor = TextMuted;

            for (int i = 0; i < sidebarPresetButtons.Count; i++)
            {
                sidebarPresetButtons[i].ParentColor = BgSidebar;
                sidebarPresetButtons[i].BaseColor = BgCard;
                sidebarPresetButtons[i].HoverColor = AccentBlue;
                sidebarPresetButtons[i].BorderColor = BorderColor;
                sidebarPresetButtons[i].ForeColor = TextPrimary;
                sidebarPresetButtons[i].Invalidate();
            }

            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].UpdateTheme(BgSidebar, NavSelectedBg, NavHoverBg, AccentBlue, AccentCyan, TextPrimary);
            }

            pnlMainContainer.BackColor = BgWindow;
            pnlActiveView.BackColor = BgWindow;
            pnlCustomView.BackColor = BgWindow;
            pnlThemesView.BackColor = BgWindow;
            pnlSecondaryView.BackColor = BgWindow;

            // Active View Cards & Labels
            heroCard.UpdateColors(BgWindow, BgCard, BorderColor);
            graphCard.UpdateColors(BgWindow, BgCard, BorderColor);
            threadsCard.UpdateColors(BgWindow, BgCard, BorderColor);
            queueBar.UpdateColors(BgWindow, BgCard, BorderColor);

            picGameCover.BorderColor = BorderColor;
            picGameCover.Invalidate();

            lblHeroTitle.ForeColor = TextPrimary;
            lblSubFileStream.ForeColor = TextMuted;
            lblHeroSizeProgress.ForeColor = AccentIce;

            lblStatusBadge.BadgeColor = BadgeBg;
            lblStatusBadge.ForeColor = isDownloading ? AccentCyan : AccentIce;
            lblStatusBadge.Invalidate();

            lblPercentBig.ForeColor = TextPrimary;
            lblEtaSmall.ForeColor = TextMuted;

            lblGraphHdr.BackColor = BgCard;
            lblGraphHdr.ForeColor = TextMuted;
            lblLegend.BackColor = BgCard;
            lblLegend.ForeColor = AccentCyan;

            for (int i = 0; i < metricTitleLabels.Count; i++)
            {
                metricTitleLabels[i].BackColor = BgCard;
                metricTitleLabels[i].ForeColor = TextMuted;
            }
            lblValDownloaded.BackColor = BgCard;
            lblValDownloaded.ForeColor = AccentIce;
            lblValNetSpeed.BackColor = BgCard;
            lblValNetSpeed.ForeColor = AccentCyan;
            lblValDiskWrite.BackColor = BgCard;
            lblValDiskWrite.ForeColor = AccentGreen;
            lblValPeakSpeed.BackColor = BgCard;
            lblValPeakSpeed.ForeColor = TextPrimary;
            lblValAvgSpeed.BackColor = BgCard;
            lblValAvgSpeed.ForeColor = TextPrimary;
            lblValBuffer.BackColor = BgCard;
            lblValBuffer.ForeColor = AccentAmber;

            lblThreadsTitle.BackColor = BgCard;
            lblThreadsTitle.ForeColor = TextMuted;
            lblUpcomingQueue.BackColor = BgCard;
            lblUpcomingQueue.ForeColor = TextMuted;
            lblArrow.BackColor = BgCard;
            lblArrow.ForeColor = TextMuted;

            // Progress Bar, Threads & Graph
            mainProgressBar.UpdateTheme(BgInput, BorderColor, AccentBlue, AccentCyan);
            threadVisualizer.BackColor = BgCard;
            threadVisualizer.UpdateTheme(AccentGreen, AccentIce, AccentBlue, BorderColor);
            telemetryGraph.UpdateTheme(BgCard, BgInput, BorderColor, AccentCyan, AccentBlue, AccentGreen, AccentAmber, TextMuted);

            // Bottom Action Buttons
            btnPauseResume.ParentColor = BgWindow;
            btnPauseResume.BaseColor = AccentBlue;
            btnPauseResume.HoverColor = AccentBlueHover;
            btnPauseResume.ForeColor = Color.White;
            btnPauseResume.Invalidate();

            btnTurboToggle.ParentColor = BgWindow;
            btnTurboToggle.PulseColor = AccentAmber;
            if (!isTurboOn)
            {
                btnTurboToggle.BaseColor = BgCard;
                btnTurboToggle.BorderColor = BorderColor;
                btnTurboToggle.ForeColor = TextMuted;
            }
            btnTurboToggle.Invalidate();

            btnReset.ParentColor = BgWindow;
            btnReset.BaseColor = BgCard;
            btnReset.HoverColor = NavHoverBg;
            btnReset.BorderColor = BorderColor;
            btnReset.ForeColor = TextPrimary;
            btnReset.Invalidate();

            btnInstantComplete.ParentColor = BgWindow;
            btnInstantComplete.BaseColor = BgCard;
            btnInstantComplete.HoverColor = AccentGreen;
            btnInstantComplete.BorderColor = BorderColor;
            btnInstantComplete.ForeColor = TextPrimary;
            btnInstantComplete.Invalidate();

            btnAddDownload.ParentColor = BgWindow;
            btnAddDownload.BaseColor = BgCard;
            btnAddDownload.HoverColor = AccentBlue;
            btnAddDownload.BorderColor = BorderColor;
            btnAddDownload.ForeColor = TextPrimary;
            btnAddDownload.Invalidate();

            // Custom Tab
            lblCustomHeader.BackColor = BgWindow;
            lblCustomHeader.ForeColor = TextPrimary;
            lblCustomSubHeader.BackColor = BgWindow;
            lblCustomSubHeader.ForeColor = TextMuted;
            lblDevCreditCustom.BackColor = BgWindow;
            lblDevCreditCustom.ForeColor = TextMuted;
            for (int i = 0; i < customCards.Count; i++) customCards[i].UpdateColors(BgWindow, BgCard, BorderColor);
            for (int i = 0; i < customSmallLabels.Count; i++)
            {
                customSmallLabels[i].BackColor = BgCard;
                customSmallLabels[i].ForeColor = TextMuted;
            }
            for (int i = 0; i < customJitterLabels.Count; i++)
            {
                customJitterLabels[i].BackColor = BgCard;
                customJitterLabels[i].ForeColor = TextMuted;
            }
            for (int i = 0; i < customSpeedPills.Count; i++)
            {
                customSpeedPills[i].ParentColor = BgCard;
                customSpeedPills[i].BaseColor = BgInput;
                customSpeedPills[i].HoverColor = AccentBlue;
                customSpeedPills[i].BorderColor = BorderColor;
                customSpeedPills[i].ForeColor = TextPrimary;
                customSpeedPills[i].Invalidate();
            }

            txtCustomName.UpdateColors(BgCard, BgInput, BorderColor, TextPrimary);
            txtCustomSize.UpdateColors(BgCard, BgInput, BorderColor, TextPrimary);
            cmbSizeUnit.BackColor = BgInput;
            cmbSizeUnit.ForeColor = TextPrimary;
            txtCustomSpeed.UpdateColors(BgCard, BgInput, BorderColor, TextPrimary);
            lblSliderSpeedReadout.BackColor = BgCard;
            lblSliderSpeedReadout.ForeColor = TextPrimary;

            sliderSpeed.UpdateTheme(BorderColor, AccentBlue, AccentCyan);
            sliderJitter.UpdateTheme(BorderColor, AccentBlue, AccentCyan);

            btnSelectCover.ParentColor = BgCard;
            btnSelectCover.BaseColor = BgInput;
            btnSelectCover.HoverColor = AccentBlue;
            btnSelectCover.BorderColor = BorderColor;
            btnSelectCover.Invalidate();

            btnClearCover.ParentColor = BgCard;
            btnClearCover.BaseColor = BgInput;
            btnClearCover.HoverColor = NavHoverBg;
            btnClearCover.BorderColor = BorderColor;
            btnClearCover.Invalidate();

            btnCustomDone.ParentColor = BgWindow;
            btnCustomDone.BaseColor = AccentBlue;
            btnCustomDone.HoverColor = AccentBlueHover;
            btnCustomDone.Invalidate();

            btnCustomClearAll.ParentColor = BgWindow;
            btnCustomClearAll.BaseColor = BgCard;
            btnCustomClearAll.HoverColor = NavHoverBg;
            btnCustomClearAll.BorderColor = BorderColor;
            btnCustomClearAll.Invalidate();

            chkPlaySound.BackColor = BgCard;
            chkPlaySound.ForeColor = TextPrimary;
            chkAutoShutdown.BackColor = BgCard;
            chkAutoShutdown.ForeColor = TextPrimary;
            chkVerifyCrc.BackColor = BgCard;
            chkVerifyCrc.ForeColor = TextPrimary;
            chkIspThrottle.BackColor = BgCard;
            chkIspThrottle.ForeColor = TextPrimary;

            // Secondary & Themes Views
            lblSecondaryHeader.BackColor = BgWindow;
            lblSecondaryHeader.ForeColor = TextPrimary;
            lstSecondaryItems.BackColor = BgCard;
            lstSecondaryItems.ForeColor = TextPrimary;
            btnSecondaryAction1.ParentColor = BgWindow;
            btnSecondaryAction1.BaseColor = AccentBlue;
            btnSecondaryAction1.HoverColor = AccentBlueHover;
            btnSecondaryAction1.Invalidate();

            btnSecondaryAction2.ParentColor = BgWindow;
            btnSecondaryAction2.BaseColor = BgCard;
            btnSecondaryAction2.HoverColor = NavHoverBg;
            btnSecondaryAction2.BorderColor = BorderColor;
            btnSecondaryAction2.Invalidate();

            lblThemesHeader.BackColor = BgWindow;
            lblThemesHeader.ForeColor = TextPrimary;
            lblThemesSubHeader.BackColor = BgWindow;
            lblThemesSubHeader.ForeColor = TextMuted;
            lblDevCreditThemes.BackColor = BgWindow;
            lblDevCreditThemes.ForeColor = TextMuted;

            for (int i = 0; i < themeCards.Count; i++)
            {
                themeCards[i].ParentColor = BgWindow;
                themeCards[i].IsActive = (themeCards[i].Preset.Id == activeThemeId);
                themeCards[i].Invalidate();
            }

            ApplyThemeToLibraryAndAchievements();
            this.Invalidate(true);
        }

        private void BuildSecondaryView()
        {
            pnlSecondaryView = new Panel();
            pnlSecondaryView.Dock = DockStyle.Fill;
            pnlSecondaryView.BackColor = BgWindow;
            pnlSecondaryView.Visible = false;
            pnlMainContainer.Controls.Add(pnlSecondaryView);

            lblSecondaryHeader = new Label();
            lblSecondaryHeader.Text = "DOWNLOAD QUEUE";
            lblSecondaryHeader.Font = ModernTypography.Display(14f, FontStyle.Bold);
            lblSecondaryHeader.ForeColor = TextPrimary;
            lblSecondaryHeader.BackColor = BgWindow;
            lblSecondaryHeader.AutoSize = true;
            lblSecondaryHeader.Location = new Point(20, 18);
            pnlSecondaryView.Controls.Add(lblSecondaryHeader);

            lstSecondaryItems = new ListBox();
            lstSecondaryItems.Location = new Point(20, 60);
            lstSecondaryItems.Size = new Size(pnlMainContainer.Width - 40, 560);
            lstSecondaryItems.BackColor = BgCard;
            lstSecondaryItems.ForeColor = TextPrimary;
            lstSecondaryItems.Font = ModernTypography.Display(10.5f, FontStyle.Regular);
            lstSecondaryItems.BorderStyle = BorderStyle.FixedSingle;
            lstSecondaryItems.ItemHeight = 32;
            pnlSecondaryView.Controls.Add(lstSecondaryItems);

            btnSecondaryAction1 = new ModernButton();
            btnSecondaryAction1.Text = "+ ADD TO QUEUE";
            btnSecondaryAction1.Size = new Size(180, 42);
            btnSecondaryAction1.Location = new Point(20, 640);
            btnSecondaryAction1.ParentColor = BgWindow;
            btnSecondaryAction1.BaseColor = AccentBlue;
            btnSecondaryAction1.HoverColor = AccentBlueHover;
            btnSecondaryAction1.CornerRadius = 8f;
            btnSecondaryAction1.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnSecondaryAction1.Click += delegate { ShowAddDownloadDialog(); };
            pnlSecondaryView.Controls.Add(btnSecondaryAction1);

            btnSecondaryAction2 = new ModernButton();
            btnSecondaryAction2.Text = "← BACK TO ACTIVE";
            btnSecondaryAction2.Size = new Size(180, 42);
            btnSecondaryAction2.Location = new Point(215, 640);
            btnSecondaryAction2.ParentColor = BgWindow;
            btnSecondaryAction2.BaseColor = BgCard;
            btnSecondaryAction2.HoverColor = NavHoverBg;
            btnSecondaryAction2.BorderColor = BorderColor;
            btnSecondaryAction2.CornerRadius = 8f;
            btnSecondaryAction2.Font = ModernTypography.Display(9.5f, FontStyle.Bold);
            btnSecondaryAction2.Click += delegate { SwitchTab("Active"); };
            pnlSecondaryView.Controls.Add(btnSecondaryAction2);
        }

        private void SwitchTab(string tabName)
        {
            currentTab = tabName;
            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].IsSelected = false;
            }

            pnlActiveView.Visible = false;
            pnlCustomView.Visible = false;
            pnlThemesView.Visible = false;
            pnlSecondaryView.Visible = false;

            if (pnlLibraryView != null) pnlLibraryView.Visible = false;
            if (pnlAchievementsView != null) pnlAchievementsView.Visible = false;
            if (navLibrary != null) { navLibrary.IsSelected = false; navLibrary.Invalidate(); }
            if (navAchievements != null) { navAchievements.IsSelected = false; navAchievements.Invalidate(); }
            if (tabName == "Library") { currentTab = "Library"; navLibrary.IsSelected = true; navLibrary.Invalidate(); ResizeLibraryAndAchievementsLayout(); pnlLibraryView.Visible = true; pnlLibraryView.BringToFront(); return; }
            if (tabName == "Achievements") { currentTab = "Achievements"; navAchievements.IsSelected = true; navAchievements.Invalidate(); ResizeLibraryAndAchievementsLayout(); RebuildAchievementsGrid(); pnlAchievementsView.Visible = true; pnlAchievementsView.BringToFront(); return; }
            if (tabName == "Active")
            {
                navActive.IsSelected = true;
                pnlActiveView.Visible = true;
            }
            else if (tabName == "Custom")
            {
                navCustom.IsSelected = true;
                pnlCustomView.Visible = true;
            }
            else if (tabName == "Themes")
            {
                navThemes.IsSelected = true;
                pnlThemesView.Visible = true;
            }
            else if (tabName == "Queue")
            {
                navQueue.IsSelected = true;
                pnlSecondaryView.Visible = true;
                lblSecondaryHeader.Text = string.Format("UPCOMING DOWNLOAD QUEUE ({0} ITEMS)", queueItems.Count);
                lstSecondaryItems.Items.Clear();
                for (int i = 0; i < queueItems.Count; i++)
                {
                    lstSecondaryItems.Items.Add(string.Format("  [{0}]  {1}   —   Size: {2}",
                        i + 1, queueItems[i].Name, FormatBytes(queueItems[i].TotalBytes)));
                }
                if (queueItems.Count == 0) lstSecondaryItems.Items.Add("  Queue is empty. Click '+ ADD TO QUEUE' to add custom downloads.");
            }
            else if (tabName == "Completed")
            {
                navCompleted.IsSelected = true;
                pnlSecondaryView.Visible = true;
                lblSecondaryHeader.Text = string.Format("COMPLETED DOWNLOADS ({0} VERIFIED PACKAGES)", completedItems.Count);
                lstSecondaryItems.Items.Clear();
                for (int i = 0; i < completedItems.Count; i++)
                {
                    DownloadTaskItem item = completedItems[i];
                    lstSecondaryItems.Items.Add(string.Format("  ✓  {0}  |  {1}  |  CRC32: {2}",
                        item.Name, FormatBytes(item.TotalBytes), item.CrcHash));
                }
                if (completedItems.Count == 0) lstSecondaryItems.Items.Add("  No completed downloads yet.");
            }
            else if (tabName == "Analytics")
            {
                navAnalytics.IsSelected = true;
                pnlSecondaryView.Visible = true;
                lblSecondaryHeader.Text = "SESSION TELEMETRY & BANDWIDTH ANALYTICS";
                lstSecondaryItems.Items.Clear();
                double avg = speedSamplesCount > 0 ? (speedSumMBs / speedSamplesCount) : 0;
                lstSecondaryItems.Items.Add(string.Format("  • Active Server Node        :  {0} (Ping: {1}ms)", cmbServer.SelectedItem, currentServerPingMs));
                lstSecondaryItems.Items.Add(string.Format("  • Total Session Data        :  {0}", FormatBytes(totalSessionDownloadedBytes)));
                lstSecondaryItems.Items.Add(string.Format("  • Peak Recorded Speed       :  {0}", FormatSpeed(peakSpeedMBs)));
                lstSecondaryItems.Items.Add(string.Format("  • Average Session Speed     :  {0}", FormatSpeed(avg)));
                lstSecondaryItems.Items.Add(string.Format("  • Active Stream Threads     :  32 Multi-Stream Connections"));
                lstSecondaryItems.Items.Add(string.Format("  • Turbo Boost Multiplier    :  {0}", isTurboOn ? "1.5x ULTRA-SPEED ACTIVE" : "1.0x Standard"));
                lstSecondaryItems.Items.Add("  • Developer & Architect     :  Marwan (Download Manager V9.2)");
            }
        }

        private void StartSimulation()
        {
            lastTick = DateTime.Now;
            simTimer = new Timer();
            simTimer.Interval = 20;
            simTimer.Tick += SimTimer_Tick;
            simTimer.Start();
            UpdateAllUI(true);
        }

        private void ResetAllPhaseFlags()
        {
            isHandshaking = false;
            isPreAllocating = false;
            isMergingChunks = false;
            isVerifyingCrc = false;
        }

        private double GetEffectiveTargetSpeed()
        {
            double spd = baseTargetSpeedMBs;
            if (isTurboOn) spd *= 1.5;
            if (chkIspThrottle.Checked && ispThrottlingActive) spd *= 0.35;
            return spd;
        }

        private void SimTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            double dt = (now - lastTick).TotalSeconds;
            lastTick = now;
            if (dt > 0.25) dt = 0.02;
            StepLibraryAndAchievements(dt);

            mainProgressBar.StepAnimation(dt);
            if (isTurboOn)
            {
                btnTurboToggle.StepPulse(dt);
            }

            ispThrottleCounter++;
            if (ispThrottleCounter > 250)
            {
                ispThrottleCounter = 0;
                ispThrottlingActive = !ispThrottlingActive;
            }

            // PHASE 1: TCP Handshake & 32-Stream Negotiation
            if (isHandshaking)
            {
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Indeterminate);
                double handshakeSpeed = 120.0 / (1.0 + (currentServerPingMs / 90.0));
                handshakeProgress += dt * handshakeSpeed;
                int connectedCount = Math.Min(32, (int)((handshakeProgress / 100.0) * 32.0));
                lblStatusBadge.Text = string.Format("CONNECTING TO {0} ({1}/32 STREAMS)...",
                    cmbServer.SelectedItem.ToString().ToUpper(), connectedCount);
                lblStatusBadge.ForeColor = AccentAmber;
                lblSubFileStream.Text = string.Format("Stream: Negotiating TLS 1.3 handshake (RTT {0}ms)...", currentServerPingMs);
                threadVisualizer.SetConnectionProgress(connectedCount);

                if (handshakeProgress >= 100.0)
                {
                    isHandshaking = false;
                    isPreAllocating = true;
                    preAllocProgress = 0;
                }
                UpdateAllUI(true);
                return;
            }

            // PHASE 2: Pre-Allocating Disk Space
            if (isPreAllocating)
            {
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Indeterminate);
                preAllocProgress += dt * 95.0;
                currentDiskMBs = 280.0 + rng.Next(0, 140);
                currentNetMBs = 0;
                lblStatusBadge.Text = string.Format("PRE-ALLOCATING DISK SPACE... {0:0}%", Math.Min(100, preAllocProgress));
                lblStatusBadge.ForeColor = AccentAmber;
                lblSubFileStream.Text = string.Format("Stream: Reserving {0} on local storage...", FormatBytes(activeItem.TotalBytes));

                if (preAllocProgress >= 100.0)
                {
                    isPreAllocating = false;
                    isDownloading = true;
                    rampUpFactor = 0.08;
                    burstCooldownSec = 0.08;
                    subFileCooldownSec = 0.0;
                    lblStatusBadge.Text = isTurboOn ? "DOWNLOADING // ULTRA-SPEED ACTIVE" : "DOWNLOADING";
                    lblStatusBadge.ForeColor = AccentCyan;
                    TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Normal);
                }
                UpdateAllUI(true);
                return;
            }

            // PHASE 4: Merging 32 Stream Parts at 99.9%
            if (isMergingChunks)
            {
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Indeterminate);
                mergeProgress += dt * 48.0;
                currentNetMBs = 0;
                currentDiskMBs = 380.0 + rng.Next(0, 210);
                currentBufferMB = Math.Max(0, currentBufferMB * 0.88);
                int mergedThreads = Math.Min(32, (int)((mergeProgress / 100.0) * 32.0));
                threadVisualizer.SetMergedProgress(mergedThreads);

                lblStatusBadge.Text = string.Format("MERGING 32 STREAM PARTS... {0:0}%", Math.Min(100, mergeProgress));
                lblStatusBadge.ForeColor = AccentCyan;
                lblSubFileStream.Text = string.Format("Stream: Assembling final package ({0}/32 chunks merged)...", mergedThreads);

                if (mergeProgress >= 100.0)
                {
                    isMergingChunks = false;
                    activeItem.DownloadedBytes = activeItem.TotalBytes;
                    TriggerCrcOrFinish();
                }
                UpdateAllUI(true);
                return;
            }

            // PHASE 5: Verifying CRC32 File Hash
            if (isVerifyingCrc)
            {
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Paused);
                TaskbarProgressHelper.SetValue(this.Handle, (ulong)Math.Min(100, verifyProgress), 100);
                verifyProgress += dt * 55.0;
                currentNetMBs = 0;
                currentDiskMBs = 420.0 + rng.Next(0, 180);
                lblStatusBadge.Text = string.Format("VERIFYING FILE HASH (CRC32)... {0:0}%", Math.Min(100, verifyProgress));
                lblStatusBadge.ForeColor = AccentAmber;
                lblSubFileStream.Text = "Stream: Computing SHA/CRC32 block integrity checksum...";

                if (verifyProgress >= 100.0)
                {
                    isVerifyingCrc = false;
                    FinalizeDownloadCompletion();
                }
                UpdateAllUI(true);
                return;
            }

            bool forceTextUpdate = false;

            // PHASE 3: Active Bursty Downloading
            if (isDownloading && activeItem.TotalBytes > 0)
            {
                double rampStep = (0.70 / (1.0 + currentServerPingMs / 120.0)) * dt;
                rampUpFactor = Math.Min(1.0, rampUpFactor + rampStep);

                double effectiveTarget = GetEffectiveTargetSpeed() * rampUpFactor;
                double latencyJitterBoost = Math.Min(0.18, currentServerPingMs / 800.0);
                double noiseRange = 0.09 + latencyJitterBoost + (jitterLevel * 0.55);
                double noiseFactor = 1.0 + ((rng.NextDouble() * 2.0 - 1.0) * noiseRange);

                if (rng.NextDouble() < 0.09)
                {
                    noiseFactor *= (0.40 + rng.NextDouble() * 1.35);
                }
                if (jitterLevel > 0.6 && rng.NextDouble() < 0.05)
                {
                    noiseFactor *= 0.25;
                }

                double desiredNet = Math.Max(0.0, effectiveTarget * noiseFactor);
                currentNetMBs = currentNetMBs + (desiredNet - currentNetMBs) * 0.28;

                double diskFactor = 1.02 + ((rng.NextDouble() * 0.20) - 0.08);
                currentDiskMBs = currentNetMBs * diskFactor;

                double targetBuf = currentNetMBs > 0.01
                    ? Math.Min(1850, Math.Max(128, 240 + (currentNetMBs * 0.42) + rng.Next(-22, 28)))
                    : 0;
                currentBufferMB = currentBufferMB + (targetBuf - currentBufferMB) * 0.18;

                if (currentNetMBs > peakSpeedMBs) peakSpeedMBs = currentNetMBs;
                if (currentNetMBs > 0.01)
                {
                    speedSumMBs += currentNetMBs;
                    speedSamplesCount++;
                }

                double incomingBytes = currentNetMBs * 1024.0 * 1024.0 * dt;
                pendingPacketBytes += incomingBytes;

                burstCooldownSec -= dt;
                if (burstCooldownSec <= 0)
                {
                    burstCooldownSec = 0.11 + (rng.NextDouble() * 0.25);
                    double flushRatio = (rng.NextDouble() < 0.35)
                        ? (0.28 + rng.NextDouble() * 0.42)
                        : 1.0;

                    double chunkBytes = pendingPacketBytes * flushRatio;
                    pendingPacketBytes -= chunkBytes;
                    activeItem.DownloadedBytes += chunkBytes;
                    totalSessionDownloadedBytes += chunkBytes;
                    forceTextUpdate = true;
                }

                subFileCooldownSec -= dt;
                if (subFileCooldownSec <= 0 && currentNetMBs > 0.05)
                {
                    subFileCooldownSec = 0.48 + (rng.NextDouble() * 0.72);
                    lblSubFileStream.Text = GetNextSurpriseStreamLine();
                }

                mainProgressBar.IsAnimating = currentNetMBs > 0.01;
                threadVisualizer.StepThreads(currentNetMBs, currentNetMBs > 0.01);

                double mergeThreshold = activeItem.TotalBytes * 0.999;
                if (activeItem.DownloadedBytes + pendingPacketBytes >= mergeThreshold)
                {
                    activeItem.DownloadedBytes = mergeThreshold;
                    pendingPacketBytes = 0;
                    isDownloading = false;
                    isMergingChunks = true;
                    mergeProgress = 0;
                    UpdateAllUI(true);
                    return;
                }

                graphTickCounter++;
                if (graphTickCounter >= 12)
                {
                    graphTickCounter = 0;
                    telemetryGraph.AddSample(currentNetMBs, currentDiskMBs, currentBufferMB * 0.45);
                }
            }
            else
            {
                if (pendingPacketBytes > 0)
                {
                    activeItem.DownloadedBytes = Math.Min(activeItem.TotalBytes, activeItem.DownloadedBytes + pendingPacketBytes);
                    pendingPacketBytes = 0;
                    forceTextUpdate = true;
                }

                currentNetMBs *= 0.82;
                currentDiskMBs *= 0.82;
                currentBufferMB *= 0.82;
                if (currentNetMBs < 0.01) currentNetMBs = 0;
                if (currentDiskMBs < 0.01) currentDiskMBs = 0;
                if (currentBufferMB < 1.0) currentBufferMB = 0;
                mainProgressBar.IsAnimating = false;
                threadVisualizer.StepThreads(0, false);

                if (currentNetMBs > 0.01)
                {
                    graphTickCounter++;
                    if (graphTickCounter >= 12)
                    {
                        graphTickCounter = 0;
                        telemetryGraph.AddSample(currentNetMBs, currentDiskMBs, currentBufferMB * 0.45);
                    }
                }
            }

            uiReadoutCooldownSec -= dt;
            if (uiReadoutCooldownSec <= 0)
            {
                uiReadoutCooldownSec = 0.14 + (rng.NextDouble() * 0.18);
                forceTextUpdate = true;
            }

            UpdateAllUI(forceTextUpdate);
        }

        private void TriggerCrcOrFinish()
        {
            if (chkVerifyCrc.Checked)
            {
                isVerifyingCrc = true;
                verifyProgress = 0;
            }
            else
            {
                FinalizeDownloadCompletion();
            }
        }

        private void FinalizeDownloadCompletion()
        {
            activeItem.CompletedAt = DateTime.Now;
            OnTaskCompletedAchievements(activeItem);
            completedItems.Insert(0, activeItem);
            pendingPacketBytes = 0;
            UpdateSidebarCounts();

            if (chkPlaySound.Checked)
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }

            try
            {
                if (trayIcon != null)
                {
                    trayIcon.ShowBalloonTip(
                        4000,
                        "Download Complete",
                        string.Format("{0} ({1}) finished and passed CRC32 [{2}].",
                            activeItem.Name, FormatBytes(activeItem.TotalBytes), activeItem.CrcHash),
                        ToolTipIcon.Info
                    );
                }
            }
            catch { }

            if (queueItems.Count > 0)
            {
                activeItem = queueItems[0];
                queueItems.RemoveAt(0);
                picGameCover.SetSeed(activeItem.CoverSeed, activeItem.CustomCover);
                txtCustomName.Text = activeItem.Name;
                lblHeroTitle.Text = activeItem.Name;

                double gb = activeItem.TotalBytes / (1024.0 * 1024.0 * 1024.0);
                cmbSizeUnit.SelectedIndex = 1;
                txtCustomSize.Text = gb.ToString("0.0");

                isHandshaking = true;
                handshakeProgress = 0;
                UpdateSidebarCounts();
                UpdateQueueBannerText();
                UpdateAllUI(true);
            }
            else
            {
                isDownloading = false;
                currentNetMBs = 0;
                currentDiskMBs = 0;
                currentBufferMB = 0;
                mainProgressBar.IsAnimating = false;
                lblStatusBadge.Text = string.Format("✓ DOWNLOAD COMPLETE — CRC32 [{0}] VERIFIED", activeItem.CrcHash);
                lblStatusBadge.ForeColor = AccentGreen;
                lblSubFileStream.Text = string.Format("Stream: Package ready in Downloads\\{0}", activeItem.Name);
                btnPauseResume.Text = "↻  DOWNLOAD AGAIN";
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.NoProgress);
                UpdateAllUI(true);

                if (chkAutoShutdown.Checked)
                {
                    MessageBox.Show(
                        "All queued downloads completed!\n[Simulated Auto-Shutdown Triggered]",
                        "Download Manager V9.2",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
            }
        }

        private void BtnPauseResume_Click(object sender, EventArgs e)
        {
            if (activeItem.TotalBytes <= 0)
            {
                SwitchTab("Custom");
                lblStatusBadge.Text = "⚠ ENTER CUSTOM SIZE FIRST";
                lblStatusBadge.ForeColor = AccentAmber;
                txtCustomSize.Focus();
                return;
            }

            if (baseTargetSpeedMBs <= 0)
            {
                SwitchTab("Custom");
                lblStatusBadge.Text = "⚠ ENTER SPEED (MB/s) OR PICK PRESET";
                lblStatusBadge.ForeColor = AccentAmber;
                txtCustomSpeed.Focus();
                return;
            }

            if (isDownloading || isHandshaking || isPreAllocating)
            {
                isDownloading = false;
                isHandshaking = false;
                isPreAllocating = false;
                lblStatusBadge.Text = "PAUSED BY USER";
                lblStatusBadge.ForeColor = AccentAmber;
                lblSubFileStream.Text = "Stream: Paused — Sockets kept alive in standby";
                btnPauseResume.Text = "▶  RESUME DOWNLOAD";
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Paused);
                UpdateAllUI(true);
                return;
            }

            if (activeItem.DownloadedBytes >= activeItem.TotalBytes)
            {
                activeItem.DownloadedBytes = 0;
                pendingPacketBytes = 0;
                telemetryGraph.Clear();
            }

            lastTick = DateTime.Now;
            btnPauseResume.Text = "⏸  PAUSE DOWNLOAD";

            if (activeItem.DownloadedBytes <= 0)
            {
                isHandshaking = true;
                handshakeProgress = 0;
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Indeterminate);
            }
            else
            {
                isDownloading = true;
                rampUpFactor = 0.25;
                burstCooldownSec = 0.08;
                subFileCooldownSec = 0.0;
                lblStatusBadge.Text = isTurboOn ? "DOWNLOADING // ULTRA-SPEED ACTIVE" : "DOWNLOADING";
                lblStatusBadge.ForeColor = AccentCyan;
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Normal);
            }
            UpdateAllUI(true);
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            isDownloading = false;
            ResetAllPhaseFlags();
            activeItem.DownloadedBytes = 0;
            pendingPacketBytes = 0;
            currentNetMBs = 0;
            currentDiskMBs = 0;
            currentBufferMB = 0;
            peakSpeedMBs = 0;
            speedSumMBs = 0;
            speedSamplesCount = 0;
            telemetryGraph.Clear();
            threadVisualizer.ResetThreads();
            lblStatusBadge.Text = "READY";
            lblStatusBadge.ForeColor = AccentCyan;
            lblSubFileStream.Text = "Stream: Idle — Waiting for package details";
            btnPauseResume.Text = "▶  START DOWNLOAD";
            TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.NoProgress);
            UpdateAllUI(true);
        }

        private void ToggleTurboMode()
        {
            isTurboOn = !isTurboOn;
            lblSliderSpeedReadout.Text = FormatSpeed(GetEffectiveTargetSpeed());

            if (isTurboOn)
            {
                btnTurboToggle.Text = "⚡ TURBO BOOST ON";
                btnTurboToggle.BaseColor = Color.FromArgb(42, 34, 18);
                btnTurboToggle.BorderColor = AccentAmber;
                btnTurboToggle.ForeColor = AccentAmber;
                btnTurboToggle.IsPulsing = true;
                if (isDownloading) lblStatusBadge.Text = "DOWNLOADING // ULTRA-SPEED ACTIVE";
            }
            else
            {
                btnTurboToggle.Text = "⚡ TURBO BOOST OFF";
                btnTurboToggle.BaseColor = BgCard;
                btnTurboToggle.BorderColor = BorderColor;
                btnTurboToggle.ForeColor = TextMuted;
                btnTurboToggle.IsPulsing = false;
                if (isDownloading) lblStatusBadge.Text = "DOWNLOADING";
            }
            btnTurboToggle.Invalidate();
        }

        private void SetTargetSpeed(double mbPerSec)
        {
            baseTargetSpeedMBs = mbPerSec;
            txtCustomSpeed.Text = mbPerSec.ToString("0.0");
            sliderSpeed.SetValueSilently(Math.Min(mbPerSec, sliderSpeed.Maximum));
            lblSliderSpeedReadout.Text = FormatSpeed(GetEffectiveTargetSpeed());
        }

        private void ApplyCustomSizeInput()
        {
            double val;
            if (double.TryParse(txtCustomSize.Text, out val) && val > 0)
            {
                double mult = 1024.0 * 1024.0;
                if (cmbSizeUnit.SelectedIndex == 1) mult *= 1024.0;
                if (cmbSizeUnit.SelectedIndex == 2) mult *= 1024.0 * 1024.0;

                activeItem.TotalBytes = val * mult;
                if (activeItem.DownloadedBytes > activeItem.TotalBytes)
                {
                    activeItem.DownloadedBytes = activeItem.TotalBytes;
                    pendingPacketBytes = 0;
                }
            }
            else
            {
                activeItem.TotalBytes = 0;
                activeItem.DownloadedBytes = 0;
                pendingPacketBytes = 0;
            }
            UpdateSidebarCounts();
            UpdateAllUI(true);
        }

        private void ShowAddDownloadDialog()
        {
            Form dlg = new Form();
            dlg.Text = "Add Custom Download to Queue";
            dlg.Size = new Size(440, 260);
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.BackColor = BgCard;
            dlg.ForeColor = TextPrimary;

            Label l1 = new Label();
            l1.Text = "GAME / FILE NAME:";
            l1.Font = ModernTypography.Display(8.5f, FontStyle.Bold);
            l1.ForeColor = TextMuted;
            l1.BackColor = BgCard;
            l1.Location = new Point(20, 20);
            l1.AutoSize = true;
            dlg.Controls.Add(l1);

            RoundedTextBox tName = CreateDarkBox("", 20, 42, 385);
            dlg.Controls.Add(tName);

            Label l2 = new Label();
            l2.Text = "CUSTOM SIZE (GB):";
            l2.Font = ModernTypography.Display(8.5f, FontStyle.Bold);
            l2.ForeColor = TextMuted;
            l2.BackColor = BgCard;
            l2.Location = new Point(20, 86);
            l2.AutoSize = true;
            dlg.Controls.Add(l2);

            RoundedTextBox tSize = CreateDarkBox("", 20, 108, 180);
            dlg.Controls.Add(tSize);

            ModernButton bAdd = new ModernButton();
            bAdd.Text = "+ ADD TO QUEUE";
            bAdd.Size = new Size(180, 38);
            bAdd.Location = new Point(20, 162);
            bAdd.ParentColor = BgCard;
            bAdd.BaseColor = AccentBlue;
            bAdd.HoverColor = AccentBlueHover;
            bAdd.CornerRadius = 7f;
            bAdd.Font = ModernTypography.Display(9f, FontStyle.Bold);
            bAdd.Click += delegate
            {
                double sz;
                if (!double.TryParse(tSize.Text, out sz) || sz <= 0) sz = 50.0;
                string nm = string.IsNullOrWhiteSpace(tName.Text) ? "Custom Package.iso" : tName.Text;
                queueItems.Add(new DownloadTaskItem(nm, sz * 1024.0 * 1024.0 * 1024.0, queueItems.Count + 4));
                UpdateSidebarCounts();
                UpdateQueueBannerText();
                if (currentTab == "Queue") SwitchTab("Queue");
                dlg.Close();
            };
            dlg.Controls.Add(bAdd);

            ModernButton bNow = new ModernButton();
            bNow.Text = "▶ LOAD AS ACTIVE";
            bNow.Size = new Size(185, 38);
            bNow.Location = new Point(220, 162);
            bNow.ParentColor = BgCard;
            bNow.BaseColor = BgInput;
            bNow.HoverColor = AccentGreen;
            bNow.BorderColor = BorderColor;
            bNow.CornerRadius = 7f;
            bNow.Font = ModernTypography.Display(9f, FontStyle.Bold);
            bNow.Click += delegate
            {
                double sz;
                if (!double.TryParse(tSize.Text, out sz) || sz <= 0) sz = 50.0;
                string nm = string.IsNullOrWhiteSpace(tName.Text) ? "Custom Package.iso" : tName.Text;
                activeItem = new DownloadTaskItem(nm, sz * 1024.0 * 1024.0 * 1024.0, rng.Next(1, 50));
                pendingPacketBytes = 0;
                ResetAllPhaseFlags();
                picGameCover.SetSeed(activeItem.CoverSeed, null);
                txtCustomName.Text = activeItem.Name;
                lblHeroTitle.Text = activeItem.Name;
                cmbSizeUnit.SelectedIndex = 1;
                txtCustomSize.Text = sz.ToString("0.0");
                isDownloading = false;
                btnPauseResume.Text = "▶  START DOWNLOAD";
                lblStatusBadge.Text = "READY // CLICK START DOWNLOAD";
                lblStatusBadge.ForeColor = AccentCyan;
                lblSubFileStream.Text = "Stream: Ready — Click Start Download to connect";
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.NoProgress);
                UpdateSidebarCounts();
                UpdateAllUI(true);
                SwitchTab("Active");
                dlg.Close();
            };
            dlg.Controls.Add(bNow);

            dlg.ShowDialog(this);
        }

        private void ChooseCustomCoverImage()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Select Game Cover Art";
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        Image img = Image.FromFile(ofd.FileName);
                        activeItem.CustomCover = img;
                        picGameCover.SetSeed(activeItem.CoverSeed, img);
                    }
                    catch { }
                }
            }
        }

        private void UpdateAllUI(bool updateTextReadouts)
        {
            double pct = activeItem.TotalBytes > 0 ? (activeItem.DownloadedBytes / activeItem.TotalBytes) * 100.0 : 0;
            if (pct > 100) pct = 100;

            mainProgressBar.Value = pct;

            if (isDownloading && activeItem.TotalBytes > 0)
            {
                TaskbarProgressHelper.SetValue(this.Handle, (ulong)Math.Round(pct * 10.0), 1000);
            }
            else if (!isDownloading && !isHandshaking && !isPreAllocating && !isMergingChunks && !isVerifyingCrc && activeItem.DownloadedBytes > 0 && activeItem.DownloadedBytes < activeItem.TotalBytes)
            {
                TaskbarProgressHelper.SetValue(this.Handle, (ulong)Math.Round(pct * 10.0), 1000);
            }

            if (!updateTextReadouts) return;

            lblPercentBig.Text = pct.ToString("0.0") + "%";

            string sizeProgressStr = string.Format("{0}  /  {1}", FormatBytes(activeItem.DownloadedBytes), FormatBytes(activeItem.TotalBytes));
            lblHeroSizeProgress.Text = sizeProgressStr;
            lblStatusBadge.Location = new Point(lblHeroSizeProgress.Right + 14, 64);

            lblValDownloaded.Text = string.Format("{0} / {1}", FormatBytes(activeItem.DownloadedBytes), FormatBytes(activeItem.TotalBytes));
            lblValNetSpeed.Text = FormatSpeed(currentNetMBs);
            lblValDiskWrite.Text = FormatSpeed(currentDiskMBs);
            lblValPeakSpeed.Text = FormatSpeed(peakSpeedMBs);

            double avg = speedSamplesCount > 0 ? (speedSumMBs / speedSamplesCount) : currentNetMBs;
            lblValAvgSpeed.Text = FormatSpeed(avg);
            lblValBuffer.Text = string.Format("{0:0} MB RAM", currentBufferMB);

            if (isHandshaking)
            {
                lblEtaSmall.Text = "Handshaking...";
            }
            else if (isPreAllocating)
            {
                lblEtaSmall.Text = "Allocating...";
            }
            else if (isMergingChunks)
            {
                lblEtaSmall.Text = "Merging...";
            }
            else if (isVerifyingCrc)
            {
                lblEtaSmall.Text = "Verifying...";
            }
            else if (!isDownloading || currentNetMBs <= 0.01 || activeItem.TotalBytes <= 0)
            {
                lblEtaSmall.Text = (activeItem.TotalBytes > 0 && activeItem.DownloadedBytes >= activeItem.TotalBytes) ? "Completed" : "--:--:--";
            }
            else
            {
                double remBytes = activeItem.TotalBytes - activeItem.DownloadedBytes;
                double remSec = remBytes / (currentNetMBs * 1024.0 * 1024.0);
                if (remSec > 359999)
                {
                    lblEtaSmall.Text = "> 99h 59m";
                }
                else
                {
                    TimeSpan ts = TimeSpan.FromSeconds(remSec);
                    lblEtaSmall.Text = string.Format("{0:00}h {1:00}m {2:00}s", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
                }
            }
        }

        private void UpdateSidebarCounts()
        {
            int activeCount = (activeItem.TotalBytes > 0 || !string.IsNullOrWhiteSpace(txtCustomName.Text)) ? 1 : 0;
            navActive.Text = string.Format("↓   Active ({0})", activeCount);
            navQueue.Text = string.Format("⏳  Queue ({0})", queueItems.Count);
            navCompleted.Text = string.Format("✓   Completed ({0})", completedItems.Count);
        }

        private void UpdateQueueBannerText()
        {
            if (queueItems.Count == 0)
            {
                lblUpcomingQueue.Text = "UPCOMING IN QUEUE:  Empty  —  Click '+ ADD DOWNLOAD' to queue items";
            }
            else if (queueItems.Count == 1)
            {
                lblUpcomingQueue.Text = string.Format("UPCOMING IN QUEUE:  [1] {0}", queueItems[0].Name);
            }
            else
            {
                lblUpcomingQueue.Text = string.Format("UPCOMING IN QUEUE:  [1] {0}   |   [2] {1}", queueItems[0].Name, queueItems[1].Name);
            }
        }

        private string FormatBytes(double bytes)
        {
            if (bytes <= 0) return "0.00 GB";
            double tb = 1024.0 * 1024.0 * 1024.0 * 1024.0;
            double gb = 1024.0 * 1024.0 * 1024.0;
            double mb = 1024.0 * 1024.0;

            if (bytes >= tb) return string.Format("{0:0.00} TB", bytes / tb);
            if (bytes >= gb) return string.Format("{0:0.00} GB", bytes / gb);
            return string.Format("{0:0.0} MB", bytes / mb);
        }

        private string FormatSpeed(double mbPerSec)
        {
            if (mbPerSec >= 1024.0)
            {
                return string.Format("{0:0.00} GB/s", mbPerSec / 1024.0);
            }
            return string.Format("{0:0.0} MB/s", mbPerSec);
        }

        // Helper Builders
        private SidebarNavButton AddNavButton(Control parent, string text, bool selected, ref int y, EventHandler onClick)
        {
            SidebarNavButton btn = new SidebarNavButton();
            btn.Text = text;
            btn.IsSelected = selected;
            btn.Location = new Point(10, y);
            btn.Size = new Size(175, 31);
            btn.Click += onClick;
            parent.Controls.Add(btn);
            navButtons.Add(btn);
            y += 34;
            return btn;
        }

        private RoundedCardPanel CreateCard(int x, int y, int w, int h, Color parentBg, float radius)
        {
            RoundedCardPanel p = new RoundedCardPanel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.ParentColor = parentBg;
            p.CardColor = BgCard;
            p.BorderColor = BorderColor;
            p.CornerRadius = radius;
            return p;
        }

        private Label CreateMetricCol(Control parent, string title, string val, int x, int y, int w, Color valColor)
        {
            Label lt = new Label();
            lt.Text = title;
            lt.Font = ModernTypography.Display(7.3f, FontStyle.Bold);
            lt.ForeColor = TextMuted;
            lt.BackColor = BgCard;
            lt.AutoSize = true;
            lt.Location = new Point(x, y);
            parent.Controls.Add(lt);
            metricTitleLabels.Add(lt);

            Label lv = new Label();
            lv.Text = val;
            lv.Font = ModernTypography.Display(11.2f, FontStyle.Bold);
            lv.ForeColor = valColor;
            lv.BackColor = BgCard;
            lv.Size = new Size(w, 22);
            lv.Location = new Point(x, y + 15);
            parent.Controls.Add(lv);
            return lv;
        }

        private void AddCustomSmallLabel(Control parent, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = ModernTypography.Display(7.6f, FontStyle.Bold);
            l.ForeColor = TextMuted;
            l.BackColor = BgCard;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
            customSmallLabels.Add(l);
        }

        private RoundedTextBox CreateDarkBox(string text, int x, int y, int w)
        {
            RoundedTextBox tb = new RoundedTextBox();
            tb.Text = text;
            tb.Location = new Point(x, y);
            tb.Size = new Size(w, 28);
            tb.UpdateColors(BgCard, BgInput, BorderColor, TextPrimary);
            return tb;
        }

        private CheckBox CreateDarkCheckBox(string text, bool checkedState, int x, int y)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Checked = checkedState;
            cb.Font = ModernTypography.Ui(8.5f, FontStyle.Regular);
            cb.ForeColor = TextPrimary;
            cb.BackColor = BgCard;
            cb.AutoSize = true;
            cb.Location = new Point(x, y);
            return cb;
        }

        private Button CreateTitleButton(string text, Color hover)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(44, 38);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.BackColor = BgTitle;
            b.ForeColor = TextPrimary;
            b.Font = ModernTypography.Ui(9.5f, FontStyle.Regular);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void TitleBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0xA1, 0x2, 0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(BorderColor, 1))
            {
                e.Graphics.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }

    // Smooth Anti-Aliased Rounded Card Container with Optional Ambient Cover Glow
    public class RoundedCardPanel : Panel
    {
        public Color ParentColor { get; set; }
        public Color CardColor { get; set; }
        public Color BorderColor { get; set; }
        public float CornerRadius { get; set; }
        public bool EnableAmbientGlow { get; set; }
        public Color AmbientColor { get; set; }

        public RoundedCardPanel()
        {
            this.DoubleBuffered = true;
            ParentColor = Color.FromArgb(14, 17, 23);
            CardColor = Color.FromArgb(21, 26, 36);
            BorderColor = Color.FromArgb(38, 46, 62);
            CornerRadius = 8f;
            EnableAmbientGlow = false;
            AmbientColor = Color.FromArgb(0, 145, 245);
            this.BackColor = CardColor;
        }

        public void UpdateColors(Color parentBg, Color cardBg, Color border)
        {
            ParentColor = parentBg;
            CardColor = cardBg;
            BorderColor = border;
            this.BackColor = cardBg;
            this.Invalidate(true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush outer = new SolidBrush(ParentColor))
            {
                g.FillRectangle(outer, 0, 0, this.Width, this.Height);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (SolidBrush fill = new SolidBrush(CardColor))
            {
                RoundedGdi.FillRoundRect(g, fill, rect, CornerRadius);
            }

            if (EnableAmbientGlow)
            {
                using (GraphicsPath clipPath = RoundedGdi.CreateRoundRect(rect, CornerRadius))
                {
                    g.SetClip(clipPath);

                    using (GraphicsPath ellipsePath = new GraphicsPath())
                    {
                        ellipsePath.AddEllipse(-110f, -65f, 360f, 270f);
                        using (PathGradientBrush pgb = new PathGradientBrush(ellipsePath))
                        {
                            pgb.CenterPoint = new PointF(52f, 69f);
                            pgb.CenterColor = Color.FromArgb(58, AmbientColor.R, AmbientColor.G, AmbientColor.B);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, AmbientColor.R, AmbientColor.G, AmbientColor.B) };
                            g.FillPath(pgb, ellipsePath);
                        }
                    }

                    using (LinearGradientBrush wash = new LinearGradientBrush(
                        new RectangleF(0, 0, this.Width * 0.65f, this.Height),
                        Color.FromArgb(24, AmbientColor.R, AmbientColor.G, AmbientColor.B),
                        Color.FromArgb(0, AmbientColor.R, AmbientColor.G, AmbientColor.B),
                        LinearGradientMode.Horizontal))
                    {
                        g.FillRectangle(wash, 0, 0, this.Width * 0.65f, this.Height);
                    }

                    g.ResetClip();
                }

                using (LinearGradientBrush borderGrad = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(145, AmbientColor.R, AmbientColor.G, AmbientColor.B),
                    BorderColor,
                    LinearGradientMode.Horizontal))
                using (Pen glowPen = new Pen(borderGrad, 1.1f))
                {
                    RoundedGdi.DrawRoundRect(g, glowPen, rect, CornerRadius);
                }
            }
            else
            {
                using (Pen pen = new Pen(BorderColor, 1f))
                {
                    RoundedGdi.DrawRoundRect(g, pen, rect, CornerRadius);
                }
            }
        }
    }

    // Smooth Rounded Input Box Wrapper
    public class RoundedTextBox : Control
    {
        private TextBox innerBox;
        public Color ParentColor { get; set; }
        public Color InputColor { get; set; }
        public Color BorderColor { get; set; }
        public float CornerRadius { get; set; }

        public new event EventHandler TextChanged;

        public override string Text
        {
            get { return innerBox.Text; }
            set { innerBox.Text = value; }
        }

        public RoundedTextBox()
        {
            this.DoubleBuffered = true;
            ParentColor = Color.FromArgb(21, 26, 36);
            InputColor = Color.FromArgb(13, 16, 23);
            BorderColor = Color.FromArgb(38, 46, 62);
            CornerRadius = 6f;

            innerBox = new TextBox();
            innerBox.BorderStyle = BorderStyle.None;
            innerBox.Font = ModernTypography.Display(9.8f, FontStyle.Regular);
            innerBox.BackColor = InputColor;
            innerBox.ForeColor = Color.White;
            innerBox.Location = new Point(9, 6);
            innerBox.TextChanged += delegate
            {
                if (TextChanged != null) TextChanged(this, EventArgs.Empty);
            };
            this.Controls.Add(innerBox);

            this.Click += delegate { innerBox.Focus(); };
        }

        public new void Focus()
        {
            innerBox.Focus();
        }

        public void UpdateColors(Color parentBg, Color inputBg, Color border, Color textCol)
        {
            ParentColor = parentBg;
            InputColor = inputBg;
            BorderColor = border;
            innerBox.BackColor = inputBg;
            innerBox.ForeColor = textCol;
            this.Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (innerBox != null)
            {
                innerBox.Width = Math.Max(10, this.Width - 18);
                innerBox.Top = Math.Max(2, (this.Height - innerBox.Height) / 2);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush outer = new SolidBrush(ParentColor))
            {
                g.FillRectangle(outer, 0, 0, this.Width, this.Height);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (SolidBrush fill = new SolidBrush(InputColor))
            {
                RoundedGdi.FillRoundRect(g, fill, rect, CornerRadius);
            }
            using (Pen pen = new Pen(BorderColor, 1f))
            {
                RoundedGdi.DrawRoundRect(g, pen, rect, CornerRadius);
            }
        }
    }

    // Smooth Rounded Pill Status Badge (Supports Transparent Parent Glow)
    public class RoundedBadgeLabel : Control
    {
        public Color BadgeColor { get; set; }
        public float CornerRadius { get; set; }

        public RoundedBadgeLabel()
        {
            this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            this.DoubleBuffered = true;
            this.BackColor = Color.Transparent;
            BadgeColor = Color.FromArgb(16, 42, 58);
            CornerRadius = 6f;
        }

        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                if (this.Font != null)
                {
                    Size sz = TextRenderer.MeasureText(value ?? "", this.Font);
                    this.Size = new Size(sz.Width + 14, sz.Height + 6);
                }
                this.Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (SolidBrush bg = new SolidBrush(BadgeColor))
            {
                RoundedGdi.FillRoundRect(g, bg, rect, CornerRadius);
            }

            TextRenderer.DrawText(g, this.Text, this.Font, new Rectangle(0, 0, this.Width, this.Height), this.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // Theme Preview Card Control (Compact 2x4 Grid Ready)
    public class ThemeCardControl : Control
    {
        public ThemePreset Preset { get; private set; }
        public bool IsActive { get; set; }
        public Color ParentColor { get; set; }
        private bool hovered = false;

        public ThemeCardControl(ThemePreset preset)
        {
            Preset = preset;
            ParentColor = Color.FromArgb(14, 17, 23);
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; this.Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; this.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush outer = new SolidBrush(ParentColor))
            {
                g.FillRectangle(outer, 0, 0, this.Width, this.Height);
            }

            RectangleF cardRect = new RectangleF(1f, 1f, this.Width - 2.5f, this.Height - 2.5f);
            using (SolidBrush bg = new SolidBrush(Preset.BgCard))
            {
                RoundedGdi.FillRoundRect(g, bg, cardRect, 8f);
            }

            int prevH = 52;
            RectangleF winRect = new RectangleF(12, 10, this.Width - 24, prevH);
            using (SolidBrush winBr = new SolidBrush(Preset.BgWindow))
            {
                RoundedGdi.FillRoundRect(g, winBr, winRect, 6f);
            }

            using (GraphicsPath prevClip = RoundedGdi.CreateRoundRect(winRect, 6f))
            {
                g.SetClip(prevClip);
                using (SolidBrush sideBr = new SolidBrush(Preset.BgSidebar))
                {
                    g.FillRectangle(sideBr, 12, 10, 62, prevH);
                }
                using (SolidBrush activeNav = new SolidBrush(Preset.NavSelectedBg))
                {
                    RoundedGdi.FillRoundRect(g, activeNav, new RectangleF(16, 16, 54, 11), 3.5f);
                }
                using (SolidBrush barAccent = new SolidBrush(Preset.AccentPrimary))
                {
                    RoundedGdi.FillRoundRect(g, barAccent, new RectangleF(16, 18, 2.5f, 7), 1.2f);
                }

                RectangleF pRect = new RectangleF(86, 40, this.Width - 110, 10);
                using (SolidBrush pBg = new SolidBrush(Preset.BgInput))
                {
                    RoundedGdi.FillRoundRect(g, pBg, pRect, 3.5f);
                }
                RectangleF fillRect = new RectangleF(86, 40, pRect.Width * 0.68f, 10);
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    fillRect, Preset.AccentPrimary, Preset.AccentSecondary, LinearGradientMode.Horizontal))
                {
                    RoundedGdi.FillRoundRect(g, grad, fillRect, 3.5f);
                }
                g.ResetClip();
            }

            Color[] swatches = new Color[] { Preset.AccentPrimary, Preset.AccentSecondary, Preset.AccentIce, Preset.AccentGreen };
            for (int i = 0; i < swatches.Length; i++)
            {
                using (SolidBrush sb = new SolidBrush(swatches[i]))
                {
                    g.FillEllipse(sb, 86 + i * 19, 18, 10, 10);
                }
            }

            using (Font fTitle = ModernTypography.Display(10.5f, FontStyle.Bold))
            using (SolidBrush bTitle = new SolidBrush(Preset.TextPrimary))
            {
                g.DrawString(Preset.Name, fTitle, bTitle, 12, 70);
            }

            using (Font fSub = ModernTypography.Ui(7.9f, FontStyle.Regular))
            using (SolidBrush bSub = new SolidBrush(Preset.TextMuted))
            {
                g.DrawString(Preset.Subtitle, fSub, bSub, new RectangleF(12, 92, this.Width - 24, 34));
            }

            if (IsActive)
            {
                string badge = "ACTIVE";
                RectangleF badgeRect = new RectangleF(this.Width - 70, 70, 58, 18);
                using (Font fb = ModernTypography.Display(7.2f, FontStyle.Bold))
                using (SolidBrush bb = new SolidBrush(Preset.AccentPrimary))
                {
                    RoundedGdi.FillRoundRect(g, bb, badgeRect, 5f);
                    TextRenderer.DrawText(g, badge, fb, new Rectangle(this.Width - 70, 70, 58, 18), Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            else if (Preset.IsDynamicCoverSync)
            {
                string badge = "AUTO SYNC";
                RectangleF badgeRect = new RectangleF(this.Width - 84, 70, 72, 18);
                using (Font fb = ModernTypography.Display(7.0f, FontStyle.Bold))
                using (SolidBrush bb = new SolidBrush(Preset.BadgeBg))
                using (SolidBrush fg = new SolidBrush(Preset.AccentIce))
                {
                    RoundedGdi.FillRoundRect(g, bb, badgeRect, 5f);
                    TextRenderer.DrawText(g, badge, fb, new Rectangle(this.Width - 84, 70, 72, 18), Preset.AccentIce,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            Color borderCol = IsActive ? Preset.AccentPrimary : (hovered ? Preset.AccentSecondary : Preset.BorderColor);
            float borderThick = IsActive ? 1.8f : 1f;
            using (Pen pen = new Pen(borderCol, borderThick))
            {
                RoundedGdi.DrawRoundRect(g, pen, cardRect, 8f);
            }
        }
    }

    // Custom Cover Thumbnail Box with Dominant Color Extraction for Ambient Glow & Chameleon Theme
    public class CoverArtBox : Control
    {
        private int seed = 1;
        private Image customImg = null;
        public Color BorderColor { get; set; }
        public float CornerRadius { get; set; }
        public Color DominantColor { get; private set; }
        public event Action<Image> ImageDropped;
        public event Action<Color> DominantColorChanged;

        public CoverArtBox()
        {
            this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            this.DoubleBuffered = true;
            this.AllowDrop = true;
            this.BackColor = Color.Transparent;
            BorderColor = Color.FromArgb(65, 80, 105);
            CornerRadius = 7f;
            DominantColor = Color.FromArgb(200, 50, 125);
        }

        public void SetSeed(int s, Image img)
        {
            seed = s;
            customImg = img;
            DominantColor = ExtractDominantColor(img, s);
            if (DominantColorChanged != null) DominantColorChanged(DominantColor);
            this.Invalidate();
        }

        private static Color ExtractDominantColor(Image img, int fallbackSeed)
        {
            if (img == null)
            {
                return (fallbackSeed % 2 == 1)
                    ? Color.FromArgb(215, 55, 135)
                    : Color.FromArgb(0, 145, 245);
            }

            try
            {
                using (Bitmap bmp = new Bitmap(24, 24))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        g.DrawImage(img, 0, 0, 24, 24);
                    }

                    double rSum = 0, gSum = 0, bSum = 0, weightSum = 0;
                    double fallbackR = 0, fallbackG = 0, fallbackB = 0;
                    int count = 0;

                    for (int y = 0; y < 24; y++)
                    {
                        for (int x = 0; x < 24; x++)
                        {
                            Color c = bmp.GetPixel(x, y);
                            fallbackR += c.R;
                            fallbackG += c.G;
                            fallbackB += c.B;
                            count++;

                            float sat = c.GetSaturation();
                            float bri = c.GetBrightness();
                            if (bri > 0.14f && bri < 0.92f)
                            {
                                double w = 0.2 + (sat * sat * 3.0);
                                rSum += c.R * w;
                                gSum += c.G * w;
                                bSum += c.B * w;
                                weightSum += w;
                            }
                        }
                    }

                    if (weightSum > 0.1)
                    {
                        return Color.FromArgb(
                            Math.Min(255, (int)(rSum / weightSum)),
                            Math.Min(255, (int)(gSum / weightSum)),
                            Math.Min(255, (int)(bSum / weightSum)));
                    }
                    if (count > 0)
                    {
                        return Color.FromArgb(
                            (int)(fallbackR / count),
                            (int)(fallbackG / count),
                            (int)(fallbackB / count));
                    }
                }
            }
            catch { }

            return Color.FromArgb(0, 145, 245);
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            try
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    Image img = Image.FromFile(files[0]);
                    SetSeed(seed, img);
                    if (ImageDropped != null) ImageDropped(img);
                }
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (GraphicsPath clipPath = RoundedGdi.CreateRoundRect(rect, CornerRadius))
            {
                g.SetClip(clipPath);

                if (customImg != null && customImg.Width > 0 && customImg.Height > 0)
                {
                    float scaleX = (float)this.Width / customImg.Width;
                    float scaleY = (float)this.Height / customImg.Height;
                    float scale = Math.Max(scaleX, scaleY);

                    float drawW = customImg.Width * scale;
                    float drawH = customImg.Height * scale;
                    float drawX = (this.Width - drawW) / 2f;
                    float drawY = (this.Height - drawH) / 2f;

                    Rectangle destRect = new Rectangle(
                        (int)Math.Round(drawX),
                        (int)Math.Round(drawY),
                        (int)Math.Round(drawW),
                        (int)Math.Round(drawH));

                    using (ImageAttributes wrapAttr = new ImageAttributes())
                    {
                        wrapAttr.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(customImg, destRect, 0, 0, customImg.Width, customImg.Height, GraphicsUnit.Pixel, wrapAttr);
                    }
                }
                else
                {
                    Color c1 = seed % 2 == 1 ? Color.FromArgb(190, 45, 120) : Color.FromArgb(0, 120, 215);
                    Color c2 = seed % 2 == 1 ? Color.FromArgb(45, 25, 95) : Color.FromArgb(15, 30, 60);
                    using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, this.Width, this.Height), c1, c2, 45f))
                    {
                        g.FillRectangle(br, 0, 0, this.Width, this.Height);
                    }

                    using (SolidBrush sun = new SolidBrush(Color.FromArgb(180, 255, 190, 90)))
                    {
                        g.FillEllipse(sun, 21, 16, 33, 33);
                    }
                    using (SolidBrush ground = new SolidBrush(Color.FromArgb(20, 22, 34)))
                    {
                        g.FillRectangle(ground, 0, 64, this.Width, 36);
                    }
                    using (Font f = ModernTypography.Display(8.5f, FontStyle.Bold))
                    using (SolidBrush txt = new SolidBrush(Color.White))
                    {
                        g.DrawString("SANDBOX", f, txt, 8, 72);
                    }
                }

                g.ResetClip();
            }

            using (Pen border = new Pen(BorderColor, 1f))
            {
                RoundedGdi.DrawRoundRect(g, border, rect, CornerRadius);
            }
        }
    }

    // Striped Gradient Progress Bar with Specular Light Glint
    public class SegmentedProgressBar : Control
    {
        private double _value = 0;
        private float stripeOffset = 0;
        private float glintPhase = -0.35f;
        public bool IsAnimating { get; set; }
        public float CornerRadius { get; set; }

        private Color colBg = Color.FromArgb(13, 16, 23);
        private Color colBorder = Color.FromArgb(42, 52, 70);
        private Color colStart = Color.FromArgb(0, 130, 250);
        private Color colEnd = Color.FromArgb(0, 225, 255);

        public void UpdateTheme(Color bg, Color border, Color start, Color end)
        {
            colBg = bg;
            colBorder = border;
            colStart = start;
            colEnd = end;
            this.Invalidate();
        }

        public void StepAnimation(double dt)
        {
            if (IsAnimating)
            {
                stripeOffset += (float)(dt * 68.0);
                if (stripeOffset >= 24f) stripeOffset -= 24f;

                glintPhase += (float)(dt * 0.65);
                if (glintPhase > 1.45f) glintPhase = -0.35f;
                this.Invalidate();
            }
        }

        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(0, Math.Min(100, value));
                if (Math.Abs(_value - clamped) > 0.001)
                {
                    _value = clamped;
                    this.Invalidate();
                }
            }
        }

        public SegmentedProgressBar()
        {
            this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            this.DoubleBuffered = true;
            this.BackColor = Color.Transparent;
            CornerRadius = 6f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF trackRect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (SolidBrush bg = new SolidBrush(colBg))
            {
                RoundedGdi.FillRoundRect(g, bg, trackRect, CornerRadius);
            }

            int fillW = (int)((_value / 100.0) * (this.Width - 2));
            if (fillW > 2)
            {
                using (GraphicsPath trackClip = RoundedGdi.CreateRoundRect(new RectangleF(1f, 1f, this.Width - 2f, this.Height - 2f), Math.Max(2f, CornerRadius - 1f)))
                {
                    g.SetClip(trackClip);
                    RectangleF fillRect = new RectangleF(1f, 1f, fillW, this.Height - 2f);
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        fillRect, colStart, colEnd, LinearGradientMode.Horizontal))
                    {
                        RoundedGdi.FillRoundRect(g, grad, fillRect, Math.Max(2f, CornerRadius - 1f));
                    }

                    using (GraphicsPath fillClip = RoundedGdi.CreateRoundRect(fillRect, Math.Max(2f, CornerRadius - 1f)))
                    {
                        g.SetClip(fillClip, CombineMode.Intersect);
                        using (Pen stripePen = new Pen(Color.FromArgb(34, 255, 255, 255), 6))
                        {
                            for (float x = -24 + stripeOffset; x < fillW + 24; x += 24)
                            {
                                g.DrawLine(stripePen, x, this.Height, x + 14, 0);
                            }
                        }

                        if (IsAnimating && fillW > 18)
                        {
                            float glintW = 90f;
                            float gx = (glintPhase * (fillW + glintW)) - glintW;
                            RectangleF gRect = new RectangleF(gx, 0, glintW, this.Height);
                            using (LinearGradientBrush glintBrush = new LinearGradientBrush(
                                gRect,
                                Color.FromArgb(0, 255, 255, 255),
                                Color.FromArgb(85, 255, 255, 255),
                                LinearGradientMode.Horizontal))
                            {
                                ColorBlend cb = new ColorBlend();
                                cb.Positions = new float[] { 0f, 0.5f, 1f };
                                cb.Colors = new Color[]
                                {
                                    Color.FromArgb(0, 255, 255, 255),
                                    Color.FromArgb(88, 255, 255, 255),
                                    Color.FromArgb(0, 255, 255, 255)
                                };
                                glintBrush.InterpolationColors = cb;
                                g.FillRectangle(glintBrush, gRect);
                            }
                        }
                    }
                    g.ResetClip();
                }
            }

            using (Pen border = new Pen(colBorder, 1f))
            {
                RoundedGdi.DrawRoundRect(g, border, trackRect, CornerRadius);
            }
        }
    }

    // Compact 2x16 (32 Threads) Multi-Stream Visualizer
    public class ThreadVisualizer : Control
    {
        private double[] threadFill = new double[32];
        private bool[] threadMerged = new bool[32];
        private Random rnd = new Random();

        private Color colMerged = Color.FromArgb(34, 197, 94);
        private Color colHead = Color.FromArgb(110, 240, 255);
        private Color colFill = Color.FromArgb(0, 175, 240);
        private Color colEmpty = Color.FromArgb(32, 40, 54);

        public void UpdateTheme(Color merged, Color head, Color fill, Color empty)
        {
            colMerged = merged;
            colHead = head;
            colFill = fill;
            colEmpty = empty;
            this.Invalidate();
        }

        public ThreadVisualizer()
        {
            this.DoubleBuffered = true;
            ResetThreads();
        }

        public void ResetThreads()
        {
            for (int i = 0; i < 32; i++)
            {
                threadFill[i] = 0.0;
                threadMerged[i] = false;
            }
            this.Invalidate();
        }

        public void SetConnectionProgress(int connectedCount)
        {
            for (int i = 0; i < 32; i++)
            {
                threadMerged[i] = false;
                threadFill[i] = i < connectedCount ? 0.25 : 0.0;
            }
            this.Invalidate();
        }

        public void SetMergedProgress(int mergedCount)
        {
            for (int i = 0; i < 32; i++)
            {
                threadMerged[i] = i < mergedCount;
                threadFill[i] = 1.0;
            }
            this.Invalidate();
        }

        public void StepThreads(double speedMBs, bool active)
        {
            if (active && speedMBs > 0.05)
            {
                double speedScale = Math.Min(3.0, Math.Max(0.3, speedMBs / 250.0));
                for (int i = 0; i < 32; i++)
                {
                    threadMerged[i] = false;
                    double delta = (0.01 + rnd.NextDouble() * 0.04) * speedScale;
                    threadFill[i] += delta;
                    if (threadFill[i] > 1.0) threadFill[i] = 0.1 + rnd.NextDouble() * 0.25;
                }
            }
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int rows = 2;
            int cols = 16;
            int gapX = 6;
            int gapY = 4;
            int cellW = (this.Width - (cols - 1) * gapX) / cols;
            int cellH = (this.Height - (rows - 1) * gapY) / rows;
            int segments = 8;

            using (SolidBrush bMerged = new SolidBrush(colMerged))
            using (SolidBrush bHead = new SolidBrush(colHead))
            using (SolidBrush bFill = new SolidBrush(colFill))
            using (SolidBrush bEmpty = new SolidBrush(colEmpty))
            {
                for (int idx = 0; idx < 32; idx++)
                {
                    int r = idx / cols;
                    int c = idx % cols;
                    int x = c * (cellW + gapX);
                    int y = r * (cellH + gapY);

                    int activeSegs = (int)(threadFill[idx] * segments);
                    int segW = Math.Max(2, (cellW - (segments - 1) * 1) / segments);

                    for (int s = 0; s < segments; s++)
                    {
                        SolidBrush brush;
                        if (threadMerged[idx])
                        {
                            brush = bMerged;
                        }
                        else if (threadFill[idx] > 0.01 && s < activeSegs)
                        {
                            brush = (s == activeSegs - 1) ? bHead : bFill;
                        }
                        else
                        {
                            brush = bEmpty;
                        }

                        RoundedGdi.FillRoundRect(g, brush, new RectangleF(x + s * (segW + 1), y, segW, cellH), 1.5f);
                    }
                }
            }
        }
    }

    // 3-Line Smooth Telemetry Chart with Interactive Hover Crosshair HUD
    public class MultiTelemetryGraph : Control
    {
        private List<double> netList = new List<double>();
        private List<double> diskList = new List<double>();
        private List<double> bufList = new List<double>();
        private const int MaxPts = 110;

        private bool isHovering = false;
        private int hoverMouseX = -1;

        public Color ParentColor { get; set; }
        public float CornerRadius { get; set; }

        private Color colBg = Color.FromArgb(13, 16, 23);
        private Color colGrid = Color.FromArgb(26, 33, 46);
        private Color colNet = Color.FromArgb(0, 204, 255);
        private Color colFillBottom = Color.FromArgb(0, 120, 242);
        private Color colDisk = Color.FromArgb(34, 197, 94);
        private Color colBuf = Color.FromArgb(245, 158, 11);
        private Color colAxisText = Color.FromArgb(125, 140, 162);

        public void UpdateTheme(Color parentBg, Color bg, Color grid, Color net, Color fillBottom, Color disk, Color buf, Color axisText)
        {
            ParentColor = parentBg;
            colBg = bg;
            colGrid = grid;
            colNet = net;
            colFillBottom = fillBottom;
            colDisk = disk;
            colBuf = buf;
            colAxisText = axisText;
            this.Invalidate();
        }

        public MultiTelemetryGraph()
        {
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Cross;
            ParentColor = Color.FromArgb(21, 26, 36);
            CornerRadius = 6f;
        }

        public void AddSample(double net, double disk, double buf)
        {
            netList.Add(net);
            diskList.Add(disk);
            bufList.Add(buf);
            if (netList.Count > MaxPts) netList.RemoveAt(0);
            if (diskList.Count > MaxPts) diskList.RemoveAt(0);
            if (bufList.Count > MaxPts) bufList.RemoveAt(0);
            this.Invalidate();
        }

        public void Clear()
        {
            netList.Clear();
            diskList.Clear();
            bufList.Clear();
            this.Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            isHovering = true;
            hoverMouseX = e.X;
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovering = false;
            hoverMouseX = -1;
            this.Invalidate();
        }

        private string FormatCompactSpeed(double mbPerSec)
        {
            if (mbPerSec >= 1024.0) return string.Format("{0:0.00} GB/s", mbPerSec / 1024.0);
            return string.Format("{0:0.0} MB/s", mbPerSec);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush outer = new SolidBrush(ParentColor))
            {
                g.FillRectangle(outer, 0, 0, this.Width, this.Height);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (GraphicsPath clipPath = RoundedGdi.CreateRoundRect(rect, CornerRadius))
            {
                g.SetClip(clipPath);

                using (SolidBrush bg = new SolidBrush(colBg))
                {
                    g.FillRectangle(bg, 0, 0, this.Width, this.Height);
                }

                using (Pen grid = new Pen(colGrid, 1))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        int gy = (this.Height * i) / 4;
                        g.DrawLine(grid, 0, gy, this.Width, gy);
                    }
                }

                double maxVal = 10.0;
                for (int i = 0; i < netList.Count; i++)
                {
                    if (netList[i] > maxVal) maxVal = netList[i];
                    if (diskList[i] > maxVal) maxVal = diskList[i];
                    if (bufList[i] > maxVal) maxVal = bufList[i];
                }
                maxVal *= 1.15;

                if (netList.Count >= 2)
                {
                    PointF[] pNet = new PointF[netList.Count];
                    PointF[] pDisk = new PointF[diskList.Count];
                    PointF[] pBuf = new PointF[bufList.Count];

                    float stepX = (float)this.Width / (MaxPts - 1);
                    float startX = this.Width - ((netList.Count - 1) * stepX);

                    for (int i = 0; i < netList.Count; i++)
                    {
                        float x = startX + i * stepX;
                        pNet[i] = new PointF(x, this.Height - 3 - (float)((netList[i] / maxVal) * (this.Height - 10)));
                        pDisk[i] = new PointF(x, this.Height - 3 - (float)((diskList[i] / maxVal) * (this.Height - 10)));
                        pBuf[i] = new PointF(x, this.Height - 3 - (float)((bufList[i] / maxVal) * (this.Height - 10)));
                    }

                    List<PointF> area = new List<PointF>(pNet);
                    area.Add(new PointF(pNet[pNet.Length - 1].X, this.Height));
                    area.Add(new PointF(pNet[0].X, this.Height));

                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        new Rectangle(0, 0, this.Width, this.Height),
                        Color.FromArgb(65, colNet.R, colNet.G, colNet.B),
                        Color.FromArgb(5, colFillBottom.R, colFillBottom.G, colFillBottom.B),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPolygon(fill, area.ToArray());
                    }

                    using (Pen penBuf = new Pen(colBuf, 1.5f)) g.DrawLines(penBuf, pBuf);
                    using (Pen penDisk = new Pen(colDisk, 1.8f)) g.DrawLines(penDisk, pDisk);
                    using (Pen penNet = new Pen(colNet, 2.1f)) g.DrawLines(penNet, pNet);

                    if (isHovering && hoverMouseX >= startX - stepX)
                    {
                        int idx = (int)Math.Round((hoverMouseX - startX) / stepX);
                        idx = Math.Max(0, Math.Min(netList.Count - 1, idx));
                        float cx = pNet[idx].X;

                        using (Pen laserPen = new Pen(Color.FromArgb(140, colNet.R, colNet.G, colNet.B), 1.2f))
                        {
                            laserPen.DashStyle = DashStyle.Dash;
                            g.DrawLine(laserPen, cx, 4, cx, this.Height - 4);
                        }

                        PointF[] nodes = new PointF[] { pNet[idx], pDisk[idx], pBuf[idx] };
                        Color[] nodeCols = new Color[] { colNet, colDisk, colBuf };
                        for (int n = 0; n < 3; n++)
                        {
                            using (SolidBrush halo = new SolidBrush(Color.FromArgb(75, nodeCols[n].R, nodeCols[n].G, nodeCols[n].B)))
                            using (SolidBrush core = new SolidBrush(nodeCols[n]))
                            using (Pen ring = new Pen(Color.White, 1.2f))
                            {
                                g.FillEllipse(halo, nodes[n].X - 7, nodes[n].Y - 7, 14, 14);
                                g.FillEllipse(core, nodes[n].X - 3.5f, nodes[n].Y - 3.5f, 7, 7);
                                g.DrawEllipse(ring, nodes[n].X - 3.5f, nodes[n].Y - 3.5f, 7, 7);
                            }
                        }

                        float boxW = 152f;
                        float boxH = 74f;
                        float boxX = (cx + 14f + boxW > this.Width - 6f) ? (cx - boxW - 14f) : (cx + 14f);
                        float boxY = 12f;
                        RectangleF hudRect = new RectangleF(boxX, boxY, boxW, boxH);

                        using (SolidBrush hudBg = new SolidBrush(Color.FromArgb(228, colBg.R, colBg.G, colBg.B)))
                        using (Pen hudBorder = new Pen(Color.FromArgb(150, colNet.R, colNet.G, colNet.B), 1f))
                        {
                            RoundedGdi.FillRoundRect(g, hudBg, hudRect, 6f);
                            RoundedGdi.DrawRoundRect(g, hudBorder, hudRect, 6f);
                        }

                        double secsAgo = (netList.Count - 1 - idx) * 0.24;
                        string timeText = secsAgo < 0.3 ? "TELEMETRY • LIVE" : string.Format("HISTORY • -{0:0.0}s", secsAgo);
                        double ramMb = bufList[idx] / 0.45;

                        using (Font fHdr = ModernTypography.Display(7.2f, FontStyle.Bold))
                        using (Font fRow = ModernTypography.Display(8.2f, FontStyle.Bold))
                        using (SolidBrush bMuted = new SolidBrush(colAxisText))
                        using (SolidBrush bNet = new SolidBrush(colNet))
                        using (SolidBrush bDisk = new SolidBrush(colDisk))
                        using (SolidBrush bBuf = new SolidBrush(colBuf))
                        {
                            g.DrawString(timeText, fHdr, bMuted, boxX + 9, boxY + 6);
                            g.DrawString("NET   : " + FormatCompactSpeed(netList[idx]), fRow, bNet, boxX + 9, boxY + 22);
                            g.DrawString("DISK  : " + FormatCompactSpeed(diskList[idx]), fRow, bDisk, boxX + 9, boxY + 38);
                            g.DrawString(string.Format("CACHE : {0:0} MB", ramMb), fRow, bBuf, boxX + 9, boxY + 54);
                        }
                    }
                }

                using (Font f = ModernTypography.Display(7.8f, FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(colAxisText))
                {
                    string topLbl = maxVal >= 1024 ? string.Format("{0:0.00} GB/s", maxVal / 1024.0) : string.Format("{0:0.0} MB/s", maxVal);
                    string midLbl = (maxVal / 2.0) >= 1024 ? string.Format("{0:0.00} GB/s", (maxVal / 2.0) / 1024.0) : string.Format("{0:0.0} MB/s", maxVal / 2.0);
                    g.DrawString(topLbl, f, tb, 6, 3);
                    g.DrawString(midLbl, f, tb, 6, (this.Height / 2) - 6);
                    g.DrawString("0 MB/s", f, tb, 6, this.Height - 16);
                }

                g.ResetClip();
            }

            using (Pen borderPen = new Pen(colGrid, 1f))
            {
                RoundedGdi.DrawRoundRect(g, borderPen, rect, CornerRadius);
            }
        }
    }

    // Sidebar Navigation Item (Rounded Pill Highlight)
    public class SidebarNavButton : Control
    {
        private bool _selected = false;
        private bool hovered = false;

        private Color colNormalBg = Color.FromArgb(17, 21, 29);
        private Color colSelectedBg = Color.FromArgb(24, 42, 68);
        private Color colHoverBg = Color.FromArgb(24, 30, 42);
        private Color colIndicator = Color.FromArgb(0, 150, 255);
        private Color colSelectedFg = Color.FromArgb(90, 200, 255);
        private Color colNormalFg = Color.FromArgb(180, 192, 210);

        public void UpdateTheme(Color normalBg, Color selectedBg, Color hoverBg, Color indicator, Color selectedFg, Color normalFg)
        {
            colNormalBg = normalBg;
            colSelectedBg = selectedBg;
            colHoverBg = hoverBg;
            colIndicator = indicator;
            colSelectedFg = selectedFg;
            colNormalFg = normalFg;
            this.Invalidate();
        }

        public bool IsSelected
        {
            get { return _selected; }
            set { _selected = value; this.Invalidate(); }
        }

        public SidebarNavButton()
        {
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Hand;
            this.Font = ModernTypography.Ui(9f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; this.Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; this.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush baseOuter = new SolidBrush(colNormalBg))
            {
                g.FillRectangle(baseOuter, 0, 0, this.Width, this.Height);
            }

            if (_selected || hovered)
            {
                Color pillBg = _selected ? colSelectedBg : colHoverBg;
                using (SolidBrush b = new SolidBrush(pillBg))
                {
                    RoundedGdi.FillRoundRect(g, b, new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f), 6f);
                }
            }

            if (_selected)
            {
                using (SolidBrush bar = new SolidBrush(colIndicator))
                {
                    RoundedGdi.FillRoundRect(g, bar, new RectangleF(1f, 5f, 3f, this.Height - 10f), 1.5f);
                }
            }

            Color fg = _selected ? colSelectedFg : colNormalFg;
            TextRenderer.DrawText(g, this.Text, this.Font, new Rectangle(12, 0, this.Width - 14, this.Height), fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }

    // Modern Rounded Flat Button with Optional Breathing Pulse Aura
    public class ModernButton : Control
    {
        public Color ParentColor { get; set; }
        public Color BaseColor { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderColor { get; set; }
        public Color PulseColor { get; set; }
        public bool IsPulsing { get; set; }
        public float CornerRadius { get; set; }
        private bool hovered = false;
        private double pulseRadians = 0;

        public ModernButton()
        {
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Hand;
            this.ForeColor = Color.White;
            ParentColor = Color.FromArgb(14, 17, 23);
            BaseColor = Color.FromArgb(0, 122, 245);
            HoverColor = Color.FromArgb(25, 145, 255);
            BorderColor = Color.Transparent;
            PulseColor = Color.FromArgb(245, 158, 11);
            IsPulsing = false;
            CornerRadius = 8f;
        }

        public void StepPulse(double dt)
        {
            if (IsPulsing)
            {
                pulseRadians += dt * 4.5;
                if (pulseRadians > Math.PI * 2.0) pulseRadians -= Math.PI * 2.0;
                this.Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; this.Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; this.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush outer = new SolidBrush(ParentColor))
            {
                g.FillRectangle(outer, 0, 0, this.Width, this.Height);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (SolidBrush bg = new SolidBrush(hovered ? HoverColor : BaseColor))
            {
                RoundedGdi.FillRoundRect(g, bg, rect, CornerRadius);
            }

            if (IsPulsing)
            {
                float wave = (float)((Math.Sin(pulseRadians) + 1.0) * 0.5);
                int glowAlpha = (int)(18 + wave * 38);
                int borderAlpha = (int)(130 + wave * 125);

                using (SolidBrush pulseFill = new SolidBrush(Color.FromArgb(glowAlpha, PulseColor.R, PulseColor.G, PulseColor.B)))
                {
                    RoundedGdi.FillRoundRect(g, pulseFill, rect, CornerRadius);
                }

                using (Pen pulsePen = new Pen(Color.FromArgb(borderAlpha, PulseColor.R, PulseColor.G, PulseColor.B), 1.6f))
                {
                    RoundedGdi.DrawRoundRect(g, pulsePen, rect, CornerRadius);
                }
            }
            else if (BorderColor != Color.Transparent)
            {
                using (Pen p = new Pen(BorderColor, 1f))
                {
                    RoundedGdi.DrawRoundRect(g, p, rect, CornerRadius);
                }
            }

            TextRenderer.DrawText(g, this.Text, this.Font, new Rectangle(0, 0, this.Width, this.Height), this.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // Smooth Modern Slider
    public class ModernSlider : Control
    {
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        private double _value;
        private bool dragging = false;
        public event EventHandler ValueChanged;

        private Color colTrack = Color.FromArgb(30, 38, 52);
        private Color colFill = Color.FromArgb(0, 145, 255);
        private Color colThumb = Color.FromArgb(0, 180, 255);

        public void UpdateTheme(Color track, Color fill, Color thumb)
        {
            colTrack = track;
            colFill = fill;
            colThumb = thumb;
            this.Invalidate();
        }

        public double Value
        {
            get { return _value; }
            set
            {
                _value = Math.Max(Minimum, Math.Min(Maximum, value));
                this.Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public void SetValueSilently(double val)
        {
            _value = Math.Max(Minimum, Math.Min(Maximum, val));
            this.Invalidate();
        }

        public ModernSlider()
        {
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Hand;
            Minimum = 0;
            Maximum = 100;
            _value = 0;
        }

        private void UpdateMouse(int x)
        {
            int pad = 8;
            double ratio = (double)(x - pad) / Math.Max(1, this.Width - pad * 2);
            ratio = Math.Max(0, Math.Min(1, ratio));
            Value = Minimum + ratio * (Maximum - Minimum);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { dragging = true; UpdateMouse(e.X); }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) UpdateMouse(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = 8;
            int y = this.Height / 2;
            int w = this.Width - pad * 2;

            using (Pen bg = new Pen(colTrack, 4))
            {
                bg.StartCap = LineCap.Round;
                bg.EndCap = LineCap.Round;
                g.DrawLine(bg, pad, y, pad + w, y);
            }

            double ratio = (_value - Minimum) / Math.Max(0.0001, Maximum - Minimum);
            int tx = pad + (int)(ratio * w);

            if (tx > pad)
            {
                using (Pen fg = new Pen(colFill, 4))
                {
                    fg.StartCap = LineCap.Round;
                    fg.EndCap = LineCap.Round;
                    g.DrawLine(fg, pad, y, tx, y);
                }
            }

            using (SolidBrush dot = new SolidBrush(colThumb))
            using (Pen ring = new Pen(Color.White, 2f))
            {
                g.FillEllipse(dot, tx - 6, y - 6, 12, 12);
                g.DrawEllipse(ring, tx - 6, y - 6, 12, 12);
            }
        }
    }
}

// === LIBRARY & ACHIEVEMENTS MODULE ===
namespace SandboxDownloadManagerPro
{
    public class LibraryEntry
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public double SizeGB { get; set; }
        public int Seed { get; set; }
        public Color FallbackColor { get; set; }

        public LibraryEntry(string key, string title, string category, double sizeGB, int seed, int r, int g, int b)
        {
            Key = key;
            Title = title;
            Category = category;
            SizeGB = sizeGB;
            Seed = seed;
            FallbackColor = Color.FromArgb(r, g, b);
        }
    }

    public class TrophyItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Tier { get; set; }
        public double Current { get; set; }
        public double Target { get; set; }
        public bool Unlocked { get; set; }
        public string UnlockedDate { get; set; }

        public TrophyItem(string id, string title, string desc, string tier, double target)
        {
            Id = id;
            Title = title;
            Description = desc;
            Tier = tier;
            Target = target;
            Current = 0;
            Unlocked = false;
            UnlockedDate = "";
        }
    }

    public class AchievementToastOverlay : Control
    {
        public string TitleText { get; set; }
        public string SubText { get; set; }
        public Color TierColor { get; set; }
        public Color CardBg { get; set; }
        public Color TextMain { get; set; }
        public Color TextSub { get; set; }

        public AchievementToastOverlay()
        {
            this.DoubleBuffered = true;
            this.Size = new Size(340, 72);
            this.Visible = false;
            TierColor = Color.FromArgb(250, 204, 21);
            CardBg = Color.FromArgb(21, 26, 36);
            TextMain = Color.White;
            TextSub = Color.FromArgb(148, 163, 184);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            RectangleF rect = new RectangleF(1f, 1f, this.Width - 2.5f, this.Height - 2.5f);
            using (SolidBrush bg = new SolidBrush(CardBg))
            {
                RoundedGdi.FillRoundRect(g, bg, rect, 8f);
            }
            using (Pen border = new Pen(TierColor, 1.6f))
            {
                RoundedGdi.DrawRoundRect(g, border, rect, 8f);
            }

            RectangleF badge = new RectangleF(12, 12, 48, 48);
            using (SolidBrush bBg = new SolidBrush(Color.FromArgb(40, TierColor.R, TierColor.G, TierColor.B)))
            {
                RoundedGdi.FillRoundRect(g, bBg, badge, 8f);
            }
            using (Font fIcon = new Font("Segoe UI Emoji", 16f))
            {
                TextRenderer.DrawText(g, "🏆", fIcon, new Rectangle(12, 12, 48, 48), TierColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            using (Font fHdr = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (Font fTit = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 8f, FontStyle.Regular))
            using (SolidBrush bTier = new SolidBrush(TierColor))
            using (SolidBrush bMain = new SolidBrush(TextMain))
            using (SolidBrush bSub = new SolidBrush(TextSub))
            {
                g.DrawString("ACHIEVEMENT UNLOCKED", fHdr, bTier, 70, 11);
                g.DrawString(TitleText ?? "", fTit, bMain, 70, 26);
                g.DrawString(SubText ?? "", fSub, bSub, new RectangleF(70, 45, this.Width - 80, 20));
            }
        }
    }

    public class SmoothLibraryCanvas : Control
    {
        public List<LibraryEntry> Items = new List<LibraryEntry>();
        public Dictionary<string, Bitmap> ThumbCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        public Color BgWindow = Color.FromArgb(14, 17, 23);
        public Color BgCard = Color.FromArgb(21, 26, 36);
        public Color BgInput = Color.FromArgb(13, 16, 23);
        public Color BorderColor = Color.FromArgb(38, 46, 62);
        public Color AccentPrimary = Color.FromArgb(0, 122, 245);
        public Color AccentIce = Color.FromArgb(0, 191, 253);
        public Color TextPrimary = Color.FromArgb(244, 247, 252);
        public Color TextMuted = Color.FromArgb(138, 153, 175);

        public float ScrollCurrent = 0f;
        public float ScrollTarget = 0f;
        public int MaxScroll = 0;

        private bool draggingBar = false;
        private int hoverIndex = -1;
        private int hoverBtnType = 0;

        public event Action<LibraryEntry, bool> ItemActionClicked;

        public SmoothLibraryCanvas()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.Cursor = Cursors.Default;
        }

        public void StepSmoothScroll()
        {
            float diff = ScrollTarget - ScrollCurrent;
            if (Math.Abs(diff) > 0.35f)
            {
                ScrollCurrent += diff * 0.32f;
                this.Invalidate();
            }
            else if (ScrollCurrent != ScrollTarget)
            {
                ScrollCurrent = ScrollTarget;
                this.Invalidate();
            }
        }

        public void ResetScroll()
        {
            ScrollCurrent = 0f;
            ScrollTarget = 0f;
            this.Invalidate();
        }

        private void ComputeLayout(out int cols, out int gap, out int cardW, out int cardH, out int gridW)
        {
            cols = 3;
            gap = 14;
            gridW = this.Width - 16;
            cardW = (gridW - (cols - 1) * gap) / cols;
            cardH = 136;
            int rows = (int)Math.Ceiling(Items.Count / (double)cols);
            MaxScroll = Math.Max(0, rows * (cardH + gap) - this.Height);
            if (ScrollTarget > MaxScroll) ScrollTarget = MaxScroll;
            if (ScrollCurrent > MaxScroll) ScrollCurrent = MaxScroll;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float step = e.Delta > 0 ? -120f : 120f;
            ScrollTarget = Math.Max(0f, Math.Min(MaxScroll, ScrollTarget + step));
            this.Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (e.X >= this.Width - 12 && MaxScroll > 0)
            {
                draggingBar = true;
                UpdateScrollFromBar(e.Y);
                return;
            }

            if (hoverIndex >= 0 && hoverIndex < Items.Count && hoverBtnType > 0)
            {
                if (ItemActionClicked != null)
                {
                    ItemActionClicked(Items[hoverIndex], hoverBtnType == 1);
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            draggingBar = false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingBar)
            {
                UpdateScrollFromBar(e.Y);
                return;
            }

            int cols, gap, cardW, cardH, gridW;
            ComputeLayout(out cols, out gap, out cardW, out cardH, out gridW);

            int prevIdx = hoverIndex;
            int prevBtn = hoverBtnType;
            hoverIndex = -1;
            hoverBtnType = 0;

            int sy = (int)ScrollCurrent;
            for (int i = 0; i < Items.Count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                int cx = c * (cardW + gap);
                int cy = r * (cardH + gap) - sy;
                if (cy + cardH < 0 || cy > this.Height) continue;

                Rectangle cardRect = new Rectangle(cx, cy, cardW, cardH);
                if (cardRect.Contains(e.Location))
                {
                    hoverIndex = i;
                    int tx = cx + 104;
                    int tw = cardW - 116;
                    int bw = (tw - 8) / 2;
                    Rectangle btnDl = new Rectangle(tx, cy + cardH - 36, bw, 26);
                    Rectangle btnQ = new Rectangle(tx + bw + 8, cy + cardH - 36, bw, 26);

                    if (btnDl.Contains(e.Location)) hoverBtnType = 1;
                    else if (btnQ.Contains(e.Location)) hoverBtnType = 2;
                    break;
                }
            }

            this.Cursor = (hoverBtnType > 0) ? Cursors.Hand : Cursors.Default;
            if (prevIdx != hoverIndex || prevBtn != hoverBtnType)
            {
                this.Invalidate();
            }
        }

        private void UpdateScrollFromBar(int my)
        {
            float ratio = Math.Max(0f, Math.Min(1f, (float)my / Math.Max(1, this.Height)));
            ScrollTarget = ratio * MaxScroll;
            ScrollCurrent = ScrollTarget;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (SolidBrush bg = new SolidBrush(BgWindow))
            {
                g.FillRectangle(bg, 0, 0, this.Width, this.Height);
            }

            int cols, gap, cardW, cardH, gridW;
            ComputeLayout(out cols, out gap, out cardW, out cardH, out gridW);

            int sy = (int)ScrollCurrent;

            using (Font fSize = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (Font fTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (Font fBtn = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (SolidBrush bCard = new SolidBrush(BgCard))
            using (SolidBrush bInput = new SolidBrush(BgInput))
            using (SolidBrush bAcc = new SolidBrush(AccentPrimary))
            using (SolidBrush bIce = new SolidBrush(AccentIce))
            using (SolidBrush bTxt = new SolidBrush(TextPrimary))
            using (Pen pBorder = new Pen(BorderColor, 1f))
            using (Pen pHover = new Pen(AccentPrimary, 1.3f))
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    int r = i / cols;
                    int c = i % cols;
                    int cx = c * (cardW + gap);
                    int cy = r * (cardH + gap) - sy;

                    if (cy + cardH < 0 || cy > this.Height) continue;

                    LibraryEntry item = Items[i];
                    bool isHov = (hoverIndex == i);
                    RectangleF cardRect = new RectangleF(cx + 0.5f, cy + 0.5f, cardW - 1.5f, cardH - 1.5f);

                    RoundedGdi.FillRoundRect(g, bCard, cardRect, 8f);
                    RoundedGdi.DrawRoundRect(g, isHov ? pHover : pBorder, cardRect, 8f);

                    Rectangle thumbRect = new Rectangle(cx + 10, cy + 10, 82, 116);
                    Bitmap bmp;
                    if (ThumbCache.TryGetValue(item.Key, out bmp) && bmp != null)
                    {
                        GraphicsState st = g.Save();
                        using (GraphicsPath clip = RoundedGdi.CreateRoundRect(new RectangleF(thumbRect.X, thumbRect.Y, thumbRect.Width, thumbRect.Height), 6f))
                        {
                            g.SetClip(clip, CombineMode.Intersect);
                            g.DrawImageUnscaled(bmp, thumbRect.X, thumbRect.Y);
                        }
                        g.Restore(st);
                    }
                    RoundedGdi.DrawRoundRect(g, pBorder, new RectangleF(thumbRect.X, thumbRect.Y, thumbRect.Width, thumbRect.Height), 6f);

                    int tx = cx + 104;
                    int tw = cardW - 116;

                    string sizeStr = string.Format(CultureInfo.InvariantCulture, "{0:0.0} GB  •  {1}", item.SizeGB, item.Category);
                    g.DrawString(sizeStr, fSize, bIce, tx, cy + 12);
                    g.DrawString(item.Title, fTitle, bTxt, new RectangleF(tx, cy + 32, tw, 54));

                    int bw = (tw - 8) / 2;
                    Rectangle btnDl = new Rectangle(tx, cy + cardH - 36, bw, 26);
                    Rectangle btnQ = new Rectangle(tx + bw + 8, cy + cardH - 36, bw, 26);

                    RoundedGdi.FillRoundRect(g, bAcc, new RectangleF(btnDl.X, btnDl.Y, btnDl.Width, btnDl.Height), 5f);
                    RoundedGdi.FillRoundRect(g, bInput, new RectangleF(btnQ.X, btnQ.Y, btnQ.Width, btnQ.Height), 5f);
                    RoundedGdi.DrawRoundRect(g, pBorder, new RectangleF(btnQ.X, btnQ.Y, btnQ.Width, btnQ.Height), 5f);

                    using (StringFormat sf = new StringFormat())
                    using (SolidBrush bWhite = new SolidBrush(Color.White))
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("\u25BC Download", fBtn, bWhite, new RectangleF(btnDl.X, btnDl.Y, btnDl.Width, btnDl.Height), sf);
                        g.DrawString("+ Queue", fBtn, bTxt, new RectangleF(btnQ.X, btnQ.Y, btnQ.Width, btnQ.Height), sf);
                    }
                }
            }

            RectangleF sbTrack = new RectangleF(this.Width - 8, 0, 6, this.Height);
            using (SolidBrush sbBg = new SolidBrush(BgCard))
            {
                RoundedGdi.FillRoundRect(g, sbBg, sbTrack, 3f);
            }
            if (MaxScroll > 0)
            {
                float thumbH = Math.Max(34f, this.Height * (this.Height / (float)(this.Height + MaxScroll)));
                float thumbY = (this.Height - thumbH) * (ScrollCurrent / MaxScroll);
                using (SolidBrush sbThumb = new SolidBrush(AccentPrimary))
                {
                    RoundedGdi.FillRoundRect(g, sbThumb, new RectangleF(this.Width - 8, thumbY, 6, thumbH), 3f);
                }
            }
        }
    }

    public partial class MainForm
    {
        private SidebarNavButton navLibrary;
        private SidebarNavButton navAchievements;

        private Panel pnlLibraryView;
        private Label lblLibHeader;
        private RoundedTextBox txtLibSearch;
        private List<ModernButton> libCatButtons = new List<ModernButton>();
        private SmoothLibraryCanvas libCanvas;
        private string selectedLibCategory = "All";

        private Panel pnlAchievementsView;
        private Label lblAchHeader;
        private SegmentedProgressBar achOverallBar;
        private Panel pnlAchGrid;
        private List<RoundedCardPanel> achCards = new List<RoundedCardPanel>();
        private AchievementToastOverlay toastOverlay;
        private Queue<TrophyItem> toastPendingQueue = new Queue<TrophyItem>();
        private int toastTicksRemaining = 0;

        private List<LibraryEntry> allLibraryEntries = new List<LibraryEntry>();
        private Dictionary<string, Image> rawCoverImages = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, Bitmap> scaledLibraryThumbs = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        private List<TrophyItem> trophies = new List<TrophyItem>();
        private double careerBytesTotal = 0;
        private int careerFinishedCount = 0;
        private int careerLibFinishedCount = 0;
        private double careerPeakSpeed = 0;
        private HashSet<string> usedThemeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool runUsedDialup = false;
        private bool runUsedStorm = false;

        private string TrophySavePath
        {
            get { return Path.Combine(Application.StartupPath, "V9_Achievements.dat"); }
        }

        private void ResizeLibraryAndAchievementsLayout()
        {
            if (pnlMainContainer == null) return;
            int w = Math.Max(700, pnlMainContainer.ClientSize.Width);
            int h = Math.Max(500, pnlMainContainer.ClientSize.Height);
            int padX = 20;
            int totalW = w - (padX * 2);

            if (txtLibSearch != null) txtLibSearch.Location = new Point(padX + totalW - 250, 48);
            if (libCanvas != null)
            {
                libCanvas.Location = new Point(padX, 90);
                libCanvas.Size = new Size(totalW, h - 106);
                libCanvas.Invalidate();
            }
            if (achOverallBar != null) achOverallBar.Size = new Size(totalW, 16);
            if (pnlAchGrid != null)
            {
                pnlAchGrid.Location = new Point(padX, 74);
                pnlAchGrid.Size = new Size(totalW, h - 90);
            }
            if (toastOverlay != null)
            {
                toastOverlay.Location = new Point(w - 360, h - 90);
            }
        }
        private void BuildLibraryAndAchievementsViews()
        {
            InitLibraryCatalog();
            PreloadEmbeddedCoverCache();
            InitTrophiesList();
            LoadTrophyProgress();

            pnlLibraryView = new Panel();
            pnlLibraryView.Dock = DockStyle.Fill;
            pnlLibraryView.BackColor = BgWindow;
            pnlLibraryView.Visible = false;
            pnlMainContainer.Controls.Add(pnlLibraryView);

            int padX = 20;
            int totalW = pnlMainContainer.Width - (padX * 2);

            lblLibHeader = new Label();
            lblLibHeader.Text = "EMBEDDED GAME & SOFTWARE LIBRARY (103 PACKAGES)";
            lblLibHeader.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lblLibHeader.ForeColor = TextPrimary;
            lblLibHeader.BackColor = BgWindow;
            lblLibHeader.UseMnemonic = false;
            lblLibHeader.AutoSize = true;
            lblLibHeader.Location = new Point(padX, 14);
            pnlLibraryView.Controls.Add(lblLibHeader);

            string[] cats = new string[] { "All", "AAA Games", "Classics", "Engines", "OS / Tools" };
            int cx = padX;
            for (int i = 0; i < cats.Length; i++)
            {
                string catName = cats[i];
                ModernButton btnCat = new ModernButton();
                btnCat.Text = catName;
                btnCat.Size = new Size(92, 30);
                btnCat.Location = new Point(cx, 48);
                btnCat.ParentColor = BgWindow;
                btnCat.BaseColor = (catName == "All") ? AccentBlue : BgCard;
                btnCat.HoverColor = AccentBlueHover;
                btnCat.BorderColor = BorderColor;
                btnCat.CornerRadius = 6f;
                btnCat.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
                btnCat.Click += delegate
                {
                    selectedLibCategory = catName;
                    for (int k = 0; k < libCatButtons.Count; k++)
                    {
                        libCatButtons[k].BaseColor = (libCatButtons[k].Text == selectedLibCategory) ? AccentBlue : BgCard;
                        libCatButtons[k].Invalidate();
                    }
                    FilterLibraryItems();
                };
                pnlLibraryView.Controls.Add(btnCat);
                libCatButtons.Add(btnCat);
                cx += 98;
            }

            txtLibSearch = CreateDarkBox("", padX + totalW - 250, 48, 250);
            txtLibSearch.ParentColor = BgWindow;
            txtLibSearch.TextChanged += delegate { FilterLibraryItems(); };
            pnlLibraryView.Controls.Add(txtLibSearch);

            libCanvas = new SmoothLibraryCanvas();
            libCanvas.Location = new Point(padX, 90);
            libCanvas.Size = new Size(totalW, pnlMainContainer.Height - 106);
            libCanvas.ThumbCache = scaledLibraryThumbs;
            libCanvas.ItemActionClicked += OnLibraryItemChosen;
            pnlLibraryView.Controls.Add(libCanvas);

            FilterLibraryItems();

            pnlAchievementsView = new Panel();
            pnlAchievementsView.Dock = DockStyle.Fill;
            pnlAchievementsView.BackColor = BgWindow;
            pnlAchievementsView.Visible = false;
            pnlMainContainer.Controls.Add(pnlAchievementsView);

            lblAchHeader = new Label();
            lblAchHeader.Text = "CAREER ACHIEVEMENTS & TROPHIES";
            lblAchHeader.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lblAchHeader.ForeColor = TextPrimary;
            lblAchHeader.BackColor = BgWindow;
            lblAchHeader.AutoSize = true;
            lblAchHeader.Location = new Point(padX, 14);
            pnlAchievementsView.Controls.Add(lblAchHeader);

            achOverallBar = new SegmentedProgressBar();
            achOverallBar.Location = new Point(padX, 46);
            achOverallBar.Size = new Size(totalW, 16);
            achOverallBar.CornerRadius = 6f;
            pnlAchievementsView.Controls.Add(achOverallBar);

            pnlAchGrid = new Panel();
            pnlAchGrid.Location = new Point(padX, 74);
            pnlAchGrid.Size = new Size(totalW, pnlMainContainer.Height - 90);
            pnlAchGrid.BackColor = BgWindow;
            pnlAchGrid.AutoScroll = true;
            pnlAchievementsView.Controls.Add(pnlAchGrid);

            RebuildAchievementsGrid();

            toastOverlay = new AchievementToastOverlay();
            toastOverlay.Location = new Point(pnlMainContainer.Width - 360, pnlMainContainer.Height - 90);
            pnlMainContainer.Controls.Add(toastOverlay);
            toastOverlay.BringToFront();

            pnlMainContainer.Resize += delegate { ResizeLibraryAndAchievementsLayout(); };
            ResizeLibraryAndAchievementsLayout();
            usedThemeIds.Add(activeThemeId);
        }

        private void InitLibraryCatalog()
        {
            allLibraryEntries.Add(new LibraryEntry("gta6", "Grand Theft Auto VI", "AAA Games", 208.82, 1, 236, 72, 153));
            allLibraryEntries.Add(new LibraryEntry("gtav", "Grand Theft Auto V Enhanced", "AAA Games", 114.2, 2, 34, 197, 94));
            allLibraryEntries.Add(new LibraryEntry("rdr2", "Red Dead Redemption 2", "AAA Games", 119.4, 3, 220, 38, 38));
            allLibraryEntries.Add(new LibraryEntry("rdr1", "Red Dead Redemption", "AAA Games", 11.8, 4, 185, 28, 28));
            allLibraryEntries.Add(new LibraryEntry("cyberpunk2077", "Cyberpunk 2077: Phantom Liberty", "AAA Games", 85.6, 5, 234, 179, 8));
            allLibraryEntries.Add(new LibraryEntry("re4remake", "Resident Evil 4 Remake", "AAA Games", 67.2, 6, 71, 85, 105));
            allLibraryEntries.Add(new LibraryEntry("revillage", "Resident Evil Village", "AAA Games", 38.4, 7, 100, 116, 139));
            allLibraryEntries.Add(new LibraryEntry("gowragnarok", "God of War Ragnarök", "AAA Games", 175.4, 8, 56, 189, 248));
            allLibraryEntries.Add(new LibraryEntry("spiderman2", "Marvel's Spider-Man 2", "AAA Games", 112.4, 9, 239, 68, 68));
            allLibraryEntries.Add(new LibraryEntry("tlou1", "The Last of Us Part I", "AAA Games", 79.5, 10, 132, 204, 22));
            allLibraryEntries.Add(new LibraryEntry("alanwake2", "Alan Wake 2", "AAA Games", 92.8, 11, 20, 184, 166));
            allLibraryEntries.Add(new LibraryEntry("blackmyth", "Black Myth: Wukong", "AAA Games", 128.7, 12, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("eldenring", "Elden Ring: Shadow of the Erdtree", "AAA Games", 68.9, 13, 202, 138, 4));
            allLibraryEntries.Add(new LibraryEntry("witcher3", "The Witcher 3: Next-Gen", "AAA Games", 58.4, 14, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("fh5", "Forza Horizon 5 Premium Edition", "AAA Games", 142.3, 15, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("fc26", "EA SPORTS FC 26", "AAA Games", 56.8, 16, 16, 185, 129));
            allLibraryEntries.Add(new LibraryEntry("codbo6", "Call of Duty: Black Ops 6", "AAA Games", 102.4, 17, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("bf2042", "Battlefield 2042", "AAA Games", 88.1, 18, 6, 182, 212));
            allLibraryEntries.Add(new LibraryEntry("cs2", "Counter-Strike 2", "AAA Games", 39.6, 19, 245, 158, 11));
            allLibraryEntries.Add(new LibraryEntry("pubg", "PUBG: BATTLEGROUNDS", "AAA Games", 44.2, 20, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("tlou2", "The Last of Us Part II Remastered", "AAA Games", 105.7, 35, 20, 184, 166));
            allLibraryEntries.Add(new LibraryEntry("tsushima", "Ghost of Tsushima Director's Cut", "AAA Games", 75.4, 36, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("horizonfw", "Horizon Forbidden West Complete", "AAA Games", 125.3, 37, 14, 165, 233));
            allLibraryEntries.Add(new LibraryEntry("uncharted", "Uncharted: Legacy of Thieves", "AAA Games", 126.1, 38, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("detroit", "Detroit: Become Human", "AAA Games", 55.7, 39, 56, 189, 248));
            allLibraryEntries.Add(new LibraryEntry("daysgone", "Days Gone", "AAA Games", 67.8, 40, 100, 116, 139));
            allLibraryEntries.Add(new LibraryEntry("stalker2", "S.T.A.L.K.E.R. 2: Heart of Chornobyl", "AAA Games", 155.8, 41, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("msfs2024", "Microsoft Flight Simulator 2024", "AAA Games", 150.7, 42, 59, 130, 246));
            allLibraryEntries.Add(new LibraryEntry("acshadows", "Assassin's Creed Shadows", "AAA Games", 115.2, 43, 185, 28, 28));
            allLibraryEntries.Add(new LibraryEntry("kcd2", "Kingdom Come: Deliverance II", "AAA Games", 95.4, 44, 202, 138, 4));
            allLibraryEntries.Add(new LibraryEntry("doomda", "DOOM: The Dark Ages", "AAA Games", 85.0, 45, 153, 27, 27));
            allLibraryEntries.Add(new LibraryEntry("mhwilds", "Monster Hunter Wilds", "AAA Games", 75.7, 46, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("mafia", "Mafia: The Old Country", "AAA Games", 65.2, 47, 220, 38, 38));
            allLibraryEntries.Add(new LibraryEntry("ds2", "Death Stranding 2: On The Beach", "AAA Games", 98.1, 48, 14, 165, 233));
            allLibraryEntries.Add(new LibraryEntry("silenthill2", "Silent Hill 2 Remake", "AAA Games", 50.5, 49, 71, 85, 105));
            allLibraryEntries.Add(new LibraryEntry("re2remake", "Resident Evil 2 Remake", "AAA Games", 26.1, 50, 185, 28, 28));
            allLibraryEntries.Add(new LibraryEntry("re3remake", "Resident Evil 3 Remake", "AAA Games", 24.5, 51, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("re7", "Resident Evil 7 Biohazard", "AAA Games", 32.4, 52, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("sekiro", "Sekiro: Shadows Die Twice", "AAA Games", 25.4, 53, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("arkhamknight", "Batman: Arkham Knight", "AAA Games", 55.4, 54, 148, 163, 184));
            allLibraryEntries.Add(new LibraryEntry("farcry6", "Far Cry 6", "AAA Games", 90.9, 55, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("farcry5", "Far Cry 5", "AAA Games", 48.6, 94, 59, 130, 246));
            allLibraryEntries.Add(new LibraryEntry("farcry4", "Far Cry 4", "AAA Games", 31.2, 95, 219, 39, 119));
            allLibraryEntries.Add(new LibraryEntry("farcry3", "Far Cry 3", "AAA Games", 12.4, 96, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("dyinglight2", "Dying Light 2 Stay Human", "AAA Games", 65.8, 56, 22, 163, 74));
            allLibraryEntries.Add(new LibraryEntry("mk1", "Mortal Kombat 1", "AAA Games", 110.7, 57, 234, 179, 8));
            allLibraryEntries.Add(new LibraryEntry("tekken8", "Tekken 8", "AAA Games", 95.1, 58, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("nfsunbound", "Need for Speed Unbound", "AAA Games", 42.3, 59, 34, 197, 94));
            allLibraryEntries.Add(new LibraryEntry("fortnite", "Fortnite", "AAA Games", 95.4, 74, 56, 189, 248));
            allLibraryEntries.Add(new LibraryEntry("apex", "Apex Legends", "AAA Games", 78.7, 82, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("rivals", "Marvel Rivals", "AAA Games", 52.4, 62, 239, 68, 68));
            allLibraryEntries.Add(new LibraryEntry("valorant", "VALORANT", "AAA Games", 48.3, 63, 244, 63, 94));
            allLibraryEntries.Add(new LibraryEntry("rocketleague", "Rocket League", "AAA Games", 28.1, 64, 0, 122, 245));
            allLibraryEntries.Add(new LibraryEntry("pes21", "eFootball PES 2021 Season Update", "AAA Games", 34.7, 71, 16, 185, 129));
            allLibraryEntries.Add(new LibraryEntry("fm", "Forza Motorsport", "AAA Games", 130.1, 83, 220, 38, 38));
            allLibraryEntries.Add(new LibraryEntry("sot", "Sea of Thieves", "AAA Games", 105.2, 84, 16, 185, 129));
            allLibraryEntries.Add(new LibraryEntry("pes27", "eFootball PES 2027", "AAA Games", 42.5, 85, 37, 99, 235));
            allLibraryEntries.Add(new LibraryEntry("wwe", "WWE 2K25", "AAA Games", 95.4, 86, 225, 29, 72));
            allLibraryEntries.Add(new LibraryEntry("itt", "It Takes Two", "AAA Games", 45.2, 87, 245, 158, 11));
            allLibraryEntries.Add(new LibraryEntry("aoeiv", "Age of Empires IV", "AAA Games", 95.2, 88, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("deadbyday", "Dead by Daylight", "AAA Games", 50.3, 89, 153, 27, 27));
            allLibraryEntries.Add(new LibraryEntry("amongus", "Among Us", "AAA Games", 1.2, 90, 239, 68, 68));
            allLibraryEntries.Add(new LibraryEntry("dragonball", "Dragon Ball: Sparking! ZERO", "AAA Games", 30.5, 91, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("f124", "F1 24", "AAA Games", 85.0, 92, 220, 38, 38));
            allLibraryEntries.Add(new LibraryEntry("codghosts", "Call of Duty: Ghosts", "AAA Games", 32.4, 93, 71, 85, 105));
            allLibraryEntries.Add(new LibraryEntry("assesstocorsa", "Assetto Corsa", "AAA Games", 45.0, 97, 220, 38, 38));
            allLibraryEntries.Add(new LibraryEntry("outlast2", "Outlast 2", "AAA Games", 26.4, 98, 22, 163, 74));
            allLibraryEntries.Add(new LibraryEntry("shadowtmb", "Shadow of the Tomb Raider", "AAA Games", 40.2, 99, 202, 138, 4));
            allLibraryEntries.Add(new LibraryEntry("minecraft", "Minecraft: Java & Bedrock Edition", "AAA Games", 2.5, 100, 34, 197, 94));
            allLibraryEntries.Add(new LibraryEntry("lol", "League of Legends", "AAA Games", 25.4, 101, 14, 165, 233));
            allLibraryEntries.Add(new LibraryEntry("dota", "Dota 2", "AAA Games", 55.8, 102, 185, 28, 28));
            allLibraryEntries.Add(new LibraryEntry("watchdogs2", "Watch Dogs 2", "AAA Games", 45.6, 103, 6, 182, 212));
            allLibraryEntries.Add(new LibraryEntry("watchdogs", "Watch Dogs", "AAA Games", 24.8, 104, 56, 189, 248));
            allLibraryEntries.Add(new LibraryEntry("overwatch2", "Overwatch 2", "AAA Games", 50.1, 105, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("sims4", "The Sims 4 (Complete Collection)", "AAA Games", 65.1, 106, 16, 185, 129));
            allLibraryEntries.Add(new LibraryEntry("subnautica", "Subnautica", "AAA Games", 20.0, 107, 2, 132, 199));
            allLibraryEntries.Add(new LibraryEntry("sleepingdogs", "Sleeping Dogs: Definitive Edition", "AAA Games", 20.1, 108, 239, 68, 68));
            allLibraryEntries.Add(new LibraryEntry("hitmanwoa", "Hitman: World of Assassination", "AAA Games", 75.4, 109, 185, 28, 28));
            allLibraryEntries.Add(new LibraryEntry("fallguys", "Fall Guys", "AAA Games", 8.2, 110, 236, 72, 153));


            allLibraryEntries.Add(new LibraryEntry("gta4", "Grand Theft Auto IV Complete Edition", "Classics", 13.6, 21, 148, 163, 184));
            allLibraryEntries.Add(new LibraryEntry("gtasa", "GTA: San Andreas Definitive Edition", "Classics", 18.4, 22, 22, 163, 74));
            allLibraryEntries.Add(new LibraryEntry("bo2", "Call of Duty: Black Ops II", "Classics", 16.2, 23, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("manhunt", "Manhunt: Uncut Edition", "Classics", 2.3, 24, 153, 27, 27));
            allLibraryEntries.Add(new LibraryEntry("maxpayne3", "Max Payne 3 Complete Edition", "Classics", 14.9, 25, 202, 138, 4));
            allLibraryEntries.Add(new LibraryEntry("acmirage", "Assassin's Creed Mirage", "Classics", 24.7, 26, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("hogwarts", "Hogwarts Legacy Deluxe", "Classics", 54.1, 27, 139, 92, 246));
            allLibraryEntries.Add(new LibraryEntry("starfield", "Starfield Constellation", "Classics", 78.3, 28, 59, 130, 246));
            allLibraryEntries.Add(new LibraryEntry("gtavc", "GTA Vice City Definitive Edition", "Classics", 10.5, 65, 236, 72, 153));
            allLibraryEntries.Add(new LibraryEntry("gta3", "GTA III Definitive Edition", "Classics", 5.5, 66, 234, 179, 8));
            allLibraryEntries.Add(new LibraryEntry("bully", "Bully: Scholarship Edition", "Classics", 5.2, 67, 217, 119, 6));
            allLibraryEntries.Add(new LibraryEntry("lanoire", "L.A. Noire Complete Edition", "Classics", 14.5, 68, 202, 138, 4));
            allLibraryEntries.Add(new LibraryEntry("nfsmw", "Need for Speed: Most Wanted (2005)", "Classics", 3.2, 69, 234, 179, 8));
            allLibraryEntries.Add(new LibraryEntry("hl2", "Half-Life 2: 20th Anniversary", "Classics", 7.5, 70, 249, 115, 22));
            allLibraryEntries.Add(new LibraryEntry("igi2", "I.G.I.-2: Covert Strike", "Classics", 1.9, 72, 22, 163, 74));


            allLibraryEntries.Add(new LibraryEntry("ue5", "Unreal Engine 5.5 Full Source", "Engines", 64.0, 29, 56, 189, 248));

            allLibraryEntries.Add(new LibraryEntry("win11", "Windows 11 Pro 24H2 ISO", "OS / Tools", 6.4, 30, 14, 165, 233));
            allLibraryEntries.Add(new LibraryEntry("win10", "Windows 10 LTSC 2021 ISO", "OS / Tools", 4.7, 31, 2, 132, 199));
            allLibraryEntries.Add(new LibraryEntry("ubuntu", "Ubuntu 24.04.1 LTS ISO", "OS / Tools", 5.8, 32, 234, 88, 12));
            allLibraryEntries.Add(new LibraryEntry("3dmark", "3DMark Steel Nomad Suite", "OS / Tools", 12.6, 33, 59, 130, 246));
            allLibraryEntries.Add(new LibraryEntry("rtxvoice", "NVIDIA Broadcast & DLSS 4", "OS / Tools", 2.1, 34, 118, 185, 0));
            allLibraryEntries.Add(new LibraryEntry("vs2022", "Visual Studio 2022 Enterprise ISO", "OS / Tools", 48.5, 76, 139, 92, 246));
            allLibraryEntries.Add(new LibraryEntry("kalilinux", "Kali Linux 2026.1 Everything ISO", "OS / Tools", 11.2, 77, 6, 182, 212));
            allLibraryEntries.Add(new LibraryEntry("adobecc", "Adobe Creative Cloud 2026 Master", "OS / Tools", 32.0, 78, 225, 29, 72));
        }

        private void PreloadEmbeddedCoverCache()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] exts = new string[] { "", ".png", ".jpg", ".jpeg", ".bmp" };

            for (int i = 0; i < allLibraryEntries.Count; i++)
            {
                LibraryEntry entry = allLibraryEntries[i];
                Image found = null;

                for (int e = 0; e < exts.Length; e++)
                {
                    using (Stream s = asm.GetManifestResourceStream(entry.Key + exts[e]))
                    {
                        if (s != null)
                        {
                            try { found = Image.FromStream(s); break; }
                            catch { }
                        }
                    }
                }

                if (found == null)
                {
                    Bitmap gen = new Bitmap(150, 210, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(gen))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        Color c = entry.FallbackColor;
                        Color dark = Color.FromArgb(Math.Max(14, c.R / 5), Math.Max(14, c.G / 5), Math.Max(20, c.B / 5));
                        using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, 150, 210), c, dark, 135f))
                        {
                            g.FillRectangle(br, 0, 0, 150, 210);
                        }
                        using (Font f = new Font("Segoe UI", 10f, FontStyle.Bold))
                        using (SolidBrush wb = new SolidBrush(Color.White))
                        {
                            g.DrawString(entry.Title, f, wb, new RectangleF(10, 115, 130, 85));
                        }
                    }
                    found = gen;
                }

                rawCoverImages[entry.Key] = found;

                Bitmap thumb = new Bitmap(82, 116, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(thumb))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawImage(found, 0, 0, 82, 116);
                }
                scaledLibraryThumbs[entry.Key] = thumb;
            }
        }

        private void FilterLibraryItems()
        {
            if (libCanvas == null) return;
            string q = txtLibSearch != null ? txtLibSearch.Text.Trim() : "";
            List<LibraryEntry> filtered = new List<LibraryEntry>();

            for (int i = 0; i < allLibraryEntries.Count; i++)
            {
                LibraryEntry it = allLibraryEntries[i];
                if (selectedLibCategory != "All" && it.Category != selectedLibCategory) continue;
                if (q.Length > 0 && it.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                filtered.Add(it);
            }

            libCanvas.Items = filtered;
            libCanvas.ResetScroll();
        }

        private void OnLibraryItemChosen(LibraryEntry entry, bool startNow)
        {
            Image cover = null;
            rawCoverImages.TryGetValue(entry.Key, out cover);
            double bytes = entry.SizeGB * 1024.0 * 1024.0 * 1024.0;

            DownloadTaskItem task = new DownloadTaskItem(entry.Title, bytes, entry.Seed);
            task.CustomCover = cover;

            if (startNow)
            {
                activeItem = task;
                pendingPacketBytes = 0;
                ResetAllPhaseFlags();
                runUsedDialup = false;
                runUsedStorm = false;

                picGameCover.SetSeed(activeItem.CoverSeed, activeItem.CustomCover);
                txtCustomName.Text = activeItem.Name;
                lblHeroTitle.Text = activeItem.Name;
                cmbSizeUnit.SelectedIndex = 1;
                txtCustomSize.Text = entry.SizeGB.ToString("0.0");

                if (baseTargetSpeedMBs <= 0)
                {
                    SetTargetSpeed(125.0);
                }

                isDownloading = false;
                isHandshaking = true;
                handshakeProgress = 0;
                btnPauseResume.Text = "⏸  PAUSE DOWNLOAD";
                TaskbarProgressHelper.SetState(this.Handle, TaskbarProgressState.Indeterminate);

                UnlockOrProgressTrophy("first_byte", 1);
                UpdateSidebarCounts();
                UpdateAllUI(true);
                SwitchTab("Active");
            }
            else
            {
                queueItems.Add(task);
                UnlockOrProgressTrophy("queue_master", queueItems.Count);
                UpdateSidebarCounts();
                UpdateQueueBannerText();
            }
        }

        private void InitTrophiesList()
        {
            trophies.Add(new TrophyItem("first_byte", "First Byte", "Start your very first download simulation.", "Bronze", 1));
            trophies.Add(new TrophyItem("speed_demon", "Speed Demon", "Break 2,000 MB/s transfer speed.", "Silver", 2000));
            trophies.Add(new TrophyItem("tb_club", "Terabyte Club", "Download 1,000 GB (1 TB) across your career.", "Gold", 1000));
            trophies.Add(new TrophyItem("pb_hoarder", "Data Hoarder", "Download 10,000 GB (10 TB) across your career.", "Platinum", 10000));
            trophies.Add(new TrophyItem("turbo_driver", "Turbo Overdrive", "Activate Turbo Boost during an active download.", "Bronze", 1));
            trophies.Add(new TrophyItem("theme_hopper", "Theme Explorer", "Try all 8 handcrafted launcher themes.", "Silver", 8));
            trophies.Add(new TrophyItem("dialup_survivor", "56K Dial-Up Survivor", "Complete a download using the 56K Dial-up preset.", "Gold", 1));
            trophies.Add(new TrophyItem("storm_survivor", "Storm Survivor", "Complete a download with Extreme Jitter + ISP Throttle.", "Gold", 1));
            trophies.Add(new TrophyItem("queue_master", "Queue Commander", "Have 5 or more packages queued simultaneously.", "Silver", 5));
            trophies.Add(new TrophyItem("lib_collector", "Library Collector", "Complete 10 packages from the 103-item Library.", "Gold", 10));
            trophies.Add(new TrophyItem("leonida_bound", "Leonida Bound", "Finish downloading Grand Theft Auto VI (208.82 GB).", "Silver", 1));
            trophies.Add(new TrophyItem("chameleon_sync", "Chameleon Artist", "Use the Chameleon Cover-Sync adaptive theme.", "Bronze", 1));
        }

        private void UnlockOrProgressTrophy(string id, double value)
        {
            bool changed = false;
            for (int i = 0; i < trophies.Count; i++)
            {
                TrophyItem t = trophies[i];
                if (t.Id == id)
                {
                    if (value > t.Current)
                    {
                        t.Current = value;
                        changed = true;
                    }
                    if (!t.Unlocked && t.Current >= t.Target)
                    {
                        t.Current = t.Target;
                        t.Unlocked = true;
                        t.UnlockedDate = DateTime.Now.ToString("MMM dd, HH:mm");
                        toastPendingQueue.Enqueue(t);
                        changed = true;
                    }
                    break;
                }
            }
            if (changed)
            {
                SaveTrophyProgress();
                if (currentTab == "Achievements") RebuildAchievementsGrid();
            }
        }

        private Color GetTrophyTierColor(string tier)
        {
            if (tier == "Platinum") return Color.FromArgb(56, 189, 248);
            if (tier == "Gold") return Color.FromArgb(250, 204, 21);
            if (tier == "Silver") return Color.FromArgb(203, 213, 225);
            return Color.FromArgb(217, 119, 6);
        }

        private void RebuildAchievementsGrid()
        {
            if (pnlAchGrid == null) return;
            pnlAchGrid.Controls.Clear();
            achCards.Clear();

            int unlocked = 0;
            for (int i = 0; i < trophies.Count; i++)
                if (trophies[i].Unlocked) unlocked++;

            if (lblAchHeader != null)
            {
                lblAchHeader.Text = string.Format("CAREER ACHIEVEMENTS — {0} / {1} UNLOCKED ({2}%)",
                    unlocked, trophies.Count, (unlocked * 100) / trophies.Count);
            }
            if (achOverallBar != null)
            {
                achOverallBar.Value = (unlocked * 100.0) / trophies.Count;
            }
            if (navAchievements != null)
            {
                navAchievements.Text = string.Format("🏆  Achievements ({0}/{1})", unlocked, trophies.Count);
            }

            int cols = 3;
            int gap = 14;
            int cw = (pnlAchGrid.Width - 24 - (cols - 1) * gap) / cols;
            int ch = 122;

            for (int i = 0; i < trophies.Count; i++)
            {
                TrophyItem t = trophies[i];
                int r = i / cols;
                int c = i % cols;
                Color tierCol = GetTrophyTierColor(t.Tier);

                RoundedCardPanel card = CreateCard(c * (cw + gap), r * (ch + gap), cw, ch, BgWindow, 8f);
                if (t.Unlocked) card.BorderColor = tierCol;
                pnlAchGrid.Controls.Add(card);
                achCards.Add(card);

                Label lblIcon = new Label();
                lblIcon.Text = t.Unlocked ? "🏆" : "🔒";
                lblIcon.Font = new Font("Segoe UI Emoji", 16f);
                lblIcon.ForeColor = t.Unlocked ? tierCol : TextMuted;
                lblIcon.BackColor = BgCard;
                lblIcon.Size = new Size(42, 42);
                lblIcon.Location = new Point(12, 14);
                card.Controls.Add(lblIcon);

                Label lblTier = new Label();
                lblTier.Text = t.Tier.ToUpper() + (t.Unlocked ? "  •  UNLOCKED" : "  •  LOCKED");
                lblTier.Font = new Font("Segoe UI", 7.4f, FontStyle.Bold);
                lblTier.ForeColor = t.Unlocked ? tierCol : TextMuted;
                lblTier.BackColor = BgCard;
                lblTier.AutoSize = true;
                lblTier.Location = new Point(58, 12);
                card.Controls.Add(lblTier);

                Label lblTitle = new Label();
                lblTitle.Text = t.Title;
                lblTitle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                lblTitle.ForeColor = t.Unlocked ? TextPrimary : TextMuted;
                lblTitle.BackColor = BgCard;
                lblTitle.AutoSize = true;
                lblTitle.Location = new Point(58, 28);
                card.Controls.Add(lblTitle);

                Label lblDesc = new Label();
                lblDesc.Text = t.Description;
                lblDesc.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
                lblDesc.ForeColor = TextMuted;
                lblDesc.BackColor = BgCard;
                lblDesc.Size = new Size(cw - 70, 34);
                lblDesc.Location = new Point(58, 49);
                card.Controls.Add(lblDesc);

                SegmentedProgressBar bar = new SegmentedProgressBar();
                bar.Location = new Point(12, ch - 20);
                bar.Size = new Size(cw - 24, 9);
                bar.CornerRadius = 4f;
                bar.UpdateTheme(BgInput, BorderColor, t.Unlocked ? tierCol : AccentBlue, t.Unlocked ? tierCol : AccentCyan);
                bar.Value = Math.Min(100.0, (t.Current / Math.Max(1.0, t.Target)) * 100.0);
                card.Controls.Add(bar);
            }
        }

        private void StepLibraryAndAchievements(double dt)
        {
            if (currentTab == "Library" && libCanvas != null)
            {
                libCanvas.StepSmoothScroll();
            }

            if (toastOverlay != null)
            {
                if (!toastOverlay.Visible && toastPendingQueue.Count > 0)
                {
                    TrophyItem next = toastPendingQueue.Dequeue();
                    toastOverlay.TitleText = next.Title;
                    toastOverlay.SubText = next.Description;
                    toastOverlay.TierColor = GetTrophyTierColor(next.Tier);
                    toastOverlay.CardBg = BgCard;
                    toastOverlay.TextMain = TextPrimary;
                    toastOverlay.TextSub = TextMuted;
                    toastOverlay.Location = new Point(pnlMainContainer.Width - 360, pnlMainContainer.Height - 90);
                    toastOverlay.Visible = true;
                    toastOverlay.BringToFront();
                    toastOverlay.Invalidate();
                    toastTicksRemaining = 175;
                }
                else if (toastOverlay.Visible)
                {
                    toastTicksRemaining--;
                    if (toastTicksRemaining <= 0)
                    {
                        toastOverlay.Visible = false;
                    }
                }
            }

            if (isDownloading)
            {
                UnlockOrProgressTrophy("first_byte", 1);
                if (isTurboOn) UnlockOrProgressTrophy("turbo_driver", 1);
                if (baseTargetSpeedMBs <= 0.06) runUsedDialup = true;
                if (jitterLevel >= 0.75 && chkIspThrottle.Checked) runUsedStorm = true;

                if (currentNetMBs > careerPeakSpeed)
                {
                    careerPeakSpeed = currentNetMBs;
                    UnlockOrProgressTrophy("speed_demon", careerPeakSpeed);
                }

                double gbTotal = totalSessionDownloadedBytes / (1024.0 * 1024.0 * 1024.0);
                if (gbTotal > careerBytesTotal)
                {
                    careerBytesTotal = gbTotal;
                    UnlockOrProgressTrophy("tb_club", careerBytesTotal);
                    UnlockOrProgressTrophy("pb_hoarder", careerBytesTotal);
                }
            }
        }

        private void OnTaskCompletedAchievements(DownloadTaskItem finished)
        {
            if (finished == null) return;
            careerFinishedCount++;

            for (int i = 0; i < allLibraryEntries.Count; i++)
            {
                if (string.Equals(allLibraryEntries[i].Title, finished.Name, StringComparison.OrdinalIgnoreCase))
                {
                    careerLibFinishedCount++;
                    UnlockOrProgressTrophy("lib_collector", careerLibFinishedCount);
                    if (allLibraryEntries[i].Key == "gta6")
                    {
                        UnlockOrProgressTrophy("leonida_bound", 1);
                    }
                    break;
                }
            }

            if (runUsedDialup) UnlockOrProgressTrophy("dialup_survivor", 1);
            if (runUsedStorm) UnlockOrProgressTrophy("storm_survivor", 1);
            runUsedDialup = false;
            runUsedStorm = false;
            SaveTrophyProgress();
        }

        private void ApplyThemeToLibraryAndAchievements()
        {
            pnlMainContainer.Resize += delegate { ResizeLibraryAndAchievementsLayout(); };
            ResizeLibraryAndAchievementsLayout();
            usedThemeIds.Add(activeThemeId);
            UnlockOrProgressTrophy("theme_hopper", usedThemeIds.Count);
            if (activeThemeId == "chameleon") UnlockOrProgressTrophy("chameleon_sync", 1);

            if (pnlLibraryView != null)
            {
                pnlLibraryView.BackColor = BgWindow;
                lblLibHeader.BackColor = BgWindow;
                lblLibHeader.ForeColor = TextPrimary;
                txtLibSearch.UpdateColors(BgWindow, BgInput, BorderColor, TextPrimary);

                for (int i = 0; i < libCatButtons.Count; i++)
                {
                    libCatButtons[i].ParentColor = BgWindow;
                    libCatButtons[i].BaseColor = (libCatButtons[i].Text == selectedLibCategory) ? AccentBlue : BgCard;
                    libCatButtons[i].HoverColor = AccentBlueHover;
                    libCatButtons[i].BorderColor = BorderColor;
                    libCatButtons[i].ForeColor = TextPrimary;
                    libCatButtons[i].Invalidate();
                }

                libCanvas.BgWindow = BgWindow;
                libCanvas.BgCard = BgCard;
                libCanvas.BgInput = BgInput;
                libCanvas.BorderColor = BorderColor;
                libCanvas.AccentPrimary = AccentBlue;
                libCanvas.AccentIce = AccentIce;
                libCanvas.TextPrimary = TextPrimary;
                libCanvas.TextMuted = TextMuted;
                libCanvas.Invalidate();
            }

            if (pnlAchievementsView != null)
            {
                pnlAchievementsView.BackColor = BgWindow;
                lblAchHeader.BackColor = BgWindow;
                lblAchHeader.ForeColor = TextPrimary;
                pnlAchGrid.BackColor = BgWindow;
                achOverallBar.UpdateTheme(BgInput, BorderColor, AccentBlue, AccentCyan);
                RebuildAchievementsGrid();
            }
        }

        private void SaveTrophyProgress()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("GB=" + careerBytesTotal.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("COMP=" + careerFinishedCount);
                sb.AppendLine("LIB=" + careerLibFinishedCount);
                sb.AppendLine("PEAK=" + careerPeakSpeed.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < trophies.Count; i++)
                {
                    TrophyItem t = trophies[i];
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "T={0}|{1}|{2}|{3}",
                        t.Id, t.Unlocked ? "1" : "0", t.Current, t.UnlockedDate));
                }
                File.WriteAllText(TrophySavePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private void LoadTrophyProgress()
        {
            try
            {
                if (!File.Exists(TrophySavePath)) return;
                string[] lines = File.ReadAllLines(TrophySavePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i];
                    int eq = ln.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = ln.Substring(0, eq);
                    string v = ln.Substring(eq + 1);

                    if (k == "GB") double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out careerBytesTotal);
                    else if (k == "COMP") int.TryParse(v, out careerFinishedCount);
                    else if (k == "LIB") int.TryParse(v, out careerLibFinishedCount);
                    else if (k == "PEAK") double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out careerPeakSpeed);
                    else if (k == "T")
                    {
                        string[] p = v.Split('|');
                        if (p.Length >= 4)
                        {
                            for (int j = 0; j < trophies.Count; j++)
                            {
                                if (trophies[j].Id == p[0])
                                {
                                    trophies[j].Unlocked = (p[1] == "1");
                                    double curVal = 0; double.TryParse(p[2], NumberStyles.Any, CultureInfo.InvariantCulture, out curVal); trophies[j].Current = curVal;
                                    trophies[j].UnlockedDate = p[3];
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }
    }
}