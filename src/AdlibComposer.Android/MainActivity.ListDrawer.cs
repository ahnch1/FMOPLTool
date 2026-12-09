using System;
using Android.Graphics;
using Android.Views;
using Android.Widget;

namespace AdlibComposer.Droid;

/// <summary>
/// v4.0.5 (Windows v4.0.3과 같이): 가로 화면에서 목록 (폴더 · hoot)은 평소 숨기고 데크가 화면 전체를 쓴다.
/// 위 막대 맨 왼쪽 [☰ 목록]을 누르면 목록이 왼쪽에서 밀려 나와 데크 위에 덮인다.
/// 닫기 = [☰ 목록] · 목록 바깥 (어둡게 덮은 곳) 누르기 · 뒤로 (위로 갈 곳이 없을 때). 세로 화면은 예전처럼 위에 목록 5줄.
/// </summary>
public partial class MainActivity
{
    private const int DrawerSlideMs = 160;
    /// <summary>가로 화면 판: 데크 (꽉) · 어둡게 덮는 판 · 목록 (왼쪽).</summary>
    private FrameLayout landHost;
    private View scrim;
    private Button listButton;
    private bool landscape, listOpen;

    private void BuildDrawer()
    {
        landHost = new FrameLayout(this);
        scrim = new View(this) { Visibility = ViewStates.Gone, Clickable = true };
        scrim.SetBackgroundColor(Color.Argb(70, 0, 0, 0));
        scrim.Click += delegate { CloseList(); };
    }

    private int DrawerWidth() { return Math.Max(Dp(300), Resources.DisplayMetrics.WidthPixels * 42 / 100); }

    /// <summary>가로 화면: 판에 데크 · 덮개 · 목록을 놓는다 (목록은 닫힌 채, 곡이 없으면 열린 채).</summary>
    private void PlaceDrawer()
    {
        landHost.RemoveAllViews();
        listPane.Elevation = Dp(8);   // 데크 위에 그림자
        landHost.AddView(wide, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        landHost.AddView(scrim, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        landHost.AddView(listPane, new FrameLayout.LayoutParams(DrawerWidth(), ViewGroup.LayoutParams.MatchParent, GravityFlags.Start));
        bool open = listOpen || !AppEnv.Session.HasSong;   // 처음 (곡 없음)은 목록부터
        listOpen = !open;
        if (open) OpenList(false); else CloseList(false);
    }

    /// <summary>목록을 연다 (가로 화면만, 세로는 늘 보임).</summary>
    private void OpenList(bool animate = true)
    {
        if (!landscape || listOpen) return;
        listOpen = true;
        listPane.Animate().Cancel();
        listPane.Visibility = scrim.Visibility = ViewStates.Visible;
        if (animate)
        {
            listPane.TranslationX = -DrawerWidth();
            listPane.Animate().TranslationX(0).SetDuration(DrawerSlideMs).Start();
        }
        else listPane.TranslationX = 0;
        MarkListButton(true);
    }

    /// <summary>목록을 닫는다 (가로 화면만).</summary>
    private void CloseList(bool animate = true)
    {
        if (!landscape || !listOpen) return;
        listOpen = false;
        listPane.Animate().Cancel();
        scrim.Visibility = ViewStates.Gone;
        if (searchBox.HasFocus) HideKeyboard();
        if (animate) listPane.Animate().TranslationX(-DrawerWidth()).SetDuration(DrawerSlideMs).WithEndAction(new Java.Lang.Runnable(() => { if (!listOpen) listPane.Visibility = ViewStates.Gone; })).Start();
        else listPane.Visibility = ViewStates.Gone;
        MarkListButton(false);
    }

    private void ToggleList() { if (listOpen) CloseList(); else OpenList(); }

    /// <summary>세로 화면으로: 목록을 판에서 빼고 보이게 (밀어 둔 자리 · 그림자도 원래대로).</summary>
    private void UnplaceDrawer()
    {
        landHost.RemoveAllViews();
        listPane.Animate().Cancel();
        listPane.TranslationX = 0;
        listPane.Elevation = 0;
        listPane.Visibility = ViewStates.Visible;
        scrim.Visibility = ViewStates.Gone;
    }

    /// <summary>[☰ 목록] 눌린 모양: 열려 있으면 청록 바탕.</summary>
    private void MarkListButton(bool on)
    {
        if (on) listButton.SetBackgroundColor(WideDeck.Accent);
        else listButton.Background = listButtonFace;
    }

    private Android.Graphics.Drawables.Drawable listButtonFace;
}
