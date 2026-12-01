using System;
using UnityEngine;

/// <summary>Story progression and the persistent discovery book for the first wish.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(MolecularView))]
public sealed class Chapter : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int WorkshopArrivalVisible();
#endif
    public enum Page { Intro, Arrival, Welcome, Letter, Partners, Place, LensNote, Ready, Reaction, Result, WaterNote, Trace, Ending, Workshop }

    public Page State { get; private set; }
    public string Partner { get; private set; }
    public string CarbonForm { get; private set; } = "";
    public string SelectedKey => CarbonForm == "Crystal" ? "C_Crystal" : Partner;
    public float ArrivalProgress { get; private set; }
    public float PresentationDelta { get; private set; }
    public float PresentationTime { get; private set; }
    public bool AtlasOpen { get; private set; }
    public float AtlasProgress { get; private set; }
    public bool AtlasVisible => AtlasOpen || AtlasProgress > 0f;
    public bool IsStory => State == Page.Letter || State == Page.LensNote || State == Page.WaterNote;
    public int Bonds { get; private set; }
    public float ReactionProgress { get; private set; }
    public float LensClose => State == Page.Trace && Bonds == 2 && !IsReview
        ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.27f, .69f, completionGlow)) : 0f;
    public const float EndingDuration = 7.35f;
    public float EndingElapsed { get; private set; }
    public bool EndingReady => State == Page.Ending && EndingElapsed >= EndingDuration;
    public bool Completed { get; private set; }
    public bool IsReview { get; private set; }
    public event Action Changed;

    const string DiscoveriesKey = "wishworkshop.ch01.discoveries.v1";
    const string CompletionKey = "wishworkshop.ch01.fulfilled.v1";
    static readonly string[] Entries = { "O", "H", "C", "He", "H2O", "CO2" };
    int discoveries;
    int traced;
    float completionGlow;
    bool lensExplained;
    Page reviewOrigin;

    void Awake()
    {
        discoveries = PlayerPrefs.GetInt(DiscoveriesKey, 0);
        Completed = PlayerPrefs.GetInt(CompletionKey, 0) == 1;
        Partner = "";
        State = Page.Intro;
    }

    public bool Known(string key)
    {
        int index = Array.IndexOf(Entries, key);
        return index >= 0 && (discoveries & (1 << index)) != 0;
    }

    void Discover(string key)
    {
        int index = Array.IndexOf(Entries, key);
        if (index < 0 || Known(key)) return;
        discoveries |= 1 << index;
        PlayerPrefs.SetInt(DiscoveriesKey, discoveries);
        PlayerPrefs.Save();
    }

    void Show(Page page)
    {
        if (page != Page.Ending) EndingElapsed = 0f;
        State = page;
        Changed?.Invoke();
    }

    public void InviteVisitor()
    {
        if (State == Page.Intro && !AtlasVisible) Show(Page.Arrival);
    }

    public void ReadWish()
    {
        if (State != Page.Welcome || AtlasVisible) return;
        Discover("O");
        Show(Page.Letter);
    }

    public void AdvanceStory()
    {
        if (AtlasVisible) return;
        switch (State)
        {
            case Page.Letter: Show(Page.Partners); break;
            case Page.LensNote:
                lensExplained = true;
                Show(Page.Ready);
                break;
            case Page.WaterNote: BeginObservation(false); break;
        }
    }

    public void Choose(string partner)
    {
        if (State != Page.Partners || AtlasVisible) return;
        if (partner != "H" && partner != "C" && partner != "C_Crystal" && partner != "He") return;
        Partner = partner == "C_Crystal" ? "C" : partner;
        CarbonForm = Partner == "C" ? (partner == "C_Crystal" ? "Crystal" : "Dark") : "";
        ReactionProgress = 0f;
        Discover(Partner);
        Show(Page.Place);
    }

    public void PlacePartner()
    {
        if (State != Page.Place || AtlasVisible) return;
        Show(lensExplained ? Page.Ready : Page.LensNote);
    }

    public void StartReaction()
    {
        if (State != Page.Ready || AtlasVisible) return;
        ReactionProgress = 0f;
        Show(Page.Reaction);
    }

    void Update()
    {
        PresentationDelta = Mathf.Min(Time.unscaledDeltaTime, .10f);
#if UNITY_WEBGL && !UNITY_EDITOR
        if (WorkshopArrivalVisible() == 0) PresentationDelta = 0;
#endif
        if (PresentationDelta <= 0) return;
        PresentationTime += PresentationDelta;
        if (AtlasVisible)
        {
            float target = AtlasOpen ? 1f : 0f;
            if (AtlasProgress != target)
            {
                AtlasProgress = Mathf.MoveTowards(AtlasProgress, target, PresentationDelta / 1.05f);
                if (AtlasProgress == target) Changed?.Invoke();
            }
            return;
        }
        if (State == Page.Arrival)
        {
            // A slow first WebGL frame must still leave time to see the visitor arrive.
            ArrivalProgress = Mathf.MoveTowards(ArrivalProgress, 1f, PresentationDelta / 2.45f);
            if (ArrivalProgress == 1f) Show(Page.Welcome);
        }
        else if (State == Page.Reaction)
        {
            float seconds = Partner == "He" ? 3.4f : 5.2f;
            ReactionProgress = Mathf.Min(1f, ReactionProgress + PresentationDelta / seconds);
            if (ReactionProgress >= 1f)
            {
                if (Partner == "H") Discover("H2O");
                if (Partner == "C") Discover("CO2");
                Show(Page.Result);
            }
        }
        else if (State == Page.Trace && Bonds == 2)
        {
            completionGlow += PresentationDelta;
            if (completionGlow >= 0.7f) FinishObservation();
        }
        else if (State == Page.Ending && !EndingReady)
        {
            EndingElapsed = Mathf.MoveTowards(EndingElapsed, EndingDuration, PresentationDelta);
        }
    }

    public void Continue()
    {
        if (AtlasVisible) return;
        if (State == Page.Result)
        {
            if (Partner == "H") Show(Page.WaterNote);
            else Back();
        }
        else if (State == Page.Trace && IsReview) FinishObservation();
    }

    public void Back()
    {
        if (AtlasVisible) { CloseAtlas(); return; }
        if (State == Page.Trace && IsReview) { FinishObservation(); return; }
        if (State != Page.Place && State != Page.Ready && (State != Page.Result || Partner == "H")) return;
        Partner = "";
        CarbonForm = "";
        ReactionProgress = 0f;
        Show(Page.Partners);
    }

    public void ToggleAtlas()
    {
        AtlasOpen = !AtlasOpen;
        Changed?.Invoke();
    }

    public void CloseAtlas()
    {
        if (!AtlasOpen) return;
        AtlasOpen = false;
        Changed?.Invoke();
    }

    void BeginObservation(bool review)
    {
        IsReview = review;
        reviewOrigin = State;
        traced = 0;
        Bonds = 0;
        completionGlow = 0f;
        Show(Page.Trace);
    }

    public bool BondDone(int index)
    {
        return (index == 0 || index == 1) && (traced & (1 << index)) != 0;
    }

    public void SubmitBond(int index)
    {
        if (AtlasVisible || State != Page.Trace || index < 0 || index > 1 || BondDone(index)) return;
        traced |= 1 << index;
        Bonds++;
        Changed?.Invoke();
    }

    void FinishObservation()
    {
        if (IsReview)
        {
            IsReview = false;
            if (reviewOrigin == Page.Ending) EndingElapsed = EndingDuration;
            Show(reviewOrigin);
            return;
        }
        if (Bonds != 2) return;
        if (!Completed)
        {
            Completed = true;
            PlayerPrefs.SetInt(CompletionKey, 1);
            PlayerPrefs.Save();
        }
        Show(Page.Ending);
    }

    public void Review()
    {
        if (AtlasVisible || !Known("H2O") || (!EndingReady && State != Page.Workshop)) return;
        Partner = "H";
        CarbonForm = "";
        BeginObservation(true);
    }

    public void ReturnWorkshop()
    {
        if (!EndingReady || AtlasVisible) return;
        Show(Page.Workshop);
    }

    public void ReplayEnding()
    {
        if (!EndingReady || AtlasVisible) return;
        EndingElapsed = 0f;
        Changed?.Invoke();
    }

    public void Replay()
    {
        if (AtlasVisible || (!EndingReady && State != Page.Workshop)) return;
        Partner = "";
        CarbonForm = "";
        ArrivalProgress = 0f;
        IsReview = false;
        lensExplained = false;
        ReactionProgress = 0f;
        traced = Bonds = 0;
        Show(Page.Intro);
    }
}
