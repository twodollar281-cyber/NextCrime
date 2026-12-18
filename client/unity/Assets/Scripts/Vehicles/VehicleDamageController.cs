using UnityEngine;
using System.Collections;
using NextCrime.Combat;

namespace NextCrime.Vehicles
{
    /// <summary>
    /// Cumulative, impact-energy based vehicle damage. Speed alone never causes an explosion:
    /// the vehicle must suffer repeated/severe impacts and reach critical structural condition.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleDamageController : MonoBehaviour, IDamageable
    {
        [Header("Durability")]
        [SerializeField] private float maximumHealth = 1000f;
        [SerializeField] private float minimumImpactSpeed = 5.5f;
        [SerializeField] private float damagePerImpactSpeed = 2.2f;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private float criticalHealthFraction = .12f;
        [Header("Explosion rules")]
        [SerializeField, Range(0f,1f)] private float criticalImpactExplosionChance = .12f;
        [SerializeField] private float criticalImpactSpeed = 19f;
        [SerializeField] private float extremeImpactSpeed = 29f;
        [SerializeField, Range(0f,1f)] private float extremeImpactExplosionChance = .30f;
        [SerializeField] private float explosionRadius = 8f;
        [SerializeField] private float explosionForce = 950f;
        [Header("Visual damage")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private ParticleSystem smokeEffect;
        [SerializeField] private ParticleSystem fireEffect;
        [SerializeField] private ParticleSystem explosionEffect;

        private Rigidbody body;
        private AndroidGameHUD hud;
        private ArcadeVehicleDriveController drive;
        private float health;
        private bool wrecked;
        private bool exploded;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public void TakeDamage(float amount,GameObject source){ApplyDamage(amount);}
        public float Health => health;
        public float Health01 => maximumHealth <= 0f ? 0f : Mathf.Clamp01(health / maximumHealth);
        public bool IsWrecked => wrecked;
        public bool HasExploded => exploded;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            hud = FindObjectOfType<AndroidGameHUD>();
            drive = GetComponent<ArcadeVehicleDriveController>();
            health = maximumHealth;
            block = new MaterialPropertyBlock();
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = GetComponentsInChildren<Renderer>();
            CreateEffectsIfMissing();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (exploded || collision == null || collision.contactCount == 0) return;
            float impactSpeed = collision.relativeVelocity.magnitude;
            if (wrecked)
            {
                // A wreck can still ignite after another sufficiently violent impact.
                TryExplodeFromImpact(impactSpeed);
                return;
            }
            if (impactSpeed < minimumImpactSpeed) return;

            // Estimate impact severity from speed above the safe threshold and the vehicle's mass.
            float massFactor = Mathf.Clamp(body.mass / 1350f, .22f, 1.65f);
            float severity = impactSpeed - minimumImpactSpeed;
            float impactDamage = severity * severity * damagePerImpactSpeed * massFactor * damageMultiplier;
            // Glancing impacts are less destructive than head-on impacts.
            Vector3 contactNormal = collision.GetContact(0).normal;
            float headOnFactor = Mathf.Lerp(.48f, 1f, Mathf.Abs(Vector3.Dot(body.velocity.normalized, -contactNormal)));
            ApplyDamage(impactDamage * headOnFactor);

            if (health <= 0f) health = 0f;
            TryExplodeFromImpact(impactSpeed);
        }

        public void ApplyDamage(float amount)
        {
            if (wrecked || amount <= 0f) return;
            health = Mathf.Max(0f, health - amount);
            if (hud == null) hud = FindObjectOfType<AndroidGameHUD>();
            if (hud != null) hud.SetVehicleCondition(Health01);
            UpdateDamagePresentation();
            if (health <= 0f) BecomeWreck();
        }

        private void UpdateDamagePresentation()
        {
            float damage = 1f - Health01;
            Color tint = Color.Lerp(Color.white, new Color(.34f,.30f,.27f), damage * .72f);
            if (bodyRenderers != null)
            {
                foreach (var renderer in bodyRenderers)
                {
                    if (renderer == null) continue;
                    renderer.GetPropertyBlock(block);
                    var material = renderer.sharedMaterial;
                    if (material != null && material.HasProperty(BaseColor)) block.SetColor(BaseColor, tint);
                    else if (material != null && material.HasProperty(ColorId)) block.SetColor(ColorId, tint);
                    renderer.SetPropertyBlock(block);
                }
            }
            if (Health01 < .68f) Play(smokeEffect);
            if (Health01 < .28f) Play(fireEffect);
        }

        private void TryExplodeFromImpact(float impactSpeed)
        {
            if (exploded) return;
            float critical = maximumHealth * criticalHealthFraction;
            if (health > critical) return;

            float chance = 0f;
            if (impactSpeed >= extremeImpactSpeed) chance = extremeImpactExplosionChance;
            else if (impactSpeed >= criticalImpactSpeed) chance = criticalImpactExplosionChance;
            if (chance > 0f && Random.value < chance) Explode();
        }

        private void BecomeWreck()
        {
            if (wrecked) return;
            wrecked = true;
            if (drive != null) drive.enabled = false;
            body.drag = 1.8f;
            body.angularDrag = 4.5f;
            Play(smokeEffect);
            Play(fireEffect);
        }

        private void Explode()
        {
            if (exploded) return;
            exploded = true;
            wrecked = true;
            if (drive != null) drive.enabled = false;
            Play(explosionEffect);
            if (explosionEffect == null) SpawnExplosionBurst();
            Vector3 center = transform.position + Vector3.up * .8f;
            Collider[] nearby = Physics.OverlapSphere(center, explosionRadius);
            foreach (var hit in nearby)
            {
                if (hit == null || hit.attachedRigidbody == body) continue;
                if (hit.attachedRigidbody != null)
                    hit.attachedRigidbody.AddExplosionForce(explosionForce, center, explosionRadius, 1.2f, ForceMode.Impulse);
            }
            body.AddExplosionForce(explosionForce * .35f, center, explosionRadius, .5f, ForceMode.Impulse);
            StartCoroutine(AfterExplosion());
        }

        private IEnumerator AfterExplosion()
        {
            yield return new WaitForSeconds(1.2f);
            if (fireEffect != null) Play(fireEffect);
            if (smokeEffect != null) Play(smokeEffect);
            // Keep the burnt vehicle as a persistent wreck; never delete it immediately.
        }

        private void CreateEffectsIfMissing()
        {
            if (smokeEffect == null) smokeEffect = CreateEffect("Vehicle Smoke", new Color(.18f,.17f,.16f), 2.2f, 1.7f, 30);
            if (fireEffect == null) fireEffect = CreateEffect("Vehicle Fire", new Color(1f,.34f,.06f), 1.3f, .85f, 48);
            if (explosionEffect == null) explosionEffect = CreateEffect("Vehicle Explosion", new Color(1f,.62f,.12f), 3.5f, .55f, 0);
        }

        private ParticleSystem CreateEffect(string effectName, Color color, float size, float lifetime, int rate)
        {
            var go = new GameObject(effectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * .8f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = rate > 0; main.startLifetime = lifetime; main.startSpeed = size;
            main.startSize = size * .28f; main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 24f; shape.radius = .45f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            go.SetActive(false);
            return ps;
        }

        private void SpawnExplosionBurst()
        {
            var burst = CreateEffect("Explosion Burst", new Color(1f,.55f,.08f), 5f, 1.1f, 0);
            var emission = burst.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
            burst.transform.SetParent(null, true);
            burst.Play();
            Destroy(burst.gameObject, 3f);
        }

        private static void Play(ParticleSystem effect)
        {
            if (effect == null) return;
            if (!effect.gameObject.activeSelf) effect.gameObject.SetActive(true);
            if (!effect.isPlaying) effect.Play(true);
        }
    }
}
