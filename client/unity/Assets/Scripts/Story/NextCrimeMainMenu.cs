using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace NextCrime.Story
{
    public static class StoryModeSession
    {
        public static bool Started { get; private set; }
        public static void Begin(){Started=true;}
    }

    /// <summary>Premium entry menu shown after the opening flyover; online mode is explicitly gated until servers are ready.</summary>
    public sealed class NextCrimeMainMenu : MonoBehaviour
    {
        public static NextCrimeMainMenu Instance { get; private set; }
        private CanvasGroup group;
        private Text status;
        private GameObject panel;

        private void Awake()
        {
            if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);Build();
        }

        public static NextCrimeMainMenu Ensure()
        {
            if(Instance!=null)return Instance;
            return new GameObject("NextCrime Main Menu").AddComponent<NextCrimeMainMenu>();
        }

        private void Build()
        {
            if(FindObjectOfType<EventSystem>()==null)
            {
                var events=new GameObject("NextCrime UI EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
                DontDestroyOnLoad(events);
            }
            var root=new GameObject("NEXTCRIME MAIN MENU UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));
            root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=650;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            group=root.GetComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;
            panel=root;
            var background=new GameObject("Dark cinematic veil",typeof(RectTransform),typeof(Image));
            background.transform.SetParent(root.transform,false);
            var bg=background.GetComponent<RectTransform>();bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.offsetMin=bg.offsetMax=Vector2.zero;
            background.GetComponent<Image>().color=new Color(.008f,.018f,.032f,.91f);
            MakeLabel(root.transform,"NEXTCRIME",new Vector2(.16f,.72f),new Vector2(0,0),new Vector2(900,120),78,Color.white,TextAnchor.MiddleLeft);
            MakeLabel(root.transform,"ONE CITY. A MILLION STORIES.",new Vector2(.165f,.665f),Vector2.zero,new Vector2(850,55),22,new Color(.36f,.75f,1f),TextAnchor.MiddleLeft);
            MakeButton(root.transform,"STORY MODE",new Vector2(.17f,.52f),new Vector2(0,0),new Vector2(440,72),new Color(.08f,.38f,.62f),StartStory);
            MakeButton(root.transform,"MULTIPLAYER",new Vector2(.17f,.425f),Vector2.zero,new Vector2(440,66),new Color(.08f,.15f,.22f),ShowMultiplayerStatus);
            MakeButton(root.transform,"GARAGE",new Vector2(.17f,.34f),Vector2.zero,new Vector2(440,62),new Color(.08f,.15f,.22f),ShowGarageStatus);
            MakeButton(root.transform,"SETTINGS",new Vector2(.17f,.255f),Vector2.zero,new Vector2(440,62),new Color(.08f,.15f,.22f),ShowSettingsStatus);
            MakeButton(root.transform,"EXIT",new Vector2(.17f,.17f),Vector2.zero,new Vector2(440,62),new Color(.16f,.08f,.09f),ExitGame);
            status=MakeLabel(root.transform,"",new Vector2(.17f,.09f),Vector2.zero,new Vector2(950,50),18,new Color(.72f,.82f,.9f),TextAnchor.MiddleLeft);
        }

        private Text MakeLabel(Transform parent,string value,Vector2 anchor,Vector2 position,Vector2 size,int font,Color color,TextAnchor align)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=anchor;rt.anchoredPosition=position;rt.sizeDelta=size;
            var text=go.GetComponent<Text>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");text.fontSize=font;text.fontStyle=FontStyle.Bold;text.color=color;text.alignment=align;text.horizontalOverflow=HorizontalWrapMode.Wrap;return text;
        }

        private void MakeButton(Transform parent,string title,Vector2 anchor,Vector2 position,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=anchor;rt.anchoredPosition=position;rt.sizeDelta=size;
            var image=go.GetComponent<Image>();image.color=color;
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var label=MakeLabel(go.transform,title, new Vector2(.5f,.5f),Vector2.zero,size,22,Color.white,TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
        }

        public void Show()
        {
            if(group==null)return;
            group.alpha=1;group.blocksRaycasts=true;Time.timeScale=0f;
            if(status!=null)status.text="Choose a mode to enter the city.";
            if(StoryCampaignDirector.Instance!=null)StoryCampaignDirector.Instance.SetHudVisible(false);
        }

        private void StartStory()
        {
            StoryModeSession.Begin();
            group.alpha=0;group.blocksRaycasts=false;Time.timeScale=1f;
            if(StoryCampaignDirector.Instance!=null)
            {
                StoryCampaignDirector.Instance.SetHudVisible(true);
                StoryCampaignDirector.Instance.StartStoryPresentation();
            }
        }

        private void ShowMultiplayerStatus(){status.text="MULTIPLAYER IS SEPARATE — ONLINE SERVERS AND AUTHENTICATION ARE NOT READY YET.";}
        private void ShowGarageStatus(){status.text="GARAGE ACCESS: visit Leyla's garage during Story Mode.";}
        private void ShowSettingsStatus(){status.text="MOBILE SETTINGS ARE AVAILABLE FROM THE IN-GAME PHONE.";}
        private void ExitGame(){Application.Quit();}
        private void OnDestroy(){if(Instance==this)Instance=null;}
    }
}