using System;
using System.Collections.Generic;
using UnityEngine;

public class ClassroomManager : MonoBehaviour
{
    [Serializable]
    public class Seat
    {
        [Tooltip("The classroom body for this desk.")]
        public StudentPosture posture;

        [Tooltip("The decoy behaviour on that same body. Required on every seat, including " +
                 "the one the player ends up in - it just gets switched off there.")]
        public NpcStudent npc;

        [Tooltip("老师端打这个身体用的组件——必须拖同一个身体上的 HitStudent（跟上面 posture/npc " +
                 "是同一个物体或同一层子物体）。直接拖引用，不再靠 direction 枚举两边分别配、" +
                 "容易配错导致'player is at seat'和'valid student'对不上。")]
        public HitStudent hitStudent;

        [Tooltip("仅用于调试面板显示、日志可读性；不再用于匹配打击目标（改用上面的 hitStudent 引用了）。")]
        public SelectDirection direction;
        // camera start position
        public Transform cameraStartAnchor;

        [Tooltip("Optional label for the debug overlay.")]
        public string label = "Seat";

        [NonSerialized] public bool isPlayerSeat;
    }

    [Header("Seats")]
    [SerializeField] private List<Seat> seats = new List<Seat>();

    [Header("Player")]
    [Tooltip("Optional. Leave empty to test the NPCs on their own - every seat then " +
             "behaves as a decoy.")]
    [SerializeField] private StudentAvatar playerAvatar;

    [Header("Crowd control")]
    [Tooltip("How many decoys may be standing at the same time. 1 keeps the teacher's read " +
             "clean; raise it for chaos.")]
    [SerializeField] private int maxSimultaneousStanding = 1;

    [Header("Startup")]
    [Tooltip("ON: everybody is snapped seated in Start, so the scene always opens tidy.")]
    [SerializeField] private bool forceSeatedOnStart = true;

    [Tooltip("ON: the round begins by itself right after Start. Turn this OFF once the real " +
             "start flow calls BeginRound().")]
    [SerializeField] private bool autoBeginForTesting = false;

    [Header("Debug")]
    [Tooltip("Draws a small overlay with each seat's state and two test buttons.")]
    [SerializeField] private bool showDebugOverlay = true;

    private readonly HashSet<NpcStudent> standingNpcs = new HashSet<NpcStudent>();
    private GUIStyle overlayStyle;
    private Texture2D overlayTexture;

    public event Action OnRoundBegan;
    public event Action OnRoundEnded;
    
    public event Action<bool> OnAnyNpcPostureChanged;

    public bool RoundRunning { get; private set; }

    public bool AnyNpcStanding => standingNpcs.Count > 0;

    public Seat PlayerSeat { get; private set; }
    public bool HasPlayerSeat => PlayerSeat != null;
    public SelectDirection PlayerDirection => PlayerSeat != null ? PlayerSeat.direction : default;
    
    public HitStudent PlayerHitStudent => PlayerSeat?.hitStudent;
    
    public bool AllSeated
    {
        get
        {
            foreach (Seat seat in seats)
            {
                if (seat?.posture == null) continue;
                if (!seat.posture.IsFullySeated) return false;
            }
            return true;
        }
    }

    public bool AllNpcsSeated
    {
        get
        {
            foreach (Seat seat in seats)
            {
                if (seat?.npc == null || seat.isPlayerSeat) continue;
                if (seat.npc.IsStanding) return false;
            }
            return true;
        }
    }

    private void Awake()
    {
        AssignSeats();
    }

    private void Start()
    {
        if (forceSeatedOnStart) ForceAllSeated();
        if (autoBeginForTesting) BeginRound();
    }

    private void OnDestroy()
    {
        if (overlayTexture != null) Destroy(overlayTexture);
    }
    
    private void AssignSeats()
    {
        if (seats == null || seats.Count == 0)
        {
            Debug.LogError("[Classroom] No seats assigned.");
            return;
        }

        foreach (Seat seat in seats)
        {
            if (seat == null) continue;
            seat.isPlayerSeat = false;
            seat.npc?.Bind(this);
        }

        if (playerAvatar == null)
        {
            PlayerSeat = null;
            SetNpcBehavioursEnabled();
        }
    }

    public void ResolvePlayerSeat(HitStudent chosen)
    {
        if (playerAvatar == null)
        {

            Debug.LogWarning("[Classroom] ResolvePlayerSeat called but Player Avatar is not " +
                             "assigned on ClassroomManager - treating this as a pure NPC test " +
                             "scene, nothing will be bound. Drag the player's StudentAvatar into " +
                             "the Player Avatar field if you want a real player seat.");
            return;
        }
        if (HasPlayerSeat)
        {
            Debug.Log("[Classroom] ResolvePlayerSeat called again after a seat was already " +
                     $"resolved ('{PlayerSeat.label}') - ignoring the repeat call.");
            return;
        }
        if (chosen == null)
        {
            Debug.LogWarning("[Classroom] ResolvePlayerSeat called with a null HitStudent.");
            return;
        }

        Seat match = null;
        foreach (Seat seat in seats)
        {
            if (seat != null && seat.hitStudent == chosen)
            {
                match = seat;
                break;
            }
        }

        if (match == null)
        {
            Debug.LogWarning($"[Classroom] No Seat.hitStudent matches the chosen HitStudent " +
                             $"'{chosen.name}' - check every Seat has its Hit Student field dragged, " +
                             "and that it points at the same body ChooseStudentManager picked.");
            SetNpcBehavioursEnabled();
            return;
        }

        PlayerSeat = match;
        match.isPlayerSeat = true;
        playerAvatar.BindSeat(match.posture, match.cameraStartAnchor);
        SetNpcBehavioursEnabled();
        Debug.Log($"[Classroom] player is at seat '{match.label}' (matches chosen HitStudent '{chosen.name}')");
    }

    private void SetNpcBehavioursEnabled()
    {
        foreach (Seat seat in seats)
        {
            if (seat?.npc == null) continue;
            seat.npc.enabled = !seat.isPlayerSeat;
        }
    }

    public void ForceAllSeated()
    {
        RoundRunning = false;
        ClearStandingNpcs();

        foreach (Seat seat in seats)
        {
            if (seat == null) continue;

            if (seat.npc != null && !seat.isPlayerSeat) seat.npc.SnapSeated();
            else seat.posture?.SnapSeated();
        }
    }

    public void BeginRound()
    {
        if (RoundRunning) return;
        RoundRunning = true;

        foreach (Seat seat in seats)
        {
            if (seat?.npc == null || seat.isPlayerSeat) continue;
            seat.npc.BeginWandering();
        }

        Debug.Log("[Classroom] round began - decoys are live");
        OnRoundBegan?.Invoke();
    }

    public void EndRound()
    {
        if (!RoundRunning) return;
        RoundRunning = false;

        foreach (Seat seat in seats)
        {
            if (seat?.npc == null || seat.isPlayerSeat) continue;
            seat.npc.StopAndSit();
        }

        ClearStandingNpcs();
        Debug.Log("[Classroom] round ended");
        OnRoundEnded?.Invoke();
    }
    
    public bool TryReserveStand(NpcStudent npc)
    {
        if (npc == null) return false;
        if (standingNpcs.Contains(npc)) return true;
        if (standingNpcs.Count >= Mathf.Max(1, maxSimultaneousStanding)) return false;

        bool wasAnyNpcStanding = AnyNpcStanding;
        standingNpcs.Add(npc);

        if (!wasAnyNpcStanding)
            OnAnyNpcPostureChanged?.Invoke(true);

        return true;
    }

    public void ReleaseStand(NpcStudent npc)
    {
        if (npc == null || !standingNpcs.Remove(npc)) return;

        if (!AnyNpcStanding)
            OnAnyNpcPostureChanged?.Invoke(false);
    }

    private void ClearStandingNpcs()
    {
        if (!AnyNpcStanding) return;

        standingNpcs.Clear();
        OnAnyNpcPostureChanged?.Invoke(false);
    }
    
}


