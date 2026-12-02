using UnityEngine;

/// <summary>
/// Muhafızın konuşmaları: durum değiştikçe (şüphe, fark etme, kaybetme, vazgeçme) ve devriyede
/// ara sıra kısa laflar eder. Laflar Lines sınıfındadır. Aynı muhafız art arda gevezelik etmez.
/// </summary>
[RequireComponent(typeof(GuardAI))]
public class GuardBarks : MonoBehaviour
{
    [SerializeField] private Vector2 idleInterval = new Vector2(14f, 28f);
    [Tooltip("Devriye lafları yalnız oyuncu bu kadar yakındayken edilir (uzaktaki laf boşa gider).")]
    [SerializeField, Min(1f)] private float idleHearRange = 11f;
    [SerializeField, Min(0f)] private float minGap = 3f;
    [SerializeField, Range(0f, 1f)] private float suspiciousChance = 0.8f;
    [SerializeField, Range(0f, 1f)] private float giveUpChance = 0.85f;

    private GuardAI guard;
    private GuardAI.State lastState;
    private float nextIdle, lastSpoke = -10f, lastChaseTime = -10f;
    private Transform player;

    private void Awake()
    {
        guard = GetComponent<GuardAI>();
        lastState = guard.CurrentState;
        nextIdle = Time.time + Random.Range(idleInterval.x * 0.4f, idleInterval.y);
    }

    private void OnEnable()
    {
        SecurityEvents.PlayerCaught += OnCaught;
        SecurityEvents.AlarmRaised += OnAlarm;
    }

    private void OnDisable()
    {
        SecurityEvents.PlayerCaught -= OnCaught;
        SecurityEvents.AlarmRaised -= OnAlarm;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        GuardAI.State state = guard.CurrentState;
        if (state == GuardAI.State.Chase) lastChaseTime = Time.time;
        if (state != lastState)
        {
            OnStateChanged(lastState, state);
            lastState = state;
        }

        if (state == GuardAI.State.Patrol && GameManager.InputAllowed && Time.time >= nextIdle)
        {
            nextIdle = Time.time + Random.Range(idleInterval.x, idleInterval.y);
            if (player != null && Vector2.Distance(player.position, transform.position) <= idleHearRange)
                Say(Lines.GuardIdle);
        }
    }

    private void OnStateChanged(GuardAI.State from, GuardAI.State to)
    {
        switch (to)
        {
            case GuardAI.State.Suspicious:
            case GuardAI.State.Investigate:
                if (from != GuardAI.State.Chase && Random.value < suspiciousChance) Say(Lines.GuardSuspicious);
                break;
            case GuardAI.State.Chase:
                Say(Lines.GuardSpotted, force: true);
                break;
            case GuardAI.State.Search:
                if (from == GuardAI.State.Chase) Say(Lines.GuardLost, force: true);
                break;
            case GuardAI.State.Return:
                if (Random.value < giveUpChance && Say(Lines.GuardGiveUp))
                    ZeroComms.Maybe(Lines.ZeroGuardGaveUp, 0.3f);
                break;
        }
    }

    private void OnCaught()
    {
        // Yakalayan muhafız (son anda kovalayan) övünür.
        if (Time.time - lastChaseTime < 0.6f) Say(Lines.GuardCaught, force: true);
    }

    private void OnAlarm(Vector2 position)
    {
        if (guard.CurrentState == GuardAI.State.Chase) return;
        if (Vector2.Distance(position, transform.position) <= 14f && Random.value < 0.6f) Say(Lines.GuardAlarm);
    }

    private bool Say(string[] lines, bool force = false)
    {
        if (!force && Time.time - lastSpoke < minGap) return false;
        lastSpoke = Time.time;
        SpeechBubble.Show(transform, Lines.Pick(lines));
        AudioManager.PlayAt(SfxId.KeyPress, transform.position, 0.5f, 0.55f);
        return true;
    }
}
