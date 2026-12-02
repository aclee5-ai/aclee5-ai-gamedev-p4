using UnityEngine;


public class ClawTarget : MonoBehaviour
{
    [Tooltip("Higher = the claw prefers this target. Give the player a bonus (e.g. 3) so the claw actually hunts them.")]
    public float priorityBonus = 0f;
}