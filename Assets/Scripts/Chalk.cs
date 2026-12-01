using System;
using UnityEngine;

public class Chalk : MonoBehaviour
{
    [SerializeField] private float existTime = 3f;
    private bool hitResolved;

    private void OnCollisionEnter(Collision collision)
    {
        if (hitResolved)
        {
            return;
        }

        if (collision.gameObject.TryGetComponent<HitStudent>(out HitStudent hitStudent))
        {
            hitResolved = true;
            hitStudent.OnHit();
            Destroy(gameObject);
            return;
        }

        // destroy after existTime
        Destroy(gameObject, existTime);
    }
}
