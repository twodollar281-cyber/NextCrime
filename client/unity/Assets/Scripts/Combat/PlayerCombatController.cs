using System.Collections;
using UnityEngine;
using NextCrime;
using NextCrime.Audio;

namespace NextCrime.Combat
{
    /// <summary>Prototype hitscan combat with ammo, reload, recoil and simple damage interface.</summary>
    public sealed class PlayerCombatController : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float damage=24f, range=140f, fireRate=8f, reloadSeconds=1.45f;
        [SerializeField] private int magazineSize=24, reserveAmmo=120;
        private int ammo;private float nextShot;private bool reloading;private int weaponIndex;
        [SerializeField] private float aimFieldOfView=43f, normalFieldOfView=68f;
        private readonly string[] weaponNames={"PISTOL","SMG","RIFLE"};
        public int Ammo=>ammo;public int Reserve=>reserveAmmo;public string CurrentWeapon=>weaponNames[weaponIndex];
        private void Awake(){ammo=magazineSize;if(aimCamera==null)aimCamera=Camera.main;}
        private void Update()
        {
            var hud=FindObjectOfType<AndroidGameHUD>();if(hud!=null)hud.SetCombatStatus(CurrentWeapon+"  •  "+ammo+" / "+reserveAmmo);
            if(aimCamera==null)aimCamera=Camera.main;
            if(aimCamera!=null)aimCamera.fieldOfView=Mathf.Lerp(aimCamera.fieldOfView,AndroidMobileInput.AimHeld?aimFieldOfView:normalFieldOfView,Time.deltaTime*10f);
            if(AndroidMobileInput.ConsumeReload()||Input.GetKeyDown(KeyCode.R))StartCoroutine(Reload());
            if(AndroidMobileInput.ConsumeWeaponChange()) CycleWeapon();
            if((AndroidMobileInput.FireHeld||Input.GetButton("Fire1"))&&!reloading&&Time.time>=nextShot)Fire();
        }
        private void CycleWeapon()
        {
            weaponIndex=(weaponIndex+1)%weaponNames.Length;
            if(weaponIndex==0){damage=34f;fireRate=3.2f;range=95f;magazineSize=15;}
            else if(weaponIndex==1){damage=13f;fireRate=10f;range=75f;magazineSize=32;}
            else {damage=24f;fireRate=7f;range=160f;magazineSize=28;}
            ammo=Mathf.Min(ammo,magazineSize);
        }
        private void Fire()
        {
            nextShot=Time.time+1f/Mathf.Max(1f,fireRate);
            if(ammo<=0){if(reserveAmmo>0)StartCoroutine(Reload());return;}
            ammo--;
            if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.PlayGunshot(muzzle!=null?muzzle.position:transform.position);
            Vector3 origin=aimCamera.transform.position;
            Vector3 direction=aimCamera.transform.forward;
            if(NextCrime.World.NextCrimeWantedDirector.Instance!=null)
                NextCrime.World.NextCrimeWantedDirector.Instance.ReportCrime(.55f,origin);
            var hits=Physics.RaycastAll(origin,direction,range,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform))continue;
                var receiver=hit.collider.GetComponentInParent<IDamageable>();
                if(receiver!=null)receiver.TakeDamage(damage,gameObject);
                break;
            }
            if(muzzle!=null)
            {
                var flash=GameObject.CreatePrimitive(PrimitiveType.Sphere);flash.name="Muzzle flash";
                flash.transform.position=muzzle.position;flash.transform.localScale=Vector3.one*.09f;
                var col=flash.GetComponent<Collider>();if(col!=null)Destroy(col);
                Destroy(flash,.045f);
            }
        }
        private IEnumerator Reload()
        {
            if(reloading||ammo==magazineSize||reserveAmmo<=0)yield break;
            reloading=true;
            if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.PlayReload(transform.position);
            yield return new WaitForSeconds(reloadSeconds);
            int needed=magazineSize-ammo;int loaded=Mathf.Min(needed,reserveAmmo);
            ammo+=loaded;reserveAmmo-=loaded;reloading=false;
        }
    }
    public interface IDamageable { void TakeDamage(float amount,GameObject source); }
    public sealed class SimpleHealth : MonoBehaviour,IDamageable
    {
        [SerializeField] private float maxHealth=100f;private float health;private bool defeated;
        public float Current=>health;
        private void Awake(){health=maxHealth;}
        public void ResetHealth(){health=maxHealth;defeated=false;}
        public void TakeDamage(float amount,GameObject source)
        {
            if(source!=null&&source.CompareTag("Player")&&!CompareTag("Player")&&
                NextCrime.World.NextCrimeWantedDirector.Instance!=null)
                NextCrime.World.NextCrimeWantedDirector.Instance.ReportCrime(.85f,transform.position);
            health=Mathf.Max(0,health-Mathf.Max(0,amount));
            if(health<=0&&!defeated){defeated=true;gameObject.SendMessage("OnDefeated",source,SendMessageOptions.DontRequireReceiver);}
        }
    }
}