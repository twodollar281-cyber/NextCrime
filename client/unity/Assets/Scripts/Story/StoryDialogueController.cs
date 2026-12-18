using System;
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
        public AudioClip voiceClip;
        public bool isPlayerLine;
        public string[] choices;
        public int[] choiceNextLineIndices;
        public string choiceFlag;
    }

    [Serializable]
    public sealed class DialogueChoice
    {
        public string label;
        public int nextLineIndex;
        public bool completesConversation;
    }

    /// <summary>Subtitle-first branching dialogue with touch-safe response buttons and persistent choice flags.</summary>
    public sealed class StoryDialogueController : MonoBehaviour
    {
        public static StoryDialogueController Instance { get; private set; }
        private CanvasGroup group;
        private Text speakerText, bodyText, hintText;
        private Button continueButton;
        private AudioSource voiceSource;
        private RectTransform choiceRoot;
        private readonly List<GameObject> choiceObjects = new List<GameObject>();
        private DialogueLine[] activeLines;
        private int lineIndex;
        private Action completed;
        private bool showing;
        private float previousTimeScale=1f;

        public bool IsShowing => showing;
        public event Action<DialogueLine> LinePresented;
        public event Action<int> ChoiceSelected;
        public event Action DialogueFinished;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            voiceSource=gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake=false;
            BuildUi();
        }

        private void BuildUi()
        {
            var root = new GameObject("NextCrime Dialogue UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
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
            pr.anchorMin = new Vector2(.055f,.025f);
            pr.anchorMax = new Vector2(.945f,.31f);
            pr.offsetMin=pr.offsetMax=Vector2.zero;
            panel.GetComponent<Image>().color = new Color(.012f,.022f,.038f,.96f);

            speakerText = Label(panel.transform,"SPEAKER",25,new Vector2(30,-16),new Vector2(700,42),new Color(.32f,.76f,1));
            bodyText = Label(panel.transform,"Dialogue line",23,new Vector2(30,-62),new Vector2(1500,110),Color.white);
            hintText = Label(panel.transform,"TAP TO CONTINUE",15,new Vector2(30,-170),new Vector2(520,30),new Color(.62f,.76f,.88f));

            var continueObject = new GameObject("Continue",typeof(RectTransform),typeof(Image),typeof(Button));
            continueObject.transform.SetParent(panel.transform,false);
            var cr=continueObject.GetComponent<RectTransform>();
            cr.anchorMin=new Vector2(.82f,.04f);cr.anchorMax=new Vector2(.98f,.25f);cr.offsetMin=cr.offsetMax=Vector2.zero;
            continueObject.GetComponent<Image>().color=new Color(.08f,.28f,.42f,.98f);
            continueButton=continueObject.GetComponent<Button>();
            continueButton.onClick.AddListener(Advance);
            var buttonLabel=Label(continueObject.transform,"CONTINUE",16,Vector2.zero,new Vector2(210,48),Color.white);
            buttonLabel.rectTransform.anchorMin=Vector2.zero;buttonLabel.rectTransform.anchorMax=Vector2.one;
            buttonLabel.rectTransform.offsetMin=buttonLabel.rectTransform.offsetMax=Vector2.zero;
            buttonLabel.alignment=TextAnchor.MiddleCenter;

            var choices=new GameObject("Dialogue choices",typeof(RectTransform));
            choices.transform.SetParent(panel.transform,false);
            choiceRoot=choices.GetComponent<RectTransform>();
            choiceRoot.anchorMin=new Vector2(.52f,.05f);choiceRoot.anchorMax=new Vector2(.98f,.62f);
            choiceRoot.offsetMin=choiceRoot.offsetMax=Vector2.zero;
        }

        private Text Label(Transform parent,string value,int size,Vector2 pos,Vector2 dimensions,Color color)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));
            go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();
            rt.anchorMin=new Vector2(0,1);rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);
            rt.anchoredPosition=pos;rt.sizeDelta=dimensions;
            var t=go.GetComponent<Text>();
            t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=size;
            t.fontStyle=FontStyle.Bold;t.color=color;t.alignment=TextAnchor.MiddleLeft;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;
            return t;
        }

        public void Play(DialogueLine[] lines, Action onComplete = null)
        {
            if(lines==null||lines.Length==0){onComplete?.Invoke();return;}
            activeLines=lines;lineIndex=0;completed=onComplete;showing=true;
            previousTimeScale=Time.timeScale;Time.timeScale=0f;
            group.alpha=1;group.blocksRaycasts=true;Present();
        }

        private void Present()
        {
            ClearChoices();
            if(activeLines==null||lineIndex<0||lineIndex>=activeLines.Length){Finish();return;}
            var line=activeLines[lineIndex];
            if(voiceSource!=null)
            {
                voiceSource.Stop();
                if(line.voiceClip!=null)
                {
                    if(NextCrimeDialogueSpeechService.Instance!=null)NextCrimeDialogueSpeechService.Instance.Stop();
                    voiceSource.PlayOneShot(line.voiceClip);
                }
                else if(NextCrimeDialogueSpeechService.Instance!=null)
                    NextCrimeDialogueSpeechService.Instance.Speak(line.text,line.isPlayerLine);
            }
            speakerText.text=line.speaker;
            bodyText.text=line.text;
            bool hasChoices=line.choices!=null&&line.choices.Length>0;
            continueButton.gameObject.SetActive(!hasChoices);
            hintText.text=hasChoices?"CHOOSE YOUR RESPONSE":(line.isPlayerLine?"PLAYER RESPONSE":"TAP CONTINUE");
            if(hasChoices)
            {
                for(int i=0;i<line.choices.Length;i++)
                {
                    int choiceIndex=i;
                    int next=(line.choiceNextLineIndices!=null&&i<line.choiceNextLineIndices.Length)?line.choiceNextLineIndices[i]:-1;
                    var go=new GameObject("Choice "+i,typeof(RectTransform),typeof(Image),typeof(Button));
                    go.transform.SetParent(choiceRoot,false);
                    var rt=go.GetComponent<RectTransform>();
                    rt.anchorMin=new Vector2(0,1);rt.anchorMax=new Vector2(1,1);rt.pivot=new Vector2(.5f,1);
                    rt.anchoredPosition=new Vector2(0,-i*58);rt.sizeDelta=new Vector2(0,50);
                    go.GetComponent<Image>().color=new Color(.07f,.22f,.34f,.98f);
                    var button=go.GetComponent<Button>();
                    button.onClick.AddListener(()=>SelectChoice(choiceIndex,next));
                    var label=Label(go.transform,line.choices[i],16,new Vector2(14,-3),new Vector2(560,44),Color.white);
                    label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
                    label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
                    choiceObjects.Add(go);
                }
            }
            LinePresented?.Invoke(line);
        }

        private void SelectChoice(int index,int nextLine)
        {
            if(!showing)return;
            var line=activeLines[lineIndex];
            if(!string.IsNullOrEmpty(line.choiceFlag))
            {
                PlayerPrefs.SetInt("NextCrime.Story.Choice."+line.choiceFlag,index);
                PlayerPrefs.Save();
            }
            ChoiceSelected?.Invoke(index);
            if(nextLine<0||nextLine>=activeLines.Length){Finish();return;}
            lineIndex=nextLine;Present();
        }

        public void Advance()
        {
            if(!showing)return;
            lineIndex++;
            if(lineIndex>=activeLines.Length)Finish();else Present();
        }

        private void ClearChoices()
        {
            for(int i=0;i<choiceObjects.Count;i++)if(choiceObjects[i]!=null)Destroy(choiceObjects[i]);
            choiceObjects.Clear();
        }

        private void Update()
        {
            if(showing&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)))Advance();
        }

        private void Finish()
        {
            showing=false;ClearChoices();
            if(voiceSource!=null)voiceSource.Stop();
            if(NextCrimeDialogueSpeechService.Instance!=null)NextCrimeDialogueSpeechService.Instance.Stop();
            group.alpha=0;group.blocksRaycasts=false;
            Time.timeScale=previousTimeScale;
            var callback=completed;completed=null;callback?.Invoke();
            DialogueFinished?.Invoke();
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
        private Action conversationCompleted;

        private void Update()
        {
            if(player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)player=p.transform;}
            if(player==null||consumed||StoryDialogueController.Instance==null)return;
            if(Vector3.Distance(player.position,transform.position)>interactionDistance)return;
            if(Input.GetKeyDown(interactKey)||AndroidMobileInput.ConsumeInteract())
            {
                consumed=true;
                StoryDialogueController.Instance.Play(conversation,()=>{consumed=false;conversationCompleted?.Invoke();});
            }
        }

        public void Configure(string name,DialogueLine[] lines,Action onComplete=null){characterName=name;conversation=lines;conversationCompleted=onComplete;}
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