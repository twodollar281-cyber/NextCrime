using UnityEngine;
using NextCrime.Combat;

namespace NextCrime.Story
{
    /// <summary>Switches between the two campaign leads and applies their individual visual identity.</summary>
    public sealed class StoryProtagonistSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject rafiPrefab;
        [SerializeField] private GameObject kamranPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private KeyCode switchKey=KeyCode.Tab;
        private GameObject activeCharacter;
        private GameObject fallbackTemplate;
        private PrototypeFollowCamera followCamera;
        private int activeIndex;
        private const string SaveKey="NextCrime.Story.Protagonist";
        public string ActiveProtagonistId=>activeIndex==0?"RAFI":"KAMRAN";
        public GameObject ActiveCharacter=>activeCharacter;

        private void Start()
        {
            int savedIndex=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey,0),0,1);
            activeIndex=0;
            var existing=GameObject.FindGameObjectWithTag("Player");
            if(existing!=null)
            {
                fallbackTemplate=Instantiate(existing);
                fallbackTemplate.name="NextCrime hidden protagonist template";
                fallbackTemplate.tag="Untagged";
                fallbackTemplate.SetActive(false);
                activeCharacter=existing;
            }
            followCamera=FindObjectOfType<PrototypeFollowCamera>();
            if(savedIndex==1)SelectProtagonist("KAMRAN");
            else ApplyLeadIdentity();
        }

        private void Update()
        {
            if(Input.GetKeyDown(switchKey))SwitchProtagonist();
        }

        public void SwitchProtagonist()
        {
            SelectProtagonist(activeIndex==0?"KAMRAN":"RAFI");
        }

        public void SelectProtagonist(string protagonistId)
        {
            int next=string.Equals(protagonistId,"KAMRAN",System.StringComparison.OrdinalIgnoreCase)?1:0;
            if(next==activeIndex&&activeCharacter!=null){ApplyLeadIdentity();return;}
            activeIndex=next;
            PlayerPrefs.SetInt(SaveKey,activeIndex);PlayerPrefs.Save();
            Vector3 position=activeCharacter!=null?activeCharacter.transform.position:(spawnPoint!=null?spawnPoint.position:Vector3.zero);
            Quaternion rotation=activeCharacter!=null?activeCharacter.transform.rotation:(spawnPoint!=null?spawnPoint.rotation:Quaternion.identity);
            GameObject prefab=activeIndex==0?rafiPrefab:kamranPrefab;
            if(prefab==null)
                prefab=Resources.Load<GameObject>(activeIndex==0?"Characters/nextcrime-rafi":"Characters/nextcrime-kamran");
            if(prefab==null)prefab=fallbackTemplate;
            if(prefab!=null)
            {
                var old=activeCharacter;
                activeCharacter=Instantiate(prefab,position,rotation);
                activeCharacter.name=ActiveProtagonistId+" | PLAYER";
                activeCharacter.tag="Player";
                activeCharacter.SetActive(true);
                EnsureCharacterComponents(activeCharacter);
                if(old!=null)Destroy(old);
                if(followCamera!=null)followCamera.SetTarget(activeCharacter.transform);
            }
            ApplyLeadIdentity();
        }

        private void EnsureCharacterComponents(GameObject character)
        {
            var controller=character.GetComponent<CharacterController>();
            if(controller==null)controller=character.AddComponent<CharacterController>();
            controller.height=1.9f;
            controller.radius=.38f;
            controller.center=new Vector3(0f,.95f,0f);
            if(character.GetComponent<PrototypeThirdPersonController>()==null)
                character.AddComponent<PrototypeThirdPersonController>();
            if(character.GetComponent<PlayerCombatController>()==null)
                character.AddComponent<PlayerCombatController>();
            if(character.GetComponent<SimpleHealth>()==null)
                character.AddComponent<SimpleHealth>();
            var visual=character.GetComponent<StoryProtagonistVisual>();
            if(visual==null)visual=character.AddComponent<StoryProtagonistVisual>();
            visual.Build();
        }

        private void ApplyLeadIdentity()
        {
            if(activeCharacter==null)return;
            activeCharacter.name=ActiveProtagonistId+" | PLAYER";
            var renderers=activeCharacter.GetComponentsInChildren<Renderer>();
            bool importedCharacter=activeCharacter.GetComponentInChildren<SkinnedMeshRenderer>()!=null;
            if(!importedCharacter)
            {
                var block=new MaterialPropertyBlock();
                Color tint=activeIndex==0?new Color(.55f,.78f,1f):new Color(1f,.72f,.48f);
                foreach(var renderer in renderers)
                {
                    if(!renderer.gameObject.name.Contains("Jacket")&&!renderer.gameObject.name.Contains("Shirt")&&!renderer.gameObject.name.Contains("Torso")&&!renderer.gameObject.name.Contains("Lapel")&&!renderer.gameObject.name.Contains("Sleeve"))continue;
                    renderer.GetPropertyBlock(block);
                    block.SetColor("_Color",tint);
                    block.SetColor("_BaseColor",tint);
                    renderer.SetPropertyBlock(block);
                }
            }
            var hud=FindObjectOfType<AndroidGameHUD>();
            if(hud!=null)hud.SetMissionStatus("PLAYING AS  /  "+(activeIndex==0?"RAFI KARIM":"KAMRAN ALIYEV"));
        }
    }
}