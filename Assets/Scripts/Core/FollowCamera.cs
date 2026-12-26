using UnityEngine;

/// <summary>Smoothly follows the hero from behind. Does nothing while Target is null (menus drive the camera).</summary>
public class FollowCamera : MonoBehaviour
{
    public Transform Target;
    public Vector3 Offset = new Vector3(0f, 4.6f, -7.2f);
    public float Smooth = 6f;

    static float shake;

    public static void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    void LateUpdate()
    {
        if (Target == null)
        {
            return;
        }

        Vector3 desired = Target.position + Offset;
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-Smooth * Time.deltaTime));

        if (shake > 0f)
        {
            transform.position += Random.insideUnitSphere * shake * 0.25f;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.5f);
        }

        transform.LookAt(Target.position + Vector3.up * 1.2f);
    }
}
