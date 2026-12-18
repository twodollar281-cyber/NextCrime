using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Two playable leads. Assign the two original character prefabs in the inspector.</summary>
    public sealed class StoryProtagonistSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject rafiPrefab;
        [SerializeField] private GameObject kamranPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private KeyCode switchKey=KeyCode.Tab;
        private GameObject activeCharacter;
        private int activeIndex;
        private const string SaveKey="NextCrime.Story.Protagonist";
        public string ActiveProtagonistId=>activeIndex==0?"RAFI":"KAMRAN";
        public GameObject ActiveCharacter=>activeCharacter;

        private void Start()
        {
            activeIndex=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey,0),0,1);
            SpawnActive();
        }
        private void Update()
        {
            if(Input.GetKeyDown(switchKey))SwitchProtagonist();
        }
        public void SwitchProtagonist()
        {
            activeIndex=1-activeIndex;
            PlayerPrefs.SetInt(SaveKey,activeIndex);PlayerPrefs.Save();
            Vector3 position=activeCharacter!=null?activeCharacter.transform.position:(spawnPoint!=null?spawnPoint.position:Vector3.zero);
            Quaternion rotation=activeCharacter!=null?activeCharacter.transform.rotation:Quaternion.identity;
            if(activeCharacter!=null)Destroy(activeCharacter);
            SpawnActive(position,rotation);
        }
        private void SpawnActive(Vector3? position=null,Quaternion? rotation=null)
        {
            GameObject prefab=activeIndex==0?rafiPrefab:kamranPrefab;
            if(prefab==null)return;
            Vector3 p=position??(spawnPoint!=null?spawnPoint.position:Vector3.zero);
            Quaternion r=rotation??(spawnPoint!=null?spawnPoint.rotation:Quaternion.identity);
            activeCharacter=Instantiate(prefab,p,r);
            activeCharacter.tag="Player";
        }
    }
}