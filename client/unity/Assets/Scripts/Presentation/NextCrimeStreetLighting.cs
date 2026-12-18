using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Presentation
{
    /// <summary>
    /// Mobile-friendly pooled street lighting: only the closest fixtures to the player
    /// are rendered, and they switch on automatically after sunset.
    /// </summary>
    public sealed class NextCrimeStreetLighting : MonoBehaviour
    {
        private const int PoolSize=14;
        private static readonly int[] StreetCentres={-120,-60,0,60,120};
        private readonly Vector3[] fixtures=new Vector3[140];
        private readonly Light[] pool=new Light[PoolSize];
        private Transform player;
        private float refresh;
        private bool wasNight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(FindObjectOfType<NextCrimeStreetLighting>()!=null)return;
            var root=new GameObject("NextCrime | Adaptive Street Lighting");
            DontDestroyOnLoad(root);
            root.AddComponent<NextCrimeStreetLighting>();
        }

        private void Awake()
        {
            BuildFixturePositions();
            for(int i=0;i<pool.Length;i++)
            {
                var lamp=new GameObject("NC pooled street lamp "+i);
                lamp.transform.SetParent(transform,false);
                var light=lamp.AddComponent<Light>();
                light.type=LightType.Point;
                light.color=new Color(1f,.72f,.43f);
                light.intensity=.85f;
                light.range=15f;
                light.shadows=LightShadows.None;
                light.renderMode=LightRenderMode.Auto;
                light.enabled=false;
                pool[i]=light;
            }
            SceneManager.sceneLoaded+=OnSceneLoaded;
        }

        private void OnDestroy(){SceneManager.sceneLoaded-=OnSceneLoaded;}
        private void OnSceneLoaded(Scene scene,LoadSceneMode mode){player=null;refresh=0;}

        private void BuildFixturePositions()
        {
            int index=0;
            foreach(int centre in StreetCentres)
            {
                for(int position=-108;position<=108;position+=36)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        fixtures[index++]=new Vector3(position+6.05f,8.08f,centre+side*7.7f);
                        fixtures[index++]=new Vector3(centre+side*7.7f+1.05f,8.08f,position+5f);
                    }
                }
            }
        }

        private void Update()
        {
            refresh+=Time.unscaledDeltaTime;
            if(refresh<.65f)return;
            refresh=0f;
            if(player==null)
            {
                var found=GameObject.FindGameObjectWithTag("Player");
                if(found!=null)player=found.transform;
            }
            Vector3 origin=player!=null?player.position:Vector3.zero;
            Light sun=RenderSettings.sun;
            if(sun==null)
            {
                foreach(var candidate in FindObjectsOfType<Light>())
                    if(candidate.type==LightType.Directional){sun=candidate;break;}
            }
            bool night=sun!=null&&sun.intensity<.24f;
            if(night==wasNight&&player==null)return;
            wasNight=night;
            if(!night)
            {
                foreach(var lamp in pool)lamp.enabled=false;
                return;
            }

            var selected=new bool[fixtures.Length];
            for(int slot=0;slot<pool.Length;slot++)
            {
                int best=-1;float bestDistance=float.MaxValue;
                for(int i=0;i<fixtures.Length;i++)
                {
                    if(selected[i])continue;
                    float distance=(fixtures[i]-origin).sqrMagnitude;
                    if(distance<bestDistance){bestDistance=distance;best=i;}
                }
                if(best<0)break;
                selected[best]=true;
                pool[slot].transform.position=fixtures[best];
                pool[slot].enabled=true;
            }
        }
    }
}