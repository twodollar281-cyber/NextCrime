using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NextCrime.Multiplayer;
using NextCrime.Audio;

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
        private GameObject multiplayerPanel;
        private InputField authUrlField, hostField, portField, playerNameField, passwordField;
        private Text multiplayerStatus;
        private static Sprite buttonSprite;

        private void Awake()
        {
            if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.PlayMenuMusic();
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
            if(buttonSprite==null)buttonSprite=CreateButtonSprite();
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
            MakePanel(root.transform,"Blue edge light",new Vector2(.145f,.50f),new Vector2(0,0),new Vector2(5,690),new Color(.12f,.62f,.96f,.95f));
            MakeLabel(root.transform,"N E X T C R I M E",new Vector2(.16f,.755f),Vector2.zero,new Vector2(860,38),16,new Color(.38f,.72f,.94f),TextAnchor.MiddleLeft);
            MakeLabel(root.transform,"NEXTCRIME",new Vector2(.16f,.69f),new Vector2(0,0),new Vector2(900,120),82,Color.white,TextAnchor.MiddleLeft);
            MakeLabel(root.transform,"ONE CITY. A MILLION STORIES.",new Vector2(.165f,.625f),Vector2.zero,new Vector2(850,55),23,new Color(.48f,.76f,.96f),TextAnchor.MiddleLeft);
            MakePanel(root.transform,"City briefing panel",new Vector2(.77f,.49f),Vector2.zero,new Vector2(520,590),new Color(.018f,.055f,.085f,.78f));
            MakePanel(root.transform,"Briefing accent",new Vector2(.77f,.49f),new Vector2(-247f,0),new Vector2(3,470),new Color(.10f,.56f,.88f,.9f));
            MakeLabel(root.transform,"CITY INTELLIGENCE  /  001",new Vector2(.655f,.69f),Vector2.zero,new Vector2(440,38),15,new Color(.38f,.72f,.94f),TextAnchor.MiddleLeft);
            MakeLabel(root.transform,"THE CITY NEVER\nFORGETS.",new Vector2(.655f,.60f),Vector2.zero,new Vector2(470,120),36,Color.white,TextAnchor.MiddleLeft);
            MakeLabel(root.transform,"TWO PROTAGONISTS  /  ONE CONNECTED WORLD\n30 STORY CHAPTERS  /  CHECKPOINTS & SIDE JOBS\nORIGINAL VEHICLES  /  OPEN-WORLD DISTRICT",new Vector2(.655f,.43f),Vector2.zero,new Vector2(470,145),16,new Color(.68f,.78f,.86f),TextAnchor.UpperLeft);
            MakeLabel(root.transform,"BUILD  0.1  •  STORY MODE PREVIEW",new Vector2(.655f,.235f),Vector2.zero,new Vector2(470,36),13,new Color(.35f,.58f,.72f),TextAnchor.MiddleLeft);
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

        private void MakePanel(Transform parent,string title,Vector2 anchor,Vector2 position,Vector2 size,Color color)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;
            var image=go.GetComponent<Image>();image.sprite=buttonSprite;image.type=Image.Type.Sliced;image.color=color;
        }

        private static Sprite CreateButtonSprite()
        {
            const int size=64;const float radius=10f;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.name="NextCrime Menu Rounded Panel";texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float cx=x<radius?radius:x>=size-radius?size-radius-1:x;
                float cy=y<radius?radius:y>=size-radius?size-radius-1:y;
                bool corner=(x<radius||x>=size-radius)&&(y<radius||y>=size-radius);
                float alpha=!corner||Vector2.Distance(new Vector2(x,y),new Vector2(cx,cy))<=radius?1f:0f;
                texture.SetPixel(x,y,new Color(1f,1f,1f,alpha));
            }
            texture.Apply();
            return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));
        }

        private void MakeButton(Transform parent,string title,Vector2 anchor,Vector2 position,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=anchor;rt.anchoredPosition=position;rt.sizeDelta=size;
            var image=go.GetComponent<Image>();image.sprite=buttonSprite;image.type=Image.Type.Sliced;image.color=color;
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
            var director=StoryCampaignDirector.Instance;
            if(director==null)
            {
                var campaign=new GameObject("NextCrime Story Campaign Director");
                director=campaign.AddComponent<StoryCampaignDirector>();
            }
            if(director==null)
            {
                if(status!=null)status.text="STORY MODE COULD NOT START. PLEASE RESTART THE GAME.";
                return;
            }

            StoryModeSession.Begin();
            group.alpha=0;group.blocksRaycasts=false;Time.timeScale=1f;
            director.SetHudVisible(true);
            director.StartStoryPresentation();
        }

        private void ShowMultiplayerStatus()
        {
            if(multiplayerPanel==null)BuildMultiplayerPanel();
            multiplayerPanel.SetActive(true);
            status.text="ONLINE SESSION SETUP";
        }

        private void BuildMultiplayerPanel()
        {
            multiplayerPanel=new GameObject("MULTIPLAYER CONNECTION PANEL",typeof(RectTransform),typeof(Image));
            multiplayerPanel.transform.SetParent(panel.transform,false);
            var rect=multiplayerPanel.GetComponent<RectTransform>();
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(0,0);
            rect.sizeDelta=new Vector2(760,760);
            multiplayerPanel.GetComponent<Image>().color=new Color(.012f,.035f,.058f,.985f);
            MakeLabel(multiplayerPanel.transform,"ONLINE MULTIPLAYER",new Vector2(.5f,.91f),Vector2.zero,new Vector2(650,60),34,Color.white,TextAnchor.MiddleCenter);
            MakeLabel(multiplayerPanel.transform,"AUTH API BASE URL  (HTTPS)",new Vector2(.5f,.81f),Vector2.zero,new Vector2(580,28),14,new Color(.48f,.75f,.92f),TextAnchor.MiddleLeft);
            authUrlField=MakeInputField(multiplayerPanel.transform,new Vector2(.5f,.755f),new Vector2(590,52),
                PlayerPrefs.GetString("NextCrime.Multiplayer.AuthUrl","https://your-domain.example"));
            MakeLabel(multiplayerPanel.transform,"UDP SERVER HOST",new Vector2(.5f,.67f),Vector2.zero,new Vector2(580,28),14,new Color(.48f,.75f,.92f),TextAnchor.MiddleLeft);
            hostField=MakeInputField(multiplayerPanel.transform,new Vector2(.5f,.615f),new Vector2(590,52),
                PlayerPrefs.GetString("NextCrime.Multiplayer.Host","your-domain.example"));
            MakeLabel(multiplayerPanel.transform,"UDP PORT",new Vector2(.5f,.53f),Vector2.zero,new Vector2(270,28),14,new Color(.48f,.75f,.92f),TextAnchor.MiddleLeft);
            portField=MakeInputField(multiplayerPanel.transform,new Vector2(.5f,.475f),new Vector2(270,52),
                PlayerPrefs.GetString("NextCrime.Multiplayer.Port","9000"));
            MakeLabel(multiplayerPanel.transform,"PLAYER NAME",new Vector2(.5f,.39f),Vector2.zero,new Vector2(580,28),14,new Color(.48f,.75f,.92f),TextAnchor.MiddleLeft);
            playerNameField=MakeInputField(multiplayerPanel.transform,new Vector2(.5f,.335f),new Vector2(590,52),
                PlayerPrefs.GetString("NextCrime.Multiplayer.GuestName","Guest"));
            MakeLabel(multiplayerPanel.transform,"PASSWORD  (10+ CHARACTERS)",new Vector2(.5f,.25f),Vector2.zero,new Vector2(580,28),14,new Color(.48f,.75f,.92f),TextAnchor.MiddleLeft);
            passwordField=MakeInputField(multiplayerPanel.transform,new Vector2(.5f,.205f),new Vector2(590,52),"",true);
            multiplayerStatus=MakeLabel(multiplayerPanel.transform,"SERVER NOT CONNECTED",new Vector2(.5f,.135f),Vector2.zero,new Vector2(620,42),15,new Color(.8f,.86f,.92f),TextAnchor.MiddleCenter);
            MakeButton(multiplayerPanel.transform,"LOGIN",new Vector2(.5f,.07f),new Vector2(-190,0),new Vector2(190,54),new Color(.08f,.40f,.66f),()=>StartMultiplayer(false));
            MakeButton(multiplayerPanel.transform,"REGISTER",new Vector2(.5f,.07f),new Vector2(0,0),new Vector2(190,54),new Color(.08f,.28f,.40f),()=>StartMultiplayer(true));
            MakeButton(multiplayerPanel.transform,"DISCONNECT",new Vector2(.5f,.07f),new Vector2(190,0),new Vector2(190,54),new Color(.34f,.13f,.14f),DisconnectMultiplayer);
            MakeButton(multiplayerPanel.transform,"BACK",new Vector2(.5f,.025f),Vector2.zero,new Vector2(180,42),new Color(.08f,.15f,.22f),()=>multiplayerPanel.SetActive(false));
        }

        private InputField MakeInputField(Transform parent,Vector2 anchor,Vector2 size,string value,bool password=false)
        {
            var go=new GameObject("Connection input",typeof(RectTransform),typeof(Image),typeof(InputField));
            go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=Vector2.zero;rect.sizeDelta=size;
            go.GetComponent<Image>().color=new Color(.035f,.085f,.13f,1f);
            var textGo=new GameObject("Text",typeof(RectTransform),typeof(Text));textGo.transform.SetParent(go.transform,false);
            var textRect=textGo.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=new Vector2(14,5);textRect.offsetMax=new Vector2(-14,-5);
            var textComponent=textGo.GetComponent<Text>();textComponent.font=Resources.GetBuiltinResource<Font>("Arial.ttf");textComponent.fontSize=18;textComponent.color=Color.white;textComponent.alignment=TextAnchor.MiddleLeft;
            var placeholderGo=new GameObject("Placeholder",typeof(RectTransform),typeof(Text));placeholderGo.transform.SetParent(go.transform,false);
            var placeholderRect=placeholderGo.GetComponent<RectTransform>();placeholderRect.anchorMin=Vector2.zero;placeholderRect.anchorMax=Vector2.one;placeholderRect.offsetMin=new Vector2(14,5);placeholderRect.offsetMax=new Vector2(-14,-5);
            var placeholder=placeholderGo.GetComponent<Text>();placeholder.font=textComponent.font;placeholder.fontSize=18;placeholder.color=new Color(.45f,.55f,.64f);placeholder.text="Enter value";placeholder.alignment=TextAnchor.MiddleLeft;
            var field=go.GetComponent<InputField>();field.textComponent=textComponent;field.placeholder=placeholder;field.text=value;field.lineType=InputField.LineType.SingleLine;field.contentType=password?InputField.ContentType.Password:InputField.ContentType.Standard;
            return field;
        }

        private void StartMultiplayer(bool createAccount)
        {
            if(authUrlField==null||hostField==null||portField==null||playerNameField==null||passwordField==null)return;
            if(!int.TryParse(portField.text,out int port)||port<1||port>65535)
            {
                multiplayerStatus.text="INVALID UDP PORT";
                return;
            }
            if(passwordField.text.Length<10)
            {
                multiplayerStatus.text="PASSWORD MUST BE AT LEAST 10 CHARACTERS";
                return;
            }
            PlayerPrefs.SetString("NextCrime.Multiplayer.AuthUrl",authUrlField.text.Trim());
            PlayerPrefs.SetString("NextCrime.Multiplayer.Host",hostField.text.Trim());
            PlayerPrefs.SetString("NextCrime.Multiplayer.Port",port.ToString());
            PlayerPrefs.Save();
            var client=NextCrimeMultiplayerClient.Instance;
            if(client==null)client=new GameObject("NextCrime Multiplayer Client").AddComponent<NextCrimeMultiplayerClient>();
            client.StatusChanged-=OnMultiplayerStatusChanged;
            client.StatusChanged+=OnMultiplayerStatusChanged;
            client.Configure(authUrlField.text,hostField.text,port,playerNameField.text,passwordField.text);
            passwordField.text=string.Empty;
            client.Connect(createAccount);
            multiplayerStatus.text=client.Status;
        }

        private void DisconnectMultiplayer()
        {
            if(NextCrimeMultiplayerClient.Instance!=null)NextCrimeMultiplayerClient.Instance.Disconnect();
        }

        private void OnMultiplayerStatusChanged(string value)
        {
            if(multiplayerStatus!=null)multiplayerStatus.text=value;
        }
        private void ShowGarageStatus(){status.text="GARAGE ACCESS: visit Leyla's garage during Story Mode.";}
        private void ShowSettingsStatus(){status.text="MOBILE CONTROLS AND GRAPHICS SETTINGS ARE AVAILABLE IN THE IN-GAME PAUSE MENU.";}
        private void ExitGame(){Application.Quit();}
        private void OnDestroy(){if(Instance==this)Instance=null;}
    }
}