using UnityEngine;

/// <summary>
/// Handles simple grid-based formations for a squad.
/// For 8 troops with columns = 4 => 2 rows x 4 columns.
/// </summary>
public class FormationController : MonoBehaviour
{
    [Header("Grid Settings")]
    [Tooltip("How many columns in the formation grid.")]
    public int columns = 4;         // 4 columns -> 2 rows when 8 troops

    [Tooltip("Side-to-side spacing between soldiers.")]
    public float columnSpacing = 1.2f;

    [Tooltip("Front-to-back spacing between rows.")]
    public float rowSpacing = 1.2f;

    [Header("Offset from Follow Target")]
    [Tooltip("Offset from the followTarget position (e.g. put formation slightly in front).")]
    public Vector3 formationOffset = new Vector3(0f, 0f, 2f);

    /// <summary>
    /// Returns the world position of a slot in the formation for the given index.
    /// Index 0..N-1 maps into a grid (row, col).
    /// </summary>
    /// <param name="anchor">Usually the squad's followTarget (commander).</param>
    /// <param name="index">Slot index for this TroopUnit (formationIndex).</param>
    public Vector3 GetSlotWorldPosition(Transform anchor, int index)
    {
        if (anchor == null)
        {
            // Fallback to our own transform if no anchor is set
            anchor = transform;
        }

        if (columns < 1)
            columns = 1;

        // Compute row/column from index
        int row = index / columns;       // 0,1,2...
        int col = index % columns;       // 0..columns-1

        // Center columns around 0 on X
        float halfCols = (columns - 1) * 0.5f;

        // Local position in formation space (Z negative = further back from anchor)
        Vector3 localPos = new Vector3(
            (col - halfCols) * columnSpacing,  // spread left/right
            0f,
            -row * rowSpacing                  // rows behind each other
        );

        // Base formation anchor position (can be offset in front of commander)
        Vector3 basePos = anchor.position + anchor.rotation * formationOffset;

        // Rotate the local slot by anchor's rotation (so line faces same way as commander)
        Vector3 worldOffset = anchor.rotation * localPos;

        return basePos + worldOffset;
    }

    /// <summary>
    /// Helper for editor/debug, how many slots in a full rectangle of rows x columns.
    /// You can ignore this if you want.
    /// </summary>
    public int GetMaxSlots(int memberCount)
    {
        if (columns < 1) columns = 1;
        int rows = Mathf.CeilToInt(memberCount / (float)columns);
        return rows * columns;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Draw formation slots in editor when followTarget exists
        SquadController squad = GetComponent<SquadController>();
        if (squad == null || squad.followTarget == null) return;

        Gizmos.color = Color.yellow;

        int count = squad.members != null ? squad.members.Count : 0;
        for (int i = 0; i < count; i++)
        {
            Vector3 slotPos = GetSlotWorldPosition(squad.followTarget, i);
            Gizmos.DrawWireSphere(slotPos + Vector3.up * 0.1f, 0.15f);
        }
    }
#endif
}
