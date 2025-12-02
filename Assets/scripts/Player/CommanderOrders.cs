using UnityEngine;

public class CommanderOrders : MonoBehaviour
{
    public SquadController squad;        // player's squad
    public LayerMask groundMask;         // for right-click raycast

    private enum Order
    {
        Follow,
        Hold,
        Move
    }

    private Order currentOrder = Order.Follow;
    private Vector3 holdPosition;
    private Transform moveTarget;
    private Camera mainCam;
    private bool warnedNoSquad;
    private bool triedAutoAssignSquad;

    private void Awake()
    {
        mainCam = Camera.main;
        EnsureSquadReference();
    }

    private void Update()
    {
        if (!HasSquad()) return;

        RefreshCamera();

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            Debug.Log("CommanderOrders: Follow (1) pressed.");
            SetFollow();
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            Debug.Log("CommanderOrders: Hold (2) pressed.");
            SetHold();
        }

        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            Debug.Log("CommanderOrders: Charge (3) pressed.");
            squad.IssueCharge();
        }

        if (Input.GetMouseButtonDown(1))
        {
            Debug.Log("CommanderOrders: Move (RMB) pressed.");
            HandleMoveClick();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            Debug.Log("CommanderOrders: Charge (C) pressed.");
            squad.IssueCharge();
        }
    }

    private bool HasSquad()
    {
        if (squad == null)
        {
            EnsureSquadReference();
        }

        if (squad != null) return true;

        if (!warnedNoSquad)
        {
            Debug.LogWarning($"{nameof(CommanderOrders)}: No squad assigned.");
            warnedNoSquad = true;
        }

        return false;
    }

    private void RefreshCamera()
    {
        if (mainCam != null) return;

        mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogWarning($"{nameof(CommanderOrders)}: No main camera found.");
        }
    }

    private void CancelChargeIfNeeded()
    {
        if (squad != null && squad.isCharging)
        {
            Debug.Log("CommanderOrders: Cancel charge for new order.");
            squad.EndCharge();
        }
    }

    private void SetFollow()
    {
        CancelChargeIfNeeded();

        currentOrder = Order.Follow;
        squad.useFormation = true;
        squad.followTarget = transform;

        Debug.Log("CommanderOrders: Set to FOLLOW commander.");
    }

    private void SetHold()
    {
        CancelChargeIfNeeded();

        currentOrder = Order.Hold;
        holdPosition = transform.position;

        Transform target = EnsureMoveTarget();
        if (target != null)
        {
            target.position = holdPosition;
            squad.followTarget = target;
        }
        else
        {
            squad.followTarget = null;
        }

        squad.useFormation = true;

        Debug.Log($"CommanderOrders: Set to HOLD at {holdPosition}.");
    }

    private void HandleMoveClick()
    {
        if (mainCam == null)
        {
            RefreshCamera();
            if (mainCam == null) return;
        }

        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f, groundMask))
            return;

        Transform target = EnsureMoveTarget();
        if (target == null) return;

        CancelChargeIfNeeded();

        currentOrder = Order.Move;
        target.position = hit.point;

        squad.followTarget = target;
        squad.useFormation = true;

        Debug.Log($"CommanderOrders: MOVE order to {hit.point}.");
    }

    private Transform EnsureMoveTarget()
    {
        if (moveTarget != null) return moveTarget;

        GameObject temp = new GameObject("TempMoveTarget (Commander)");
        moveTarget = temp.transform;
        return moveTarget;
    }

    private void EnsureSquadReference()
    {
        if (squad != null || triedAutoAssignSquad)
            return;

        triedAutoAssignSquad = true;

        squad = GetComponent<SquadController>();
        if (squad == null)
            squad = GetComponentInChildren<SquadController>();
        if (squad == null)
            squad = FindObjectOfType<SquadController>();

        if (squad != null)
        {
            Debug.Log("CommanderOrders: Auto-assigned SquadController.");
        }
        else
        {
            Debug.LogWarning("CommanderOrders: Could not find SquadController in scene.");
        }
    }
}
