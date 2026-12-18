using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NextCrime.Story
{
    [Serializable]
    public sealed class DialogueLine
    {
        public string speaker;
        [TextArea(2,5)] public string text;
        public bool isPlayerLine;
    }

    [Serializable]
    public sealed class DialogueChoice
    {
        public string label;
        public int nextLineIndex;
        public bool completesConversation;
    }

    /// <summary>Subtitle-first dialogue runner; voice clips can be attached per line later.</summary>
    public sealed class StoryDialogueController : MonoBehaviour
    {
        public static StoryDialogueController Instance { get; private set; }
        private Canvas canvas;
        private CanvasGroup group;
        private Text speakerText, bodyText, hintText;
        private Button continueButton;
        private DialogueLine[] activeLines;
        private int lineIndex;
        private Action completed;
        private bool showing;

        public bool IsShowing => showing;
        public event Action<DialogueLine> LinePresented;
        public event Action DialogueFinished;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUi();
        }

        private void BuildUi()
        {
            var root = new GameObject("NextCrime Dialogue UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            group = root.GetComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            var panel = new GameObject("Dialogue panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform,false);
            var pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(.08f,.035f); pr.anchorMax = new Vector2(.92f,.25f); pr.offsetMin=pr.offsetMax=Vector2.zero;
            panel.GetComponent<Image>().color = new Color(.015f,.025f,.04f,.94f);
            speakerText = Label(panel.transform,"SPEAKER",26,new Vector2(28,-18),new Vector2(600,42),new Color(.35f,.78f,1));
            bodyText = Label(panel.transform,"Dialogue line",23,new Vector2(28,-65),new Vector2(1500,100),Color.white);
            hintText = Label(panel.transform,"TAP TO CONTINUE",16,new Vector2(1300,-158),new Vector2(280,32),new Color(.65f,.75f,.82f));
            var buttonObject = new GameObject("Continue",typeof(RectTransform),typeof(Image),typeof(Button));
            buttonObject.transform.SetParent(panel.transform,false);
            var br=buttonObject.GetComponent<RectTransform>();br.anchorMin=new Vector2(.78f,.02f);br.anchorMax=new Vector2(.98f,.28f);br.offsetMin=br.offsetMax=Vector2.zero;
            buttonObject.GetComponent<Image>().color=new Color(.08f,.28f,.42f,.96f);
            continueButton=buttonObject.GetComponent<Button>();
            continueButton.onClick.AddListener(Advance);
            var buttonLabel=Label(buttonObject.transform,"CONTINUE",17,Vector2.zero,new Vector2(220,45),Color.white);
            buttonLabel.rectTransform.anchorMin=Vector2.zero;buttonLabel.rectTransform.anchorMax=Vector2.one;buttonLabel.rectTransform.offsetMin=buttonLabel.rectTransform.offsetMax=Vector2.zero;buttonLabel.alignment=TextAnchor.MiddleCenter;
        }

        private Text Label(Transform parent,string value,int size,Vector2 pos,Vector2 dimensions,Color color)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=new Vector2(0,1);rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=pos;rt.sizeDelta=dimensions;
            var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=size;t.fontStyle=FontStyle.Bold;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }

        public void Play(DialogueLine[] lines, Action onComplete = null)
        {
            if(lines==null||lines.Length==0){onComplete?.Invoke();return;}
            activeLines=lines;lineIndex=0;completed=onComplete;showing=true;Time.timeScale=0f;group.alpha=1;group.blocksRaycasts=true;Present();
        }

        private void Present()
        {
            if(activeLines==null||lineIndex>=activeLines.Length){Finish();return;}
            var line=activeLines[lineIndex];
            speakerText.text=line.speaker;
            bodyText.text=line.text;
            hintText.text=line.isPlayerLine?"PLAYER RESPONSE":"TAP TO CONTINUE";
            LinePresented?.Invoke(line);
        }

        public void Advance()
        {
            if(!showing)return;
            lineIndex++;
            if(lineIndex>=activeLines.Length)Finish();else Present();
        }

        private void Update()
        {
            if(showing&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)))Advance();
            if(showing&&Input.touchCount>0&&Input.GetTouch(0).phase==TouchPhase.Began)Advance();
        }

        private void Finish()
        {
            showing=false;group.alpha=0;group.blocksRaycasts=false;Time.timeScale=1f;
            var callback=completed;completed=null;callback?.Invoke();DialogueFinished?.Invoke();
        }

        private void OnDestroy(){if(Instance==this)Instance=null;}
    }

    public sealed class StoryNpcDialogue : MonoBehaviour
    {
        [SerializeField] private string characterName="Unknown";
        [SerializeField] private float interactionDistance=2.6f;
        [SerializeField] private KeyCode interactKey=KeyCode.F;
        [SerializeField] private DialogueLine[] conversation;
        private Transform player;
        private bool consumed;

        private void Update()
        {
            if(player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)player=p.transform;}
            if(player==null||consumed||StoryDialogueController.Instance==null)return;
            if(Vector3.Distance(player.position,transform.position)>interactionDistance)return;
            if(Input.GetKeyDown(interactKey)||AndroidMobileInput.ConsumeInteract())
            {
                consumed=true;
                StoryDialogueController.Instance.Play(conversation,()=>consumed=false);
            }
        }

        public void Configure(string name,DialogueLine[] lines){characterName=name;conversation=lines;}
        private void OnDrawGizmosSelected(){Gizmos.color=Color.cyan;Gizmos.DrawWireSphere(transform.position,interactionDistance);}
    }

    public static class StoryDialogueBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(StoryDialogueController.Instance!=null)return;
            new GameObject("NextCrime Dialogue Controller").AddComponent<StoryDialogueController>();
        }
    }
}