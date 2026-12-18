using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace NextCrime.Presentation
{
    /// <summary>Original cinematic cold-open: aerial city reveal, street-level sweep, title reveal and fade to gameplay.</summary>
    public sealed class NextCrimeOpeningSequence : MonoBehaviour
    {
        [SerializeField] private float duration=13f;
        private Camera gameCamera;private PrototypeFollowCamera follow;
        private Transform player;private Canvas canvas;private CanvasGroup group;private Text title,tagline,skip;
        private bool finished;
        private void Start(){StartCoroutine(Play());}
        private IEnumerator Play()
        {
            yield return new WaitForSecondsRealtime(.35f);
            gameCamera=Camera.main;
            if(gameCamera==null){Finish();yield break;}
            player=GameObject.FindGameObjectWithTag("Player")?.transform;
            follow=gameCamera.GetComponent<PrototypeFollowCamera>();
            if(follow!=null)follow.enabled=false;
            Vector3 focus=player!=null?player.position:Vector3.zero;
            Vector3[] shotStarts={focus+new Vector3(-58f,42f,-74f),focus+new Vector3(-34f,12f,-32f),focus+new Vector3(5f,4.5f,-15f)};
            Vector3[] shotEnds={focus+new Vector3(38f,28f,-52f),focus+new Vector3(26f,10f,-24f),focus+new Vector3(-1.5f,3.2f,-7f)};
            BuildTitle();
            float elapsed=0;
            while(elapsed<duration&&!finished)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/duration);
                int shot=t<.36f?0:(t<.69f?1:2);
                float local=shot==0?t/.36f:(shot==1?(t-.36f)/.33f:(t-.69f)/.31f);
                float cinematic=Mathf.SmoothStep(0,1,Mathf.Clamp01(local));
                Vector3 orbit=Vector3.Lerp(shotStarts[shot],shotEnds[shot],cinematic);
                orbit+=new Vector3(Mathf.Sin(local*Mathf.PI)*4f,Mathf.Sin(local*Mathf.PI)*2f,0);
                Vector3 look=focus+Vector3.up*(shot==0?7f:(shot==1?4f:1.6f));
                gameCamera.transform.position=orbit;
                gameCamera.transform.rotation=Quaternion.LookRotation(look-orbit);
                if(t>.55f){float reveal=Mathf.Clamp01((t-.55f)/.18f);title.color=new Color(1,1,1,reveal);tagline.color=new Color(.63f,.82f,1,reveal);}
                if(t>.82f)group.alpha=Mathf.Clamp01((1-t)/.18f);
                yield return null;
            }
            Finish();
        }
        private void BuildTitle()
        {
            var root=new GameObject("NEXTCRIME opening cinematic UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=500;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            group=root.GetComponent<CanvasGroup>();group.alpha=1;
            title=MakeText(root.transform,"NEXTCRIME",new Vector2(.5f,.53f),new Vector2(0,0),new Vector2(900,150),82,FontStyle.Bold,Color.clear,TextAnchor.MiddleCenter);
            tagline=MakeText(root.transform,"ONE CITY. A MILLION STORIES.",new Vector2(.5f,.43f),new Vector2(0,0),new Vector2(900,64),25,FontStyle.Normal,new Color(.63f,.82f,1,0),TextAnchor.MiddleCenter);
            skip=MakeText(root.transform,"TAP TO SKIP  ›",new Vector2(.91f,.08f),Vector2.zero,new Vector2(230,55),18,FontStyle.Bold,Color.white,TextAnchor.MiddleCenter);
            var button=skip.gameObject.AddComponent<Button>();button.onClick.AddListener(Finish);
        }
        private Text MakeText(Transform parent,string value,Vector2 anchor,Vector2 position,Vector2 size,int font,FontStyle style,Color color,TextAnchor align)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=anchor;rt.anchoredPosition=position;rt.sizeDelta=size;
            var text=go.GetComponent<Text>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");text.fontSize=font;text.fontStyle=style;text.color=color;text.alignment=align;text.raycastTarget=value.StartsWith("TAP");
            return text;
        }
        private void Update(){if(!finished&&Input.touchCount>0&&Input.GetTouch(0).phase==TouchPhase.Began)Finish();}
        private void Finish()
        {
            if(finished)return;finished=true;
            if(follow!=null)follow.enabled=true;
            if(player!=null&&follow!=null)follow.SetTarget(player);
            if(group!=null)Destroy(group.gameObject);
            NextCrime.Story.NextCrimeMainMenu.Ensure().Show();
            Destroy(this);
        }
    }
}