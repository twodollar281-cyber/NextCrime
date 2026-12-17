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
            yield return new WaitForSeconds(.35f);
            gameCamera=Camera.main;
            if(gameCamera==null){Finish();yield break;}
            player=GameObject.FindGameObjectWithTag("Player")?.transform;
            follow=gameCamera.GetComponent<PrototypeFollowCamera>();
            if(follow!=null)follow.enabled=false;
            Vector3 focus=player!=null?player.position:Vector3.zero;
            Vector3 end=focus+new Vector3(0,3.2f,-7f);
            Vector3 start=focus+new Vector3(-46f,31f,-58f);
            Quaternion startRot=Quaternion.LookRotation(focus+Vector3.up*2f-start);
            gameCamera.transform.SetPositionAndRotation(start,startRot);
            BuildTitle();
            float elapsed=0;
            while(elapsed<duration&&!finished)
            {
                elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/duration);
                float cinematic=Mathf.SmoothStep(0,1,t);
                Vector3 orbit=start+(end-start)*cinematic;
                orbit+=new Vector3(Mathf.Sin(t*Mathf.PI*1.25f)*8f,Mathf.Sin(t*Mathf.PI)*5f,0);
                Vector3 look=focus+Vector3.up*Mathf.Lerp(5f,1.5f,t);
                gameCamera.transform.position=orbit;
                gameCamera.transform.rotation=Quaternion.Slerp(startRot,Quaternion.LookRotation(look-orbit),cinematic);
                if(t>.43f){float reveal=Mathf.Clamp01((t-.43f)/.22f);title.color=new Color(1,1,1,reveal);tagline.color=new Color(.63f,.82f,1,reveal);}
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
            Destroy(this);
        }
    }
}