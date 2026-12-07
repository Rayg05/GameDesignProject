using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CeilingAttackController : MonoBehaviour
{
    [SerializeField] Transform[] anchors;
    [SerializeField] GameObject tearPrefab;
    [SerializeField] Transform player;
    [SerializeField] int minPieces = 4;
    [SerializeField] int maxPieces = 5;
    [SerializeField] Vector2 delayBetweenDrops = new Vector2(0.1f, 0.35f);
    [SerializeField] float recoveryTime = 1f;
    [SerializeField] float maxDistanceFromPlayer = 8f;   // anchors farther than this (on x) won't be used
    [SerializeField] float enhancedAttackMult = 2f;

    public bool IsRunning { get; private set; }

    bool enhancedThisAttack;

    public void StartAttack(bool enhanced)
    {
        if (IsRunning) return;
        if (anchors == null || anchors.Length <= 0)
        {
            Debug.LogError("no anchors assigned");
            return;
        }
        if (tearPrefab == null)
        {
            Debug.LogError("no tear prefab assigned");
            return;
        }

        enhancedThisAttack = enhanced;
        StartCoroutine(RunAttack());
    }

    IEnumerator RunAttack()
    {
        IsRunning = true;

        int count = Random.Range(minPieces, maxPieces + 1);
        foreach (var anchor in PickAnchors(count))
        {
            GameObject tear = Instantiate(tearPrefab, anchor.position, Quaternion.Euler(0f, 0f, 180f));

            if (enhancedThisAttack)
            {
                tear.transform.localScale = tearPrefab.transform.localScale * enhancedAttackMult;

                Rigidbody2D rb = tear.GetComponent<Rigidbody2D>();
                if (rb != null)
                    rb.gravityScale = rb.gravityScale * enhancedAttackMult;
            }

            yield return new WaitForSeconds(Random.Range(delayBetweenDrops.x, delayBetweenDrops.y));
        }

        IsRunning = false;
    }

    List<Transform> PickAnchors(int count)
    {
        var candidates = new List<Transform>();
        foreach (Transform anchor in anchors)
        {
            float distanceToPlayer = Mathf.Abs(anchor.position.x - player.position.x);

            if (distanceToPlayer <= maxDistanceFromPlayer)
                candidates.Add(anchor);
        }

        var picks = new List<Transform>();
        while (picks.Count < count && candidates.Count > 0)
        {
            int randomIndex = Random.Range(0, candidates.Count);
            picks.Add(candidates[randomIndex]);
            candidates.RemoveAt(randomIndex);
        }

        return picks;
    }
}