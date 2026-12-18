using System.Collections;
using UnityEngine;

namespace NextCrime.Vehicles
{
    /// <summary>Vehicle interaction with keyboard and Android HUD support.</summary>
    public sealed class VehicleEnterExitController : MonoBehaviour
    {
        [Header("Vehicle points")]
        [SerializeField] private Transform driverDoorHinge;
        [SerializeField] private Transform driverSeat;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform seatedCameraPoint;
        [Header("Interaction")]
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private float interactionRange = 3.0f;
        [SerializeField] private float doorOpenAngle = 62f;
        [SerializeField] private float doorSpeed = 240f;
        [SerializeField] private float seatMoveDuration = 0.65f;
        [SerializeField] private Animator playerAnimator;
        [SerializeField] private string enterTrigger = "EnterVehicle";
        [SerializeField] private string exitTrigger = "ExitVehicle";

        private Transform player;
        private CharacterController characterController;
        private PrototypeThirdPersonController playerMovement;
        private PrototypeFollowCamera followCamera;
        private NextCrime.Combat.PlayerCombatController combatController;
        private bool occupied,busy;
        public bool IsOccupied => occupied;
        public bool HasSeatSetup => driverSeat != null && exitPoint != null;
        private Quaternion doorClosedRotation;
        private Camera playerCamera;
        private Transform cameraOriginalParent;
        private Vector3 cameraOriginalLocalPosition;
        private Quaternion cameraOriginalLocalRotation;
        private AndroidGameHUD hud;
        private VehicleNpcDriverSeat npcDriverSeat;
        private ArcadeVehicleDriveController vehicleDrive;

        public void Configure(Transform hinge,Transform seat,Transform exit,Transform cameraPoint)
        {
            driverDoorHinge=hinge;driverSeat=seat;exitPoint=exit;seatedCameraPoint=cameraPoint;
            if(driverDoorHinge!=null)doorClosedRotation=driverDoorHinge.localRotation;
        }

        private void Awake()
        {
            if (driverDoorHinge != null) doorClosedRotation = driverDoorHinge.localRotation;
            hud=FindObjectOfType<AndroidGameHUD>();
            npcDriverSeat=GetComponent<VehicleNpcDriverSeat>();
            vehicleDrive=GetComponent<ArcadeVehicleDriveController>();
        }

        private void Update()
        {
            if (busy) return;
            if (!occupied)
            {
                if (player == null) FindNearbyPlayer();
                if (player != null && Vector3.Distance(player.position, transform.position) <= interactionRange &&
                    (Input.GetKeyDown(interactKey) || AndroidMobileInput.ConsumeInteract()))
                    StartCoroutine(EnterVehicle());
            }
            else if (Input.GetKeyDown(interactKey) || AndroidMobileInput.ConsumeInteract())
                StartCoroutine(ExitVehicle());
        }

        private void FindNearbyPlayer()
        {
            var candidate = GameObject.FindGameObjectWithTag("Player");
            if (candidate == null) return;
            if (Vector3.Distance(candidate.transform.position, transform.position) > interactionRange) return;
            player = candidate.transform;
            characterController = candidate.GetComponent<CharacterController>();
            playerMovement = candidate.GetComponent<PrototypeThirdPersonController>();
            followCamera = FindObjectOfType<PrototypeFollowCamera>();
            combatController = candidate.GetComponent<NextCrime.Combat.PlayerCombatController>();
            playerAnimator = playerAnimator != null ? playerAnimator : candidate.GetComponentInChildren<Animator>();
            playerCamera = Camera.main;
        }

        private IEnumerator EnterVehicle()
        {
            if (driverSeat == null || player == null) yield break;
            busy = true;
            if(hud==null)hud=FindObjectOfType<AndroidGameHUD>();
            if(npcDriverSeat==null)npcDriverSeat=GetComponent<VehicleNpcDriverSeat>();
            if(vehicleDrive==null)vehicleDrive=GetComponent<ArcadeVehicleDriveController>();
            if (playerAnimator != null && !string.IsNullOrEmpty(enterTrigger)) playerAnimator.SetTrigger(enterTrigger);
            yield return RotateDoor(doorClosedRotation * Quaternion.Euler(0f, -doorOpenAngle, 0f));
            bool commandeeredNpcVehicle=npcDriverSeat!=null&&npcDriverSeat.IsNpcDriving;
            if(commandeeredNpcVehicle)yield return npcDriverSeat.VacateForPlayer();
            if(commandeeredNpcVehicle&&NextCrime.World.NextCrimeWantedDirector.Instance!=null)
                NextCrime.World.NextCrimeWantedDirector.Instance.ReportCrime(1.35f,transform.position);
            if (playerMovement != null) playerMovement.enabled = false;
            if (characterController != null) characterController.enabled = false;
            if (followCamera != null) followCamera.enabled = false;
            if (combatController != null) combatController.enabled = false;
            Vector3 startPosition = player.position;Quaternion startRotation = player.rotation;float elapsed = 0f;
            while (elapsed < seatMoveDuration)
            {
                elapsed += Time.deltaTime;float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seatMoveDuration));
                player.position = Vector3.Lerp(startPosition, driverSeat.position, t);
                player.rotation = Quaternion.Slerp(startRotation, driverSeat.rotation, t);yield return null;
            }
            player.SetPositionAndRotation(driverSeat.position, driverSeat.rotation);
            player.SetParent(driverSeat,false);player.localPosition=Vector3.zero;player.localRotation=Quaternion.identity;
            if (playerCamera != null && seatedCameraPoint != null)
            {
                cameraOriginalParent = playerCamera.transform.parent;
                cameraOriginalLocalPosition = playerCamera.transform.localPosition;
                cameraOriginalLocalRotation = playerCamera.transform.localRotation;
                playerCamera.transform.SetParent(seatedCameraPoint, false);
            }
            yield return RotateDoor(doorClosedRotation);
            if(vehicleDrive!=null)vehicleDrive.enabled=true;
            occupied = true;busy = false;
            if(hud!=null)hud.SwitchVehicleMode(true);
        }

        private IEnumerator ExitVehicle()
        {
            if (exitPoint == null || player == null) yield break;
            busy = true;
            yield return RotateDoor(doorClosedRotation * Quaternion.Euler(0f, -doorOpenAngle, 0f));
            if (playerCamera != null)
            {
                playerCamera.transform.SetParent(cameraOriginalParent, false);
                playerCamera.transform.localPosition = cameraOriginalLocalPosition;
                playerCamera.transform.localRotation = cameraOriginalLocalRotation;
            }
            player.SetParent(null,true);
            Vector3 startPosition = player.position;Quaternion startRotation = player.rotation;float elapsed = 0f;
            while (elapsed < seatMoveDuration)
            {
                elapsed += Time.deltaTime;float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seatMoveDuration));
                player.position = Vector3.Lerp(startPosition, exitPoint.position, t);
                player.rotation = Quaternion.Slerp(startRotation, exitPoint.rotation, t);yield return null;
            }
            player.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);
            if (characterController != null) characterController.enabled = true;
            if (playerMovement != null) playerMovement.enabled = true;
            if (followCamera != null)
            {
                followCamera.SetTarget(player);
                followCamera.enabled = true;
            }
            if (combatController != null) combatController.enabled = true;
            if(vehicleDrive!=null)vehicleDrive.enabled=false;
            if (playerAnimator != null && !string.IsNullOrEmpty(exitTrigger)) playerAnimator.SetTrigger(exitTrigger);
            yield return RotateDoor(doorClosedRotation);
            occupied = false;busy = false;
            if(hud!=null)hud.SwitchVehicleMode(false);
        }

        private IEnumerator RotateDoor(Quaternion target)
        {
            if (driverDoorHinge == null) yield break;
            Quaternion from = driverDoorHinge.localRotation;
            float duration = Quaternion.Angle(from, target) / Mathf.Max(1f, doorSpeed);float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                driverDoorHinge.localRotation = Quaternion.Slerp(from, target, Mathf.Clamp01(elapsed / duration));yield return null;
            }
            driverDoorHinge.localRotation = target;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;Gizmos.DrawWireSphere(transform.position, interactionRange);
            if (driverSeat != null) { Gizmos.color = Color.green; Gizmos.DrawSphere(driverSeat.position, .12f); }
            if (exitPoint != null) { Gizmos.color = Color.yellow; Gizmos.DrawSphere(exitPoint.position, .12f); }
        }
    }
}
