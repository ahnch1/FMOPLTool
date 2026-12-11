using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AdlibComposer.Player;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace AdlibComposer.Droid;

/// <summary>
/// Jukebox 최소판: 왼쪽(세로 화면이면 위) 폴더 목록, 오른쪽(아래) 재생 데크.
/// <para>목록: 폴더 · zip(눌러서 캐시에 풀고 안으로) · 곡 · 곡 여럿 든 파일(눌러서 곡 목록). 위로 = 들어온 길을 거꾸로 (zip · 곡 목록에서 나오면 원래 폴더).</para>
/// <para>[hoot]: hoot 목록 (설정에 등록한 목록 폴더 중 고른 것) 제작사 → 장비 → 게임 → 곡 (<see cref="HootCatalog"/>). 곡을 누르면 아카이브 zip을 풀고 그 게임 항목을 .hoot로 써서 재생.</para>
/// <para>데크: 제목 · 형식 · 게임 정보, 위치 막대(끌어서 이동), 이전 · 재생/일시정지 · 정지 · 다음, 다음 곡 자동 · 반복.</para>
/// <para>곡 열기 · 폴더 읽기는 뒤 스레드에서 (hoot 항목은 곡을 미리 렌더해서 몇 초 걸릴 수 있다). 그동안 화면은 재생 판을 건드리지 않는다.</para>
/// </summary>
[Activity(Label = "@string/app_name", MainLauncher = true, Theme = "@android:style/Theme.Material.Light.NoActionBar", LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.KeyboardHidden)]
public partial class MainActivity : Activity
{
    private const int StoragePermissionRequest = 1, PickHootFileRequest = 7;
    /// <summary>설정 창의 hoot 목록 줄 다시 그리기 (파일 고르기에서 돌아올 때, 글 = 알림 · null).</summary>
    private Action<string> hootSettingsRefresh;
    private const string PrefLastFolder = "lastFolder", PrefAutoNext = "autoNext", PrefRepeat = "repeat";

    // 화면
    private LinearLayout body, deck;
    private TextView pathText, emptyText, titleText, infoText, detailText, posText, lenText, statusText;
    private ListView list;
    private EntryAdapter adapter;
    private SeekBar seek;
    private Button playButton;
    private ToggleButton autoNext, repeat;
    private FrameLayout listBox;
    /// <summary>목록 칸 = 검색 줄 (가로 화면만) + 목록.</summary>
    private LinearLayout listPane, searchRow;
    private EditText searchBox;
    /// <summary>가로 화면 데크 (Windows Jukebox 배치). 세로 화면은 deck.</summary>
    private WideDeck wide;
    /// <summary>세로 화면 표시 묶음 (가사 · 표시 방식).</summary>
    private JukeboxStage stageP;
    private TextView speedValue, keyValue;
    private string status = "";
    private bool seekDragging;

    // 목록 상태: 들어온 길 (폴더 · zip을 푼 폴더 · 곡 여럿 든 파일 · hoot 목록), 마지막이 지금 보는 곳
    /// <summary>HootList = hoot 목록 안 (Path = 목록 폴더, Hoot = 그 곳 — null이면 맨 위 제작사들).</summary>
    private sealed class Place { public string Path; public string Shown; public bool Tracks; public bool HootList; public HootNode Hoot; }
    private readonly List<Place> places = new List<Place>();
    private List<FolderEntry> entries = new List<FolderEntry>();
    /// <summary>지금 곳의 거르지 않은 목록 (검색을 지우면 이것으로).</summary>
    private List<FolderEntry> placeEntries = new List<FolderEntry>();

    // 파일 검색: 글을 고치면 잠깐 뒤 (또는 키보드 [검색]) 지금 폴더 아래 전부에서 이름으로. 세대 번호가 바뀌면 하던 검색은 버림
    private const int SearchMax = 500, SearchDelayMs = 400;
    private string searchQuery = "";
    private volatile int searchGen;
    private bool searchSilent;
    private Action runSearch;

    // 재생 상태
    private List<string> playlist = new List<string>();
    private bool busy;
    private readonly Handler handler = new Handler(Looper.MainLooper);
    private Action tick;
    private ISharedPreferences prefs;
    private TextView loadText;
    private bool servicePlaying;

    private static string StorageRoot { get { return Android.OS.Environment.ExternalStorageDirectory.AbsolutePath; } }

    // hoot 목록: 한 번 읽으면 앱이 살아 있는 동안 그대로 (게임 1만 개 · zip 색인, 읽기에 수 초). 목록 폴더를 바꾸면 버림
    private static HootCatalog hootCatalog;
    private static Task<HootCatalog> hootLoad;
    private static string hootLoadDir;
    private static readonly object hootLock = new object();

    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        AppEnv.Init(this);
        prefs = GetSharedPreferences("jukebox", FileCreationMode.Private);
        BuildUi();
        ApplyOrientation();

        string err = AppEnv.OpenAudio();
        if (err != null) SetStatus("오디오 장치를 열 수 없습니다: " + err);

        tick = () => { Refresh(); handler.PostDelayed(tick, 50); };
        handler.Post(tick);

        // 재생 알림 (안드로이드 13+는 알림 권한을 묻는다 — 거절해도 재생은 된다)
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu && CheckSelfPermission(Android.Manifest.Permission.PostNotifications) != Permission.Granted)
            RequestPermissions(new[] { Android.Manifest.Permission.PostNotifications }, 2);

        if (HasStorageAccess()) OpenStart();
        else RequestStorageAccess();
    }

    // ================================================================ 화면 만들기

    private void BuildUi()
    {
        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetBackgroundColor(Win.NavBack);   // 위 탭 줄 · 상태 표시줄 밑 = Windows 탭 줄처럼 어둡게

        // 위 막대: [☰ 목록] [위로] [저장소] [hoot] [설정] 경로
        var bar = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        bar.SetGravity(GravityFlags.CenterVertical);
        bar.SetPadding(Dp(8), Dp(4), Dp(8), Dp(4));
        // 가로 화면: 맨 왼쪽 [☰ 목록] = 숨긴 목록을 왼쪽에서 밀어 열기 (Windows v4.0.3), 목록을 옮기는 단추는 목록도 연다
        listButton = Win.NavButton(this, "☰ 목록", delegate { ToggleList(); });
        listButtonFace = listButton.Background;
        bar.AddView(listButton);
        bar.AddView(Win.NavButton(this, "▲ 위로", delegate { GoUp(); OpenList(); }));
        bar.AddView(Win.NavButton(this, "저장소", delegate { if (HasStorageAccess()) { OpenRoot(StorageRoot, "저장소"); OpenList(); } else RequestStorageAccess(); }));
        bar.AddView(Win.NavButton(this, "hoot", delegate { OpenHoot(); OpenList(); }));
        bar.AddView(Win.NavButton(this, "⚙ 설정", delegate { ShowSettings(); }));
        pathText = new TextView(this) { TextSize = 14 };
        pathText.SetTextColor(Win.NavMuted);
        pathText.SetSingleLine(true);
        pathText.Ellipsize = Android.Text.TextUtils.TruncateAt.Start;
        pathText.SetPadding(Dp(8), 0, 0, 0);
        bar.AddView(pathText, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        root.AddView(bar);

        body = new LinearLayout(this);
        body.SetBackgroundColor(WideDeck.Back);   // Windows 창 바탕 (밝은 회색)
        body.SetPadding(Dp(6), Dp(6), 0, 0);
        root.AddView(body,new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));

        // 목록
        listBox = new FrameLayout(this);
        listBox.SetBackgroundColor(WideDeck.Panel);
        list = new ListView(this);
        list.Divider = new Android.Graphics.Drawables.ColorDrawable(Color.ParseColor("#ECECEC"));
        list.DividerHeight = 1;
        adapter = new EntryAdapter(this);
        list.Adapter = adapter;
        list.ItemClick += (s, e) => OnEntry(e.Position);
        listBox.AddView(list);
        emptyText = new TextView(this) { TextSize = 16, Gravity = GravityFlags.Center };
        emptyText.SetTextColor(Color.ParseColor("#6E6E6E"));
        listBox.AddView(emptyText, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        listPane = new LinearLayout(this) { Orientation = Orientation.Vertical };
        listPane.Background = Win.Rect(this, WideDeck.Panel, Win.Border);
        listPane.SetPadding(1, 1, 1, 1);
        BuildSearchRow();
        listPane.AddView(searchRow, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        listPane.AddView(listBox, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
        body.AddView(listPane, new LinearLayout.LayoutParams(0, 0, 1) { Weight = 1 });
        BuildDrawer();

        // 데크
        deck = new LinearLayout(this) { Orientation = Orientation.Vertical };
        deck.SetPadding(Dp(20), Dp(16), Dp(20), Dp(16));
        titleText = DeckText(24, "#1B1B1B");
        titleText.Text = "곡 없음";
        infoText = DeckText(14, "#555555");
        detailText = DeckText(14, "#6E6E6E");
        deck.AddView(titleText);
        deck.AddView(infoText);
        deck.AddView(detailText);

        seek = new SeekBar(this) { Max = 1000 };
        seek.SetPadding(Dp(8), Dp(24), Dp(8), Dp(8));
        seek.StartTrackingTouch += delegate { seekDragging = true; };
        seek.StopTrackingTouch += delegate
        {
            seekDragging = false;
            var s = AppEnv.Session;
            if (!busy && s.HasSong) s.Seek(seek.Progress / 1000.0 * s.LengthSeconds);
        };
        seek.ProgressChanged += (o, e) => { if (e.FromUser) posText.Text = Clock(e.Progress / 1000.0 * AppEnv.Session.LengthSeconds); };
        deck.AddView(seek);

        var times = new LinearLayout(this);
        posText = DeckText(18, "#1B1B1B");
        lenText = DeckText(18, "#555555");
        lenText.Gravity = GravityFlags.End;
        times.AddView(posText, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        times.AddView(lenText, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        deck.AddView(times);

        // v4.0.6: 재생 버튼 = Windows 재생 상자와 같은 두 줄, 버튼은 아이콘만 ( 이름 = 길게 누르면 풍선 도움말)
        // 1줄: 이전 곡 · 뒤로 5초 · 재생/일시정지 · 정지 · 앞으로 5초 · 다음 곡 | 다음 곡 자동 · 반복
        playButton = Win.IconButton(this, "▶", "재생 / 일시정지", delegate { TogglePlay(); }, true);
        autoNext = Win.IconToggle(this, "→", "다음 곡 자동", prefs.GetBoolean(PrefAutoNext, true));
        repeat = Win.IconToggle(this, "🔁", "한 곡 반복", prefs.GetBoolean(PrefRepeat, false));
        autoNext.CheckedChange += (s, e) => prefs.Edit().PutBoolean(PrefAutoNext, e.IsChecked).Apply();
        repeat.CheckedChange += (s, e) => prefs.Edit().PutBoolean(PrefRepeat, e.IsChecked).Apply();
        var row1 = Win.IconRow(this, true,
            Win.IconButton(this, "⏮", "이전 곡", delegate { PlayNeighbor(-1); }),
            Win.IconButton(this, "⏪", "뒤로 5초", delegate { if (!busy) AppEnv.Session.SeekBy(-5); }),
            playButton,
            Win.IconButton(this, "■", "정지", delegate { if (!busy) { AppEnv.Session.Stop(); Refresh(); } }),
            Win.IconButton(this, "⏩", "앞으로 5초", delegate { if (!busy) AppEnv.Session.SeekBy(5); }),
            Win.IconButton(this, "⏭", "다음 곡", delegate { PlayNeighbor(1); }),
            Win.Separator(this), autoNext, repeat);
        deck.AddView(row1, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(10) });

        // 2줄: 속도 · 키 ([−] 값 [+]) · 초기화 (세로 화면은 볼륨 없음: 폰 넓이에 맞춤)
        var row2 = new List<View>();
        row2.AddRange(WideDeck.Stepper(this, "속도", "−", "+", "재생 속도 50% ~ 200%", out speedValue, d => { if (!busy) { AppEnv.Session.SetSpeed(Math.Round(AppEnv.Session.Options.Speed * 100 + d * 5) / 100.0); Refresh(); } }));
        row2.AddRange(WideDeck.Stepper(this, "키", "♭", "♯", "키: ♭ 낮게 (남성) / ♯ 높게 (여성), 반음 단위", out keyValue, d => { if (!busy) { AppEnv.Session.SetKey(AppEnv.Session.Options.Transpose + d); Refresh(); } }));
        row2.Add(Win.IconButton(this, "↺", "속도 · 키 · 볼륨 초기화", delegate { if (!busy) { AppEnv.Session.ResetAdjustments(); Refresh(); } }));
        deck.AddView(Win.IconRow(this, true, row2.ToArray()), new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(6), BottomMargin = Dp(4) });

        // 터치 건반 (재생 버튼 아님) · 소리 · 모노 · 거친 음색 · 그 시절 스피커 (세로 화면)
        var opts = new LinearLayout(this);
        opts.SetGravity(GravityFlags.Center);
        opts.AddView(SmallButton("🎹 Piano", delegate { OpenPiano(); }));   // 터치 건반 (PianoActivity)
        deck.AddView(opts);
        var sound = new FlowRow(this, Dp(16), 0);
        var syncPortraitSound = SoundControls.Add(this, sound, true);
        JukeboxPrefs.Changed += () => syncPortraitSound();
        deck.AddView(sound);

        statusText = DeckText(13, "#B26A00");
        deck.AddView(statusText);
        loadText = DeckText(12, "#808080");
        deck.AddView(loadText);
        // 세로 화면 표시 묶음 (목록과 데크 사이): 표시 방식 단추 · 가사 · Implay / Ocplay / 노래방 / Cyberfunk
        stageP = new JukeboxStage(this, () => busy, 92);
        stageP.SetPadding(Dp(10), Dp(8), Dp(10), 0);
        body.AddView(stageP);
        body.AddView(deck, new LinearLayout.LayoutParams(0, 0, 1) { Weight = 1 });

        // 가로 화면 데크 (ApplyOrientation이 deck과 바꿔 끼운다). 다음 곡 자동 · 반복은 두 데크가 같은 값
        wide = new WideDeck(this, () => busy);
        wide.PrevSong += () => PlayNeighbor(-1);
        wide.NextSong += () => PlayNeighbor(1);
        wide.PlayPause += TogglePlay;
        wide.StopPressed += () => { if (!busy) { AppEnv.Session.Stop(); Refresh(); } };
        wide.SettingsRequested += ShowSettings;
        wide.PianoRequested += OpenPiano;
        wide.AutoNext.Checked = autoNext.Checked;
        wide.Repeat.Checked = repeat.Checked;
        wide.AutoNext.CheckedChange += (s, e) => { if (autoNext.Checked != e.IsChecked) autoNext.Checked = e.IsChecked; };
        wide.Repeat.CheckedChange += (s, e) => { if (repeat.Checked != e.IsChecked) repeat.Checked = e.IsChecked; };
        autoNext.CheckedChange += (s, e) => { if (wide.AutoNext.Checked != e.IsChecked) wide.AutoNext.Checked = e.IsChecked; };
        repeat.CheckedChange += (s, e) => { if (wide.Repeat.Checked != e.IsChecked) wide.Repeat.Checked = e.IsChecked; };

        // 안드로이드 15+ (targetSdk 35 이상)는 화면을 상태 · 내비게이션 막대 밑까지 그린다 (edge-to-edge 강제)
        // → 막대 크기만큼 안쪽 여백. 그 아래 판은 시스템이 알아서 띄우므로 손대지 않는다.
        if (OperatingSystem.IsAndroidVersionAtLeast(35)) root.SetOnApplyWindowInsetsListener(new SystemBarPadding());
        // 처음에 검색 칸이 초점을 받아 키보드가 뜨지 않게
        root.Focusable = true;
        root.FocusableInTouchMode = true;
        Window.SetSoftInputMode(SoftInput.StateHidden | SoftInput.AdjustPan);
        SetContentView(root);
        root.RequestFocus();
    }

    /// <summary>검색 줄: [🔍 파일 이름 검색 칸] [✕]. 가로 화면에서만 보인다.</summary>
    private void BuildSearchRow()
    {
        searchRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        searchRow.SetGravity(GravityFlags.CenterVertical);
        searchRow.SetPadding(Dp(6), Dp(4), Dp(4), Dp(2));
        searchBox = new EditText(this) { TextSize = 15, Hint = "🔍 파일 검색 (하위 폴더까지)" };
        searchBox.SetSingleLine(true);
        searchBox.InputType = Android.Text.InputTypes.ClassText;
        // 가로 화면 키보드가 전체 화면 입력 칸으로 바뀌지 않게 (목록이 보이도록)
        searchBox.ImeOptions = Android.Views.InputMethods.ImeAction.Search | (Android.Views.InputMethods.ImeAction)Android.Views.InputMethods.ImeFlags.NoExtractUi;
        searchBox.SetTextColor(WideDeck.Text);
        searchBox.SetHintTextColor(Color.ParseColor("#6E6E6E"));
        searchBox.Background = Win.Rect(this, Win.FieldFace, Win.Border);
        searchBox.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
        runSearch = RunSearch;
        searchBox.TextChanged += delegate
        {
            if (searchSilent) return;
            handler.RemoveCallbacks(runSearch);
            handler.PostDelayed(runSearch, SearchDelayMs);
        };
        searchBox.EditorAction += (s, e) =>
        {
            var id = e.ActionId;
            e.Handled = id == Android.Views.InputMethods.ImeAction.Search || id == Android.Views.InputMethods.ImeAction.Done || id == Android.Views.InputMethods.ImeAction.Unspecified;
            if (!e.Handled) return;
            handler.RemoveCallbacks(runSearch);
            HideKeyboard();
            RunSearch();
        };
        searchRow.AddView(searchBox, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        var clear = SmallButton("✕", delegate { HideKeyboard(); ClearSearch(); });
        clear.SetMinWidth(0);
        clear.SetMinimumWidth(Dp(44));
        searchRow.AddView(clear);
    }

    private void HideKeyboard()
    {
        var imm = (Android.Views.InputMethods.InputMethodManager)GetSystemService(InputMethodService);
        imm?.HideSoftInputFromWindow(searchBox.WindowToken, 0);
        searchBox.ClearFocus();
    }

    /// <summary>상태 막대 · 내비게이션 막대 · 화면 구멍(카메라) 만큼 안쪽 여백.</summary>
    private sealed class SystemBarPadding : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var i = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                v.SetPadding(i.Left, i.Top, i.Right, i.Bottom);
            }
            return insets;
        }
    }

    /// <summary>
    /// 가로 화면 = 목록 | Windows Jukebox 배치 데크 (곡 정보 · 조작 / 채널 믹서 / 건반), 세로 화면 = 목록 위 · 기존 데크 아래.
    /// </summary>
    /// <remarks>세로 화면: 목록 (곡 5줄 높이) / 표시 묶음 (남는 칸 전부) / 데크 (재생 · 속도 · 키 · 소리).</remarks>
    private void ApplyOrientation()
    {
        landscape = Resources.Configuration.Orientation == Android.Content.Res.Orientation.Landscape;
        body.RemoveAllViews();
        UnplaceDrawer();
        body.Orientation = landscape ? Orientation.Horizontal : Orientation.Vertical;
        listButton.Visibility = landscape ? ViewStates.Visible : ViewStates.Gone;
        if (landscape)
        {
            // 데크가 화면 전체, 목록은 [☰ 목록]으로 왼쪽에서 밀어 덮는다 (MainActivity.ListDrawer.cs)
            searchRow.Visibility = ViewStates.Visible;
            body.AddView(landHost, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
            PlaceDrawer();
        }
        else
        {
            // 세로 화면은 목록이 5줄뿐이라 검색 줄을 두지 않는다 (검색 중이었으면 폴더 목록으로)
            if (searchQuery.Length > 0 || searchBox.Text.Length > 0) { HideKeyboard(); ClearSearch(); }
            searchRow.Visibility = ViewStates.Gone;
            body.AddView(listPane, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ListRowHeight() * 5));
            body.AddView(stageP, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1));
            body.AddView(deck, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        }
        Refresh();
    }

    /// <summary>목록 한 줄 높이 (EntryAdapter 줄: 위아래 9dp + 15sp 글자 한 줄 + 구분선).</summary>
    private int ListRowHeight()
    {
        var probe = new TextView(this) { TextSize = 15, Text = "가" };
        probe.Measure(View.MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified), View.MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified));
        return probe.MeasuredHeight + Dp(18) + Math.Max(1, list.DividerHeight);
    }

    /// <summary>상태 글 (여는 중 · zip 푸는 중 · 오류): 세로 데크 아래 줄, 가로 데크는 상태 줄 끝.</summary>
    private void SetStatus(string text)
    {
        status = text ?? "";
        statusText.Text = status;
        if (wide != null) wide.SetStatus(status);
    }

    // ================================================================ 설정 창

    /// <summary>지금 목록이 보여 주는 실제 폴더 (곡 목록 · 없는 폴더면 null).</summary>
    private string CurrentFolder()
    {
        if (places.Count == 0) return null;
        var p = places[places.Count - 1];
        return !p.Tracks && !p.HootList && Directory.Exists(p.Path) ? p.Path : null;
    }

    /// <summary>
    /// 설정: 소리 (모노 · 거친 음색 · 스피커 · 소리 스타일), resource 폴더 (기본 = APK에 든 것), hoot 목록 폴더들, 노래방 그림 폴더.
    /// 폴더는 왼쪽 목록에서 그 폴더로 들어간 뒤 [지금 목록 폴더로]를 누른다.
    /// </summary>
    private void ShowSettings()
    {
        float d = Resources.DisplayMetrics.Density;
        int P(int v) => (int)(v * d + 0.5f);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(P(20), P(12), P(20), P(8));

        TextView Head(string t)
        {
            var h = new TextView(this) { Text = t, TextSize = 17 };
            h.SetTypeface(null, TypefaceStyle.Bold);
            h.SetTextColor(Color.ParseColor("#12857A"));
            h.SetPadding(0, P(14), 0, P(4));
            box.AddView(h);
            return h;
        }
        TextView Note(string t)
        {
            var n = new TextView(this) { Text = t, TextSize = 13 };
            n.SetTextColor(Color.ParseColor("#555555"));
            box.AddView(n);
            return n;
        }

        Head("소리");
        var sound = new FlowRow(this, P(12), 0);
        SoundControls.Add(this, sound);
        box.AddView(sound);
        Note("소리 스타일 하나로 MIDI · ROL · IMS를 냅니다 (칩 기록 곡 · 모듈은 늘 원래 소리). 곡이 GM용인지 MT-32용인지는 곡에서 알아봅니다 (SysEx).\n"
            + "원래 소리 = 곡이 만들어진 소리: ROL · IMS · SOP는 OPL, MIDI는 OPL FM (GM 뱅크), MT-32용 MIDI는 MT-32 에뮬레이터.\n"
            + "Roland MT-32 = MIDI를 모두 MT-32 에뮬레이터로 (GM 곡은 악기가 달라짐). 8-bit = 옛 게임기 칩 소리 (MT-32 곡은 음색 번호를 GM에 맞춤).\n"
            + "MT-32 ROM: resource 폴더에 .ROM이 있으면 그것, 없으면 APK에 든 것 · " + (AppEnv.Mt32RomFolder() != null ? "있음" : "없음 → OPL FM (MT-32 음색 번호를 GM으로)") + ".");

        string here = CurrentFolder();
        string hereText = here != null ? "지금 목록 폴더: " + ShortPath(here) : "지금 목록이 폴더가 아닙니다 (곡 목록 · zip 안이면 폴더로 나와서)";

        Head("resource 폴더");
        var resText = Note("");
        Action showRes = () =>
        {
            var lines = new List<string> { JukeboxPrefs.ResourceFolder == null ? "APK에 든 파일만 씀 (기본)" : "폴더: " + ShortPath(JukeboxPrefs.ResourceFolder) };
            foreach (var f in JukeboxPrefs.ResourceFiles)
            {
                JukeboxPrefs.ResourceFile(f, out bool user);
                lines.Add("  " + f + " — " + (user ? "폴더의 것" : "APK에 든 것"));
            }
            lines.Add("STANDARD.BNK = ROL · IMS 기본 뱅크, GENMIDI.OP2 = MIDI FM 뱅크, systems.json = 기종 정의 (앱을 다시 시작한 뒤 적용)");
            resText.Text = string.Join("\n", lines);
        };
        showRes();
        var resRow = new FlowRow(this, P(8), 0);
        var setRes = SmallButton("지금 목록 폴더로", delegate { if (CurrentFolder() != null) { JukeboxPrefs.SetResourceFolder(CurrentFolder()); showRes(); } });
        setRes.Enabled = here != null;
        resRow.AddView(setRes);
        resRow.AddView(SmallButton("APK에 든 것만", delegate { JukeboxPrefs.SetResourceFolder(null); showRes(); }));
        box.AddView(resRow);

        Head("hoot 목록 (폴더 · xml 파일)");
        // Windows 설정의 Game list folders: 여러 개 등록, 위 막대 [hoot]에서 골라 엶. xml 파일 하나도 (hoot.xml · hoot_new.xml · 다른 이름)
        var hootText = Note("");
        var hootRows = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.AddView(hootRows);
        Action showHoot = null;
        showHoot = () =>
        {
            hootRows.RemoveAllViews();
            var folders = JukeboxPrefs.HootFolders.ToList();
            hootText.Text = folders.Count == 0
                ? "없음 — [xml 파일 더하기]로 목록 파일 (이름은 무엇이든 .xml)을 고르거나, 왼쪽 목록에서 hoot 목록 폴더 (xml_new 등, 제작사마다 .xml)나 그 위 hoot 폴더로 들어가 [지금 목록 폴더 더하기]. 위 막대 [hoot]에서 골라 엽니다."
                : "위 막대 [hoot]에서 골라 엽니다. 아카이브 zip은 목록 폴더면 그 위 폴더, xml 파일이면 그 파일의 폴더 (xml* 폴더 안이면 그 위) 아래 모든 폴더에서 찾습니다.";
            foreach (var f in folders)
            {
                var row = new FlowRow(this, P(6), 0);
                var name = new TextView(this) { Text = (f == JukeboxPrefs.HootFolder ? "● " : "○ ") + ShortPath(f), TextSize = 14 };
                name.SetTextColor(Color.ParseColor("#1B1B1B"));
                name.SetPadding(0, P(6), P(6), 0);
                row.AddView(name);
                string dir = f;
                row.AddView(SmallButton("▲", delegate { JukeboxPrefs.MoveHootFolder(dir, -1); showHoot(); }));
                row.AddView(SmallButton("▼", delegate { JukeboxPrefs.MoveHootFolder(dir, 1); showHoot(); }));
                row.AddView(SmallButton("빼기", delegate { JukeboxPrefs.RemoveHootFolder(dir); ForgetHootCatalog(dir); showHoot(); }));
                hootRows.AddView(row);
            }
        };
        showHoot();
        var hootRow = new FlowRow(this, P(8), 0);
        var addHoot = SmallButton("지금 목록 폴더 더하기", delegate
        {
            string dir = CurrentFolder();
            if (dir == null) return;
            // hoot 폴더 자체면 그 안의 xml* 목록 폴더들을 모두 (Windows와 같이)
            var add = new List<string>();
            if (HootCatalog.IsListFolder(dir)) add.Add(dir);
            else
            {
                try { add.AddRange(Directory.GetDirectories(dir, "xml*").Where(HootCatalog.IsListFolder).OrderBy(x => x, StringComparer.OrdinalIgnoreCase)); }
                catch (Exception) { }
            }
            if (add.Count == 0) { showHoot(); hootText.Text = "이 폴더에 hoot 목록(.xml)이 없습니다 (안의 xml* 폴더에도): " + ShortPath(dir); return; }
            int n = JukeboxPrefs.AddHootFolders(add);
            showHoot();
            if (n == 0) hootText.Text = "이미 등록한 폴더입니다: " + ShortPath(dir);
        });
        addHoot.Enabled = here != null;
        hootRow.AddView(SmallButton("xml 파일 더하기", delegate
        {
            // 안드로이드 파일 고르기 창 → OnActivityResult에서 실제 경로로 바꿔 등록
            hootSettingsRefresh = msg => { showHoot(); if (msg != null) hootText.Text = msg; };
            var pick = new Intent(Intent.ActionOpenDocument);
            pick.AddCategory(Intent.CategoryOpenable);
            pick.SetType("*/*");
            pick.PutExtra(Intent.ExtraMimeTypes, new[] { "text/xml", "application/xml", "text/plain", "application/octet-stream" });
            try { StartActivityForResult(pick, PickHootFileRequest); }
            catch (Exception ex) { hootText.Text = "파일 고르기 창을 열 수 없습니다: " + ex.Message; }
        }));
        hootRow.AddView(addHoot);
        box.AddView(hootRow);

        Head("노래방 그림 폴더 · zip");
        var karText = Note("");
        Action showKar = () => karText.Text = "곡 폴더에 그림(JPG · PNG · BMP · GIF)이 없을 때 쓸 폴더 또는 그림 zip (zip 안 하위 폴더까지): " + (JukeboxPrefs.KaraokeFolder == null ? "없음" : ShortPath(JukeboxPrefs.KaraokeFolder));
        showKar();
        Action<string> setKarTo = dir => { JukeboxPrefs.SetKaraokeFolder(dir); showKar(); wide.ReloadKaraoke(); stageP.ReloadKaraoke(); };
        var karRow = new FlowRow(this, P(8), 0);
        var setKar = SmallButton("지금 목록 폴더로", delegate { if (CurrentFolder() != null) setKarTo(CurrentFolder()); });
        setKar.Enabled = here != null;
        karRow.AddView(setKar);
        // 지금 목록 폴더의 zip 중 하나를 그림 zip으로
        string[] karZips = new string[0];
        try { if (here != null) karZips = Directory.GetFiles(here, "*.zip").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray(); } catch (Exception) { }
        var setKarZip = SmallButton("지금 목록 폴더의 zip...", delegate
        {
            if (karZips.Length == 0) return;
            new AlertDialog.Builder(this).SetTitle("노래방 그림 zip")
                .SetItems(karZips.Select(System.IO.Path.GetFileName).ToArray(), (s2, e2) => setKarTo(karZips[e2.Which]))
                .SetNegativeButton("취소", (EventHandler<DialogClickEventArgs>)null).Show();
        });
        setKarZip.Enabled = karZips.Length > 0;
        karRow.AddView(setKarZip);
        karRow.AddView(SmallButton("없음", delegate { setKarTo(null); }));
        box.AddView(karRow);
        Note(hereText);

        var scroll = new ScrollView(this);
        scroll.AddView(box);
        new AlertDialog.Builder(this).SetTitle("설정").SetView(scroll).SetPositiveButton("닫기", (EventHandler<DialogClickEventArgs>)null).Show();
    }

    private static string ShortPath(string p)
    {
        return p.StartsWith(StorageRoot, StringComparison.Ordinal) ? "저장소" + p.Substring(StorageRoot.Length) : p;
    }

    /// <summary>렌더 부하 글 (재생 중일 때만): 소리 블록 하나를 만드는 데 든 시간 ÷ 그 소리 길이.</summary>
    private static string LoadText(bool playing)
    {
        if (!playing) return "";
        double load = AndroidAudioOutput.Load;
        return "렌더 부하 " + (int)Math.Round(load * 100) + "%" + (load > 0.8 ? " — 끊길 수 있음" : "");
    }

    public override void OnConfigurationChanged(Android.Content.Res.Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        ApplyOrientation();
    }

    /// <summary>Windows 모양 버튼 (흰 면 + 회색 테두리).</summary>
    private Button SmallButton(string text, EventHandler click)
    {
        var b = Win.Button(this, text, click, false, 14);
        b.SetMinimumHeight(Dp(38));
        return b;
    }

    private TextView DeckText(float size, string color)
    {
        var t = new TextView(this) { TextSize = size };
        t.SetTextColor(Color.ParseColor(color));
        return t;
    }

    private int Dp(int v) { return (int)(v * Resources.DisplayMetrics.Density + 0.5f); }

    /// <summary>터치 건반 화면 (Jukebox 곡은 그 화면이 멈춘다). 곡을 여는 중이면 기다린다.</summary>
    private void OpenPiano()
    {
        if (busy) return;
        StartActivity(new Intent(this, typeof(PianoActivity)));
    }

    // ================================================================ 저장소 권한

    private bool HasStorageAccess()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R) return Android.OS.Environment.IsExternalStorageManager;
        return CheckSelfPermission(Android.Manifest.Permission.ReadExternalStorage) == Permission.Granted;
    }

    /// <summary>안드로이드 11 이상 = '모든 파일 접근' 설정 화면, 그 아래 = 읽기 권한 묻기.</summary>
    private void RequestStorageAccess()
    {
        emptyText.Text = "곡 폴더를 보려면 저장소 접근을 허용해 주세요.";
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            try { StartActivity(new Intent(Android.Provider.Settings.ActionManageAppAllFilesAccessPermission, Android.Net.Uri.Parse("package:" + PackageName))); }
            catch (Exception) { StartActivity(new Intent(Android.Provider.Settings.ActionManageAllFilesAccessPermission)); }
        }
        else RequestPermissions(new[] { Android.Manifest.Permission.ReadExternalStorage }, StoragePermissionRequest);
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode == StoragePermissionRequest && HasStorageAccess()) OpenStart();
    }

    protected override void OnResume()
    {
        base.OnResume();
        // '모든 파일 접근' 화면에서 돌아왔을 때
        if (places.Count == 0 && HasStorageAccess()) OpenStart();
    }

    // ================================================================ 목록

    /// <summary>처음: 지난번 폴더 (있으면), 아니면 저장소 맨 위.</summary>
    private void OpenStart()
    {
        if (places.Count > 0) return;
        string last = prefs.GetString(PrefLastFolder, null);
        if (last != null && Directory.Exists(last)) OpenRoot(last, null);
        else OpenRoot(StorageRoot, "저장소");
    }

    /// <summary>길을 처음부터 (저장소 · 지난 폴더).</summary>
    private void OpenRoot(string dir, string shown)
    {
        places.Clear();
        Enter(new Place { Path = dir, Shown = shown });
    }

    private void Enter(Place p)
    {
        places.Add(p);
        ShowPlace();
    }

    /// <summary>위로 갈 곳이 있는가: 들어온 길이 둘 이상이거나, 처음 연 폴더가 저장소 맨 위보다 아래.</summary>
    private bool CanGoUp()
    {
        if (places.Count > 1) return true;
        return places.Count == 1 && RootParent(places[0]) != null;
    }

    /// <summary>처음 연 폴더의 위 폴더 (저장소 맨 위보다 위로는 안 감, 곡 목록 · 캐시면 null).</summary>
    private static string RootParent(Place p)
    {
        if (p.Tracks || p.HootList) return null;
        string cur = p.Path.TrimEnd('/');
        if (!cur.StartsWith(StorageRoot, StringComparison.Ordinal) || cur == StorageRoot.TrimEnd('/')) return null;
        return System.IO.Path.GetDirectoryName(cur);
    }

    private void GoUp()
    {
        if (searchQuery.Length > 0) { ClearSearch(); return; }   // 검색 결과에서 위로 = 검색 끝내고 그 폴더
        if (places.Count > 1) { places.RemoveAt(places.Count - 1); ShowPlace(); return; }
        string parent = places.Count == 1 ? RootParent(places[0]) : null;
        if (parent == null) return;
        places[0] = new Place { Path = parent };
        ShowPlace();
    }

    /// <summary>안드로이드 뒤로 (제스처 · ◁ 키): 위로 갈 곳이 있으면 위로, 없으면 앱을 뒤로 보냄 (재생은 계속).</summary>
#pragma warning disable CS0618, CS0672   // OnBackPressed: 안드로이드 13+에서 '사용 중단'이지만 enableOnBackInvokedCallback을 켜지 않으면 그대로 불린다
    public override void OnBackPressed()
    {
        // 가로 화면: 목록이 닫혀 있으면 노래방 → 데크, 아니면 앱을 뒤로. 열려 있으면 위로, 더 갈 곳이 없으면 목록을 닫는다
        if (landscape && !listOpen) { if (wide.KaraokeOn) wide.SetKaraoke(false); else MoveTaskToBack(true); return; }
        if (searchQuery.Length > 0 || CanGoUp()) GoUp();
        else if (landscape) CloseList();
        else MoveTaskToBack(true);
    }
#pragma warning restore CS0618, CS0672

    private string ShownPath()
    {
        var parts = new List<string>();
        foreach (var p in places)
        {
            if (p.Shown != null) parts.Add(p.Shown);
            else if (parts.Count == 0) parts.Add(p.Path.StartsWith(StorageRoot, StringComparison.Ordinal) ? "저장소" + p.Path.Substring(StorageRoot.Length) : p.Path);
            else parts.Add(System.IO.Path.GetFileName(p.Path));
        }
        return string.Join(" › ", parts);
    }

    /// <summary>지금 곳을 뒤 스레드에서 읽어 목록에.</summary>
    private void ShowPlace()
    {
        var p = places[places.Count - 1];
        ResetSearchBox();
        searchBox.Hint = p.HootList ? "🔍 게임 · 제작사 · 아카이브 이름" : "🔍 파일 검색 (하위 폴더까지)";
        pathText.Text = ShownPath();
        bool hootLoading = p.HootList && HootCatalogFor(p.Path, false) == null;
        emptyText.Text = hootLoading ? "hoot 목록 읽는 중… (게임 1만 개 · zip 찾기, 처음은 몇 초)" : "읽는 중…";
        adapter.Set(new List<FolderEntry>());
        bool canUp = CanGoUp();
        Task.Run(() =>
        {
            List<FolderEntry> l; string err = null;
            try
            {
                if (p.HootList)
                {
                    var cat = HootCatalogFor(p.Path, true);
                    l = cat.Entries(p.Hoot ?? cat.Root);
                }
                else l = p.Tracks ? SongFolder.Tracks(p.Path) : SongFolder.List(p.Path, false);
            }
            catch (Exception ex) { l = new List<FolderEntry>(); err = ex.Message; }
            // 맨 위 [..] 줄 = 위로 (zip · 곡 목록에서도 들어온 곳으로)
            if (canUp) l.Insert(0, new FolderEntry { Kind = EntryKind.Up, Path = "", Name = ".." });
            RunOnUiThread(() =>
            {
                if (places.Count == 0 || places[places.Count - 1] != p) return;   // 그사이 다른 곳으로
                entries = placeEntries = l;
                adapter.Set(l);
                emptyText.Text = err != null ? "읽을 수 없습니다: " + err : l.Count == (canUp ? 1 : 0) ? (p.HootList ? "이 폴더에 hoot 목록(.xml)이 없습니다" : "곡 · 폴더가 없습니다") : "";
                list.SetSelection(0);
                if (!p.Tracks && !p.HootList && places.Count == 1 && !ZipCache(p.Path)) prefs.Edit().PutString(PrefLastFolder, p.Path).Apply();
                var hc = hootCatalog;
                if (p.HootList && p.Hoot == null && hootLoading && hc != null) SetStatus("hoot: 게임 " + hc.Games.Count + " · 곡 파일 있음 " + hc.Games.Count(hc.Has));
            });
        });
    }

    /// <summary>검색 칸 비우기 (검색을 다시 부르지 않음) + 하던 검색 버림.</summary>
    private void ResetSearchBox()
    {
        handler.RemoveCallbacks(runSearch);
        searchGen++;
        searchQuery = "";
        if (searchBox.Text.Length > 0)
        {
            searchSilent = true;
            searchBox.Text = "";
            searchSilent = false;
        }
    }

    /// <summary>검색 끝: 칸을 비우고 지금 곳의 목록을 다시 보임 (읽어 둔 것 그대로).</summary>
    private void ClearSearch()
    {
        bool was = searchQuery.Length > 0;
        ResetSearchBox();
        if (!was || places.Count == 0) return;
        pathText.Text = ShownPath();
        entries = placeEntries;
        adapter.Set(entries);
        emptyText.Text = entries.Count == 0 ? "곡 · 폴더가 없습니다" : "";
        list.SetSelection(0);
    }

    /// <summary>
    /// 검색 칸의 글로 찾기: 폴더면 그 아래 모든 폴더에서 파일 · 폴더 이름 (뒤 스레드, 많아야 <see cref="SearchMax"/>개),
    /// 곡 여럿 든 파일의 곡 목록이면 그 목록 안에서만. 빈 글이면 검색 끝.
    /// </summary>
    private void RunSearch()
    {
        if (places.Count == 0) return;
        string q = searchBox.Text.Trim();
        if (q.Length == 0) { ClearSearch(); return; }
        if (q == searchQuery) return;
        searchQuery = q;
        int gen = ++searchGen;
        var p = places[places.Count - 1];
        string head = ShownPath() + " › 🔍 \"" + q + "\"";
        if (p.HootList)
        {
            var cat = HootCatalogFor(p.Path, false);
            if (cat == null) { searchQuery = ""; return; }   // 아직 읽는 중
            entries = cat.Search(p.Hoot ?? cat.Root, q, SearchMax, out bool hcut);
            adapter.Set(entries);
            pathText.Text = head + " " + entries.Count + (hcut ? "개 넘음 (앞 " + SearchMax + "개만)" : "개");
            emptyText.Text = entries.Count == 0 ? "찾는 게임이 없습니다" : "";
            list.SetSelection(0);
            return;
        }
        if (p.Tracks)
        {
            entries = SongFolder.Filter(placeEntries, q);
            adapter.Set(entries);
            pathText.Text = head + " " + entries.Count + "개";
            emptyText.Text = entries.Count == 0 ? "찾는 곡이 없습니다" : "";
            list.SetSelection(0);
            return;
        }
        pathText.Text = head + " 찾는 중…";
        emptyText.Text = "찾는 중…";
        entries = new List<FolderEntry>();
        adapter.Set(entries);
        Task.Run(() =>
        {
            List<FolderEntry> l; bool cut = false;
            try { l = SongFolder.Search(p.Path, q, SearchMax, () => gen != searchGen, out cut, ZipCache(p.Path)); }   // zip 안이면 그 안의 zip · lzh도 풀어서 (Windows v3.0.14)
            catch (Exception) { l = new List<FolderEntry>(); }
            RunOnUiThread(() =>
            {
                if (gen != searchGen) return;   // 그사이 글을 고쳤거나 다른 곳으로
                entries = l;
                adapter.Set(l);
                pathText.Text = head + " " + l.Count + (cut ? "개 넘음 (앞 " + SearchMax + "개만)" : "개");
                emptyText.Text = l.Count == 0 ? "찾는 파일이 없습니다" : "";
                list.SetSelection(0);
            });
        });
    }

    private static bool ZipCache(string dir)
    {
        return dir.StartsWith(AdlibComposer.Formats.ZipFolder.CacheBase, StringComparison.Ordinal);
    }

    private void OnEntry(int index)
    {
        if (index < 0 || index >= entries.Count) return;
        var e = entries[index];
        if (e.Tag is HootNode hn) { OpenHootNode(e, hn); return; }
        if (e.Tag is HootSongRef song) { PlayHoot(song); return; }
        if (e.Kind == EntryKind.Note) return;
        switch (e.Kind)
        {
            case EntryKind.Up: GoUp(); break;
            case EntryKind.Folder:
                if (places.Count == 1 && !ZipCache(places[0].Path)) { places[0] = new Place { Path = e.Path, Shown = null }; ShowPlace(); }
                else Enter(new Place { Path = e.Path });
                break;
            case EntryKind.Multi: Enter(new Place { Path = e.Path, Shown = e.Name, Tracks = true }); break;
            case EntryKind.Zip: OpenZip(e); break;
            default: PlayPath(e.Path, SongFolder.Playlist(entries)); break;
        }
    }

    /// <summary>zip: 캐시에 풀고 (처음이면 시간이 걸린다) 그 폴더로.</summary>
    private void OpenZip(FolderEntry e)
    {
        if (busy) return;
        busy = true;
        SetStatus("zip 푸는 중: " + e.Name);
        Task.Run(() =>
        {
            string dir = null, err = null;
            try { dir = SongFolder.OpenZip(e.Path); }
            catch (Exception ex) { err = ex.Message; }
            RunOnUiThread(() =>
            {
                busy = false;
                SetStatus(err != null ? "zip을 열 수 없습니다: " + err : "");
                if (dir != null) Enter(new Place { Path = dir, Shown = e.Name });
            });
        });
    }

    // ================================================================ hoot 목록

    /// <summary>
    /// 위 막대 [hoot]: 설정에 등록한 hoot 목록 폴더 중 하나를 맨 위 (제작사들)부터 (Windows Hoot 페이지의 목록 고르기 상자).
    /// 하나면 바로, 여럿이면 고르는 창 (마지막에 고른 것에 표시).
    /// </summary>
    private void OpenHoot()
    {
        var folders = JukeboxPrefs.HootFolders.ToList();
        if (folders.Count == 0)
        {
            SetStatus("hoot 목록을 등록하세요: ⚙ 설정 → hoot 목록 [xml 파일 더하기], 또는 목록에서 xml_new 같은 폴더 (또는 hoot 폴더)로 들어가 [지금 목록 폴더 더하기]");
            return;
        }
        if (!HasStorageAccess()) { RequestStorageAccess(); return; }
        if (folders.Count == 1) { OpenHootList(folders[0]); return; }
        var names = folders.Select(f => System.IO.Path.GetFileName(f.TrimEnd('/')) + "  (" + ShortPath(System.IO.Path.GetDirectoryName(f.TrimEnd('/'))) + ")").ToArray();
        int pick = Math.Max(0, folders.IndexOf(JukeboxPrefs.HootFolder));
        AlertDialog dlg = null;
        dlg = new AlertDialog.Builder(this).SetTitle("hoot 목록")
            .SetSingleChoiceItems(names, pick, (s, e) => { dlg?.Dismiss(); OpenHootList(folders[e.Which]); })
            .SetNegativeButton("닫기", (EventHandler<DialogClickEventArgs>)null)
            .Show();
    }

    /// <summary>hoot 목록 폴더 하나를 맨 위부터 (고른 것은 다음에 [hoot]에서 표시).</summary>
    private void OpenHootList(string dir)
    {
        if (!Directory.Exists(dir) && !HootCatalog.IsListFile(dir)) { SetStatus("hoot 목록 폴더 · 파일이 없습니다: " + ShortPath(dir) + " (⚙ 설정에서 빼거나 다시 등록하세요)"); return; }
        if (dir != JukeboxPrefs.HootFolder) JukeboxPrefs.PickHootFolder(dir);
        SetStatus("");
        places.Clear();
        Enter(new Place { Path = dir, Shown = "hoot · " + System.IO.Path.GetFileName(dir.TrimEnd('/')), HootList = true });
    }

    /// <summary>설정의 [xml 파일 더하기]에서 고른 파일: 실제 경로로 바꿔 hoot 목록에 등록 (아카이브 zip을 그 둘레 폴더에서 찾아야 해서 경로가 필요).</summary>
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != PickHootFileRequest) return;
        var refresh = hootSettingsRefresh;
        hootSettingsRefresh = null;
        if (resultCode != Result.Ok || data?.Data == null) return;
        string path = DocumentPath(data.Data);
        string msg;
        if (path == null) msg = "이 파일의 경로를 알 수 없습니다 (내부 저장소 · SD 카드의 파일을 고르세요): " + data.Data;
        else if (!path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) msg = "xml 파일이 아닙니다: " + ShortPath(path);
        else if (!HootCatalog.IsListFile(path)) msg = "파일을 읽을 수 없습니다 (저장소 권한 · 경로): " + ShortPath(path);
        else
        {
            int n = JukeboxPrefs.AddHootFolders(new[] { path });
            msg = n == 0 ? "이미 등록한 파일입니다: " + ShortPath(path) : null;
        }
        if (refresh != null) refresh(msg);
        else if (msg != null) SetStatus(msg);
    }

    /// <summary>
    /// 문서 고르기 창의 uri → 파일 경로. 외부 저장소 문서 ("primary:Hoot/a.xml" → /storage/emulated/0/Hoot/a.xml, "1234-ABCD:…" → /storage/1234-ABCD/…)
    /// · 다운로드의 "raw:/storage/…" · file:// 만. 모르는 곳이면 null.
    /// </summary>
    private string DocumentPath(Android.Net.Uri uri)
    {
        try
        {
            if (uri.Scheme == "file") return uri.Path;
            if (!Android.Provider.DocumentsContract.IsDocumentUri(this, uri)) return null;
            string id = Android.Provider.DocumentsContract.GetDocumentId(uri) ?? "";
            if (id.StartsWith("raw:", StringComparison.Ordinal)) return id.Substring(4);
            if (uri.Authority == "com.android.externalstorage.documents")
            {
                int c = id.IndexOf(':');
                if (c < 0) return null;
                string vol = id.Substring(0, c), rel = id.Substring(c + 1);
                string baseDir = vol.Equals("primary", StringComparison.OrdinalIgnoreCase) ? StorageRoot.TrimEnd('/') : "/storage/" + vol;
                return baseDir + "/" + rel;
            }
        }
        catch (Exception) { }
        return null;
    }

    /// <summary>
    /// 읽어 둔 hoot 목록. 그 폴더 것이 아니면: <paramref name="load"/>면 읽기를 (하나만) 시작해 끝날 때까지 기다림 — 뒤 스레드에서만,
    /// 아니면 null (화면 스레드는 기다리지 않는다). 읽기에 실패하면 예외.
    /// </summary>
    private static HootCatalog HootCatalogFor(string listDir, bool load)
    {
        Task<HootCatalog> t;
        lock (hootLock)
        {
            if (hootCatalog != null && hootCatalog.ListDir == listDir) return hootCatalog;
            if (!load) return null;
            if (hootLoad == null || hootLoadDir != listDir || hootLoad.IsFaulted)
            {
                hootLoadDir = listDir;
                hootLoad = Task.Run(() => HootCatalog.Load(listDir));
            }
            t = hootLoad;
        }
        var c = t.GetAwaiter().GetResult();
        lock (hootLock) if (hootLoadDir == listDir) hootCatalog = c;
        return c;
    }

    /// <summary>등록에서 뺀 목록 폴더면 읽어 둔 것을 버림 (null = 무엇이든).</summary>
    private static void ForgetHootCatalog(string listDir = null)
    {
        lock (hootLock)
        {
            if (listDir == null || hootCatalog?.ListDir == listDir) hootCatalog = null;
            if (listDir == null || hootLoadDir == listDir) { hootLoad = null; hootLoadDir = null; }
        }
    }

    /// <summary>hoot 묶음 · 게임 줄: 그 아래로. 아직 재생하지 못하는 기종의 게임은 zip을 폴더로 연다 (안의 KSS · NSF · SPC … 는 그대로 재생).</summary>
    private void OpenHootNode(FolderEntry e, HootNode node)
    {
        var p = places[places.Count - 1];
        var cat = HootCatalogFor(p.Path, false);
        if (cat == null) return;
        if (node.Level == HootLevel.Game)
        {
            var g = node.Game;
            string zip = cat.ZipOf(g);
            if (!cat.Has(g)) SetStatus(g.Titles.Count == 0 ? "곡 목록(titlelist)이 없는 항목입니다" : "곡 파일이 없습니다: " + HootCatalog.FirstArchive(g.Archive) + ".zip");
            else if (!HootCatalog.Playable(g))
            {
                SetStatus(g.Driver + " / " + g.DriverType + "는 아직 재생하지 못합니다 — zip을 폴더로 엽니다");
                OpenZip(new FolderEntry { Kind = EntryKind.Zip, Path = zip, Name = System.IO.Path.GetFileName(zip) });
                return;
            }
            else SetStatus("");
        }
        string shown = node.Level == HootLevel.Game ? HootCatalog.GameText(node.Game) : e.Name;
        Enter(new Place { Path = p.Path, Shown = shown, HootList = true, Hoot = node });
    }

    /// <summary>hoot 곡: 아카이브 zip을 캐시에 풀고 게임 항목을 .hoot로 써서 (뒤 스레드) 그 게임의 곡들을 재생 목록으로.</summary>
    private void PlayHoot(HootSongRef song)
    {
        if (busy || places.Count == 0) return;
        var cat = HootCatalogFor(places[places.Count - 1].Path, false);
        if (cat == null) return;
        busy = true;
        SetStatus("zip 푸는 중: " + HootCatalog.FirstArchive(song.Game.Archive) + ".zip");
        Task.Run(() =>
        {
            string hoot = null, err = null, open = null;
            try { hoot = cat.Prepare(song.Game, out err, out open); }
            catch (Exception ex) { err = "zip을 열 수 없습니다: " + ex.Message; }
            RunOnUiThread(() =>
            {
                busy = false;
                if (hoot == null)
                {
                    SetStatus(err);
                    if (open != null) OpenZip(new FolderEntry { Kind = EntryKind.Zip, Path = open, Name = System.IO.Path.GetFileName(open) });
                    return;
                }
                var paths = HootCatalog.SongPaths(hoot, song.Game);
                // 보이는 곡 줄의 자리 표시 경로를 실제 경로로 (재생 표시 · 다음 곡)
                foreach (var x in entries.Concat(placeEntries))
                    if (x.Tag is HootSongRef r && r.Game == song.Game && r.Index < paths.Count) x.Path = paths[r.Index];
                PlayPath(paths[song.Index], paths);
            });
        });
    }

    // ================================================================ 재생

    /// <summary>곡 열기 + 재생 (뒤 스레드에서 열기).</summary>
    private void PlayPath(string path, List<string> newPlaylist)
    {
        if (busy) return;
        busy = true;
        if (newPlaylist != null) playlist = newPlaylist;
        SetStatus("여는 중: " + System.IO.Path.GetFileName(AdlibComposer.Audio.ChipSongs.FilePart(path)));
        adapter.Playing = path;
        Task.Run(() =>
        {
            var s = AppEnv.Session;
            bool ok = s.Load(path, out string err);
            if (ok) s.Play();
            RunOnUiThread(() =>
            {
                busy = false;
                SetStatus(ok ? "" : "열 수 없습니다: " + err);
                if (!ok) adapter.Playing = s.Path;
                Refresh();
            });
        });
    }

    private void TogglePlay()
    {
        if (busy) return;
        var s = AppEnv.Session;
        if (!s.HasSong)
        {
            var hootSong = entries.FirstOrDefault(x => x.Tag is HootSongRef);
            if (hootSong != null) { PlayHoot((HootSongRef)hootSong.Tag); return; }
            var first = SongFolder.Playlist(entries);
            if (first.Count > 0) PlayPath(first[0], first);
            return;
        }
        s.Toggle();
        Refresh();
    }

    private void PlayNeighbor(int dir)
    {
        if (busy || playlist.Count == 0) return;
        int i = playlist.IndexOf(AppEnv.Session.Path);
        int next = i < 0 ? 0 : i + dir;
        if (next < 0 || next >= playlist.Count) return;
        PlayPath(playlist[next], null);
    }

    private void Refresh()
    {
        if (busy) return;
        var s = AppEnv.Session;
        if (s.Update())
        {
            // 곡이 끝났다
            if (repeat.Checked) s.Play();
            else if (autoNext.Checked)
            {
                int i = playlist.IndexOf(s.Path);
                if (i >= 0 && i + 1 < playlist.Count) { PlayPath(playlist[i + 1], null); return; }
            }
        }
        bool nowPlaying = s.State == PlayState.Playing;
        if (landscape)
        {
            wide.Update(LoadText(nowPlaying));
            if (nowPlaying != servicePlaying) { servicePlaying = nowPlaying; PlaybackService.Update(this, nowPlaying, s.Title); }
            return;
        }
        titleText.Text = s.HasSong ? s.Title : "곡 없음";
        infoText.Text = s.Info;
        detailText.Text = s.Detail;
        detailText.Visibility = s.Detail.Length > 0 ? ViewStates.Visible : ViewStates.Gone;
        double len = s.LengthSeconds, pos = s.PositionSeconds;
        lenText.Text = Clock(len);
        if (!seekDragging)
        {
            seek.Progress = len > 0 ? (int)(pos / len * 1000) : 0;
            posText.Text = Clock(pos);
        }
        seek.Enabled = s.HasSong;
        playButton.Text = s.State == PlayState.Playing ? "❚❚" : "▶";

        // 재생 중이면 전경 서비스 (화면을 꺼도 계속)
        bool playing = s.State == PlayState.Playing;
        if (playing != servicePlaying) { servicePlaying = playing; PlaybackService.Update(this, playing, s.Title); }
        loadText.Text = LoadText(playing);

        // 세로 화면: 속도 · 키 값, 표시 묶음 (가사 · 믹서 · 표시 방식)
        speedValue.Text = (int)Math.Round(s.Options.Speed * 100) + "%";
        keyValue.Text = WideDeck.KeyText(s.Options.Transpose);
        if (stageP.Parent != null) stageP.Update();
    }

    private static string Clock(double sec)
    {
        int t = (int)Math.Max(0, sec);
        return (t / 60).ToString("0") + ":" + (t % 60).ToString("00");
    }

    protected override void OnDestroy()
    {
        handler.RemoveCallbacks(tick);
        // 앱이 정말 끝날 때 (회전 · 설정 바뀜으로 다시 만들 때는 아님): 곡도 멈춤. 뒤로 키는 앱을 뒤로 보내기만 해서 계속 재생
        if (IsFinishing)
        {
            try { AppEnv.Session?.Stop(); } catch (Exception) { }
            servicePlaying = false;
            PlaybackService.Update(this, false, null);
        }
        base.OnDestroy();
    }

    // ================================================================ 목록 줄

    private sealed class EntryAdapter : BaseAdapter<FolderEntry>
    {
        private readonly Activity owner;
        private List<FolderEntry> items = new List<FolderEntry>();
        private string playing;

        public EntryAdapter(Activity owner) { this.owner = owner; }

        public void Set(List<FolderEntry> l) { items = l; NotifyDataSetChanged(); }
        public string Playing { get { return playing; } set { playing = value; NotifyDataSetChanged(); } }

        public override FolderEntry this[int position] { get { return items[position]; } }
        public override int Count { get { return items.Count; } }
        public override long GetItemId(int position) { return position; }

        public override View GetView(int position, View convertView, ViewGroup parent)
        {
            var row = convertView as LinearLayout;
            TextView name, detail;
            if (row == null)
            {
                float d = owner.Resources.DisplayMetrics.Density;
                row = new LinearLayout(owner);
                row.SetGravity(GravityFlags.CenterVertical);
                row.SetPadding((int)(10 * d), (int)(9 * d), (int)(10 * d), (int)(9 * d));
                name = new TextView(owner) { TextSize = 15 };
                name.SetSingleLine(true);
                name.Ellipsize = Android.Text.TextUtils.TruncateAt.Middle;
                detail = new TextView(owner) { TextSize = 12 };
                detail.SetTextColor(Color.ParseColor("#6E6E6E"));
                detail.SetPadding((int)(8 * d), 0, 0, 0);
                row.AddView(name, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
                row.AddView(detail);
            }
            else { name = (TextView)row.GetChildAt(0); detail = (TextView)row.GetChildAt(1); }
            var e = items[position];
            string icon = e.Kind == EntryKind.Folder || e.Kind == EntryKind.Up ? "📁 " : e.Kind == EntryKind.Zip ? "🗜 " : e.Kind == EntryKind.Multi ? "▸ "
                : e.Kind == EntryKind.Track ? "   ♪ " : e.Kind == EntryKind.Note ? "   · " : "♪ ";
            name.Text = icon + e.Name;
            bool now = playing != null && e.IsPlayable && e.Path == playing;
            // hoot: 곡 파일(zip) 없음 = 빨강, 아직 재생하지 못하는 기종 = 회색
            name.SetTextColor(Color.ParseColor(now ? "#0A7C70" : e.Shade == EntryShade.Missing ? "#C62828" : e.Shade == EntryShade.Unsupported ? "#9E9E9E"
                : e.IsPlayable || e.Kind == EntryKind.Multi ? "#1B1B1B" : "#333333"));
            name.SetTypeface(null, now ? TypefaceStyle.Bold : TypefaceStyle.Normal);
            detail.Text = e.Detail;
            return row;
        }
    }
}
