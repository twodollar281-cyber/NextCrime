using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using NextCrime.Story;
using NextCrime.Presentation;
using NextCrime.Audio;

namespace NextCrime
{
    /// <summary>
    /// Builds a responsive, landscape-first Android HUD at runtime.
    /// Add once to the gameplay scene; no hand-authored canvas is required.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class AndroidGameHUD : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField] private bool forceLandscape = true;
        [SerializeField] private bool showMiniMap = true;
        [SerializeField] private bool enableHaptics = true;
        [SerializeField] private Color accent = new Color(.12f,.62f,.96f,1f);
        [SerializeField] private Color panel = new Color(.035f,.065f,.10f,.78f);

        private Canvas canvas;
        private RectTransform root;
        private Text modeLabel;
        private Text mapLabel;
        private Text wantedLabel;
        private Text graphicsStatus;
        private Text missionLabel, playersLabel, vehicleSpeedLabel, combatLabel, vehicleConditionLabel;
        private Camera miniMapCamera;
        private RenderTexture miniMapTexture;
        private RectTransform missionWaypoint;
        private GameObject movementJoystick;
        private StoryObjectiveTrigger currentWaypointTarget;
        private StoryMissionTarget currentMissionTarget;
        private float waypointRefresh;
        private GameObject onFootGroup, vehicleGroup, pausePanel, settingsPanel, phonePanel, playersPanel, miniMapFrame, missionFrame;
        private readonly List<Selectable> hudButtons = new List<Selectable>();
        private bool inVehicle;
        private bool settingsOpen;
        private bool settingsReturnToPhone;
        private float lastTap;
        private float hudScale=1f;
        private static Sprite roundedSprite;
        private static Sprite circleSprite;
        private static Sprite ringSprite;
        private const float DoubleTapWindow=.28f;

        private void Awake()
        {
            float savedVolume=PlayerPrefs.GetFloat("NextCrime.Audio.Volume",1f);
            if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.SetMasterVolume(savedVolume);
            else AudioListener.volume=savedVolume;
            if(forceLandscape) Screen.orientation=ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            enableHaptics=PlayerPrefs.GetInt("NextCrime.Haptics",1)==1;
            roundedSprite=CreateRoundedSprite();
            circleSprite=CreateCircleSprite(false);
            ringSprite=CreateCircleSprite(true);
            Build();
        }

        private void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if(Input.GetKeyDown(KeyCode.JoystickButton7)) TogglePause();
            if(AndroidMobileInput.PausePressed) TogglePause();
            if(showMiniMap && mapLabel!=null) mapLabel.text=GetCompass()+"  •  CITY";
            UpdateMiniMap();
        }

        private void Build()
        {
            var existing=FindObjectOfType<EventSystem>();
            if(existing==null){var es=new GameObject("Android EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));DontDestroyOnLoad(es);}
            var go=new GameObject("NextCrime Android HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            go.transform.SetParent(transform,false);
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            root=MakeRect("HUD Root",canvas.transform);Stretch(root);ApplySafeArea();
            BuildTopBar();
            BuildMovement();
            BuildOnFootActions();
            BuildVehicleControls();
            BuildPauseAndSettings();
            SwitchVehicleMode(false);
        }

        private void OnDestroy(){Time.timeScale=1f;if(miniMapTexture!=null){miniMapTexture.Release();Destroy(miniMapTexture);}}

        private void BuildTopBar()
        {
            var top=Panel("Top status",root,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-58),new Vector2(650,82),panel);
            Label("NEXTCRIME",top,new Vector2(.5f,.67f),new Vector2(0,0),new Vector2(0,0),24,Color.white,TextAnchor.MiddleCenter);
            mapLabel=Label("N  •  CITY",top,new Vector2(.5f,.25f),new Vector2(0,0),new Vector2(0,0),14,new Color(.65f,.78f,.9f),TextAnchor.MiddleCenter);
            combatLabel=Label("PISTOL  •  24 / 120",root,new Vector2(0,1),new Vector2(230,-108),new Vector2(300,42),17,Color.white,TextAnchor.MiddleLeft);
            vehicleSpeedLabel=Label("0 KM/H",root,new Vector2(.5f,0),new Vector2(0,150),new Vector2(240,62),28,Color.white,TextAnchor.MiddleCenter);
            vehicleConditionLabel=Label("VEHICLE  100%",root,new Vector2(.5f,0),new Vector2(0,112),new Vector2(280,34),15,new Color(.55f,.9f,.68f),TextAnchor.MiddleCenter);
            vehicleSpeedLabel.gameObject.SetActive(false);
            missionFrame=Panel("Mission status",root,new Vector2(0,1),new Vector2(0,1),new Vector2(245,-160),new Vector2(390,54),panel).gameObject;
            missionLabel=Label("",missionFrame.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(360,44),15,Color.white,TextAnchor.MiddleLeft);
            missionFrame.SetActive(false);
            wantedLabel=Label("",root,new Vector2(1,1),new Vector2(-285,-126),new Vector2(300,38),17,new Color(1f,.72f,.55f),TextAnchor.MiddleRight);
            wantedLabel.gameObject.SetActive(false);
            if(showMiniMap) BuildMiniMap();
            var phone=MakeButton("PHONE",root,new Vector2(0,1),new Vector2(0,1),new Vector2(92,-70),new Vector2(150,72),panel,15);
            phone.onClick.AddListener(TogglePhone);
            var pause=MakeButton("Ⅱ",root,new Vector2(1,1),new Vector2(1,1),new Vector2(-72,-70),new Vector2(88,76),accent,26);
            pause.onClick.AddListener(TogglePause);
        }


        private void BuildMiniMap()
        {
            var frame=Panel("Mini map frame",root,new Vector2(1,1),new Vector2(1,1),new Vector2(-128,-190),new Vector2(184,148),new Color(.025f,.07f,.11f,.92f));
            miniMapFrame=frame.gameObject;
            var raw=MakeRect("Mini map view",frame);raw.anchorMin=new Vector2(.04f,.06f);raw.anchorMax=new Vector2(.96f,.94f);raw.offsetMin=raw.offsetMax=Vector2.zero;
            var image=raw.gameObject.AddComponent<RawImage>();
            miniMapTexture=new RenderTexture(256,256,16,RenderTextureFormat.ARGB32);miniMapTexture.name="NextCrime MiniMap";miniMapTexture.Create();image.texture=miniMapTexture;
            var cameraObject=new GameObject("NextCrime MiniMap Camera");cameraObject.transform.SetParent(transform,false);
            miniMapCamera=cameraObject.AddComponent<Camera>();miniMapCamera.targetTexture=miniMapTexture;
            miniMapCamera.orthographic=true;miniMapCamera.orthographicSize=42f;miniMapCamera.nearClipPlane=.1f;miniMapCamera.farClipPlane=180f;
            miniMapCamera.clearFlags=CameraClearFlags.SolidColor;miniMapCamera.backgroundColor=new Color(.035f,.09f,.13f,1f);
            miniMapCamera.depth=-20;miniMapCamera.cullingMask=~(1<<5);miniMapCamera.allowHDR=false;miniMapCamera.allowMSAA=false;
            var marker=Label("▲",frame,new Vector2(.5f,.5f),Vector2.zero,new Vector2(28,28),22,new Color(.2f,.8f,1f),TextAnchor.MiddleCenter);
            marker.raycastTarget=false;
            var waypoint=Label("◆",frame,new Vector2(.5f,.5f),Vector2.zero,new Vector2(24,24),20,new Color(1f,.68f,.22f),TextAnchor.MiddleCenter);
            waypoint.raycastTarget=false;
            missionWaypoint=waypoint.rectTransform;
            missionWaypoint.gameObject.SetActive(false);
        }
        private void UpdateMiniMap()
        {
            if(miniMapCamera==null)return;
            var player=GameObject.FindGameObjectWithTag("Player");
            if(player==null)return;
            Vector3 p=player.transform.position;
            miniMapCamera.transform.position=p+Vector3.up*75f;
            miniMapCamera.transform.rotation=Quaternion.Euler(90f,player.transform.eulerAngles.y,0f);
            UpdateMissionWaypoint(player.transform);
        }

        private void UpdateMissionWaypoint(Transform player)
        {
            if(missionWaypoint==null)return;
            if(!StoryModeSession.Started)
            {
                missionWaypoint.gameObject.SetActive(false);
                return;
            }
            bool triggerValid=currentWaypointTarget!=null&&currentWaypointTarget.IsActiveObjective;
            bool targetValid=currentMissionTarget!=null&&currentMissionTarget.IsActiveTarget;
            waypointRefresh-=Time.unscaledDeltaTime;
            if(waypointRefresh<=0f||(!triggerValid&&!targetValid))
            {
                waypointRefresh=.25f;
                currentWaypointTarget=null;
                currentMissionTarget=null;
                foreach(var candidate in FindObjectsOfType<StoryObjectiveTrigger>())
                    if(candidate.IsActiveObjective){currentWaypointTarget=candidate;break;}
                if(currentWaypointTarget==null)
                    foreach(var target in FindObjectsOfType<StoryMissionTarget>())
                        if(target.IsActiveTarget){currentMissionTarget=target;break;}
            }
            Vector3 targetPosition;
            if(currentWaypointTarget!=null&&currentWaypointTarget.IsActiveObjective)
                targetPosition=currentWaypointTarget.WorldPosition;
            else if(currentMissionTarget!=null&&currentMissionTarget.IsActiveTarget)
                targetPosition=currentMissionTarget.WorldPosition;
            else
            {
                missionWaypoint.gameObject.SetActive(false);
                return;
            }
            Vector3 delta=targetPosition-player.position;
            float x=Vector3.Dot(delta,player.right)/42f;
            float y=Vector3.Dot(delta,player.forward)/42f;
            missionWaypoint.anchoredPosition=new Vector2(Mathf.Clamp(x,-.88f,.88f)*82f,Mathf.Clamp(y,-.88f,.88f)*62f);
            missionWaypoint.gameObject.SetActive(true);
        }

        private void BuildMovement()
        {
            var stick=CirclePanel("Movement joystick | outer base",root,new Vector2(0,0),new Vector2(0,0),new Vector2(178,172),new Vector2(300,300),new Color(.012f,.035f,.058f,.68f));
            movementJoystick=stick.gameObject;
            CirclePanel("Movement joystick | outer halo",stick,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(284,284),new Color(.12f,.42f,.72f,.28f),true);
            CirclePanel("Movement joystick | precision ring",stick,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(266,266),new Color(.22f,.66f,1f,.50f),true);
            CirclePanel("Movement joystick | inner well",stick,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(236,236),new Color(.025f,.075f,.12f,.96f));
            var center=CirclePanel("Movement joystick | floating thumb",stick,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(118,118),new Color(.12f,.53f,.86f,.98f));
            CirclePanel("Movement joystick | thumb core",center,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(70,70),new Color(.32f,.76f,1f,.84f));
            var joy=stick.gameObject.AddComponent<AndroidJoystick>();
            joy.Initialize(stick,center);
            var joystickDrag=stick.gameObject.AddComponent<AndroidHudDraggable>();
            joystickDrag.Initialize(stick,"MOVE JOYSTICK");
            Label("MOVE",stick,new Vector2(.5f,0),new Vector2(0,14),Vector2.zero,13,new Color(.72f,.84f,.94f),TextAnchor.MiddleCenter);
            // Transparent right-side swipe area controls camera without blocking buttons.
            var look=MakeRect("Camera swipe area",root);
            look.anchorMin=new Vector2(.43f,.12f);look.anchorMax=new Vector2(.98f,.88f);
            look.offsetMin=Vector2.zero;look.offsetMax=Vector2.zero;
            var image=look.gameObject.AddComponent<Image>();image.color=new Color(1,1,1,.001f);image.raycastTarget=true;
            var swipe=look.gameObject.AddComponent<AndroidLookSwipe>();swipe.SetHUD(this);
        }

        private void BuildOnFootActions()
        {
            onFootGroup=new GameObject("On foot actions",typeof(RectTransform));onFootGroup.transform.SetParent(root,false);
            var rt=onFootGroup.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            HoldButton("SPRINT",onFootGroup.transform,new Vector2(0,0),new Vector2(0,0),new Vector2(440,120),new Vector2(160,90),new Color(.12f,.42f,.67f,.88f),()=>AndroidMobileInput.SprintHeld=true,()=>AndroidMobileInput.SprintHeld=false,14);
            ActionButton("JUMP",onFootGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-150,145),new Vector2(130,104),accent,()=>AndroidMobileInput.JumpPressed=true,15);
            HoldButton("AIM",onFootGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-300,80),new Vector2(122,86),panel,()=>AndroidMobileInput.AimHeld=true,()=>AndroidMobileInput.AimHeld=false,13);
            HoldButton("FIRE",onFootGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-155,265),new Vector2(136,116),new Color(.78f,.20f,.19f,.92f),()=>AndroidMobileInput.FireHeld=true,()=>AndroidMobileInput.FireHeld=false,16);
            ActionButton("RELOAD",onFootGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-310,285),new Vector2(120,78),panel,()=>AndroidMobileInput.ReloadPressed=true,12);
            ActionButton("WEAPON",onFootGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-310,190),new Vector2(120,78),panel,()=>AndroidMobileInput.ChangeWeaponPressed=true,12);
            ActionButton("USE",onFootGroup.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,80),new Vector2(120,78),new Color(.12f,.48f,.35f,.9f),()=>AndroidMobileInput.InteractPressed=true,14);
        }

        private void BuildVehicleControls()
        {
            vehicleGroup=new GameObject("Vehicle controls",typeof(RectTransform));vehicleGroup.transform.SetParent(root,false);
            var rt=vehicleGroup.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            HoldButton("STEER ◀",vehicleGroup.transform,new Vector2(0,0),new Vector2(0,0),new Vector2(150,150),new Vector2(150,104),panel,()=>AndroidMobileInput.Steering=-1,()=>AndroidMobileInput.Steering=0,13);
            HoldButton("STEER ▶",vehicleGroup.transform,new Vector2(0,0),new Vector2(0,0),new Vector2(320,150),new Vector2(150,104),panel,()=>AndroidMobileInput.Steering=1,()=>AndroidMobileInput.Steering=0,13);
            HoldButton("BRAKE",vehicleGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-320,120),new Vector2(150,104),new Color(.75f,.28f,.18f,.9f),()=>AndroidMobileInput.BrakeHeld=true,()=>AndroidMobileInput.BrakeHeld=false,14);
            HoldButton("THROTTLE",vehicleGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-155,190),new Vector2(150,132),accent,()=>AndroidMobileInput.Throttle=1,()=>AndroidMobileInput.Throttle=0,14);
            HoldButton("HANDBRAKE",vehicleGroup.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-320,245),new Vector2(140,82),panel,()=>AndroidMobileInput.HandbrakeHeld=true,()=>AndroidMobileInput.HandbrakeHeld=false,12);
            ActionButton("EXIT",vehicleGroup.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,80),new Vector2(130,82),new Color(.72f,.22f,.18f,.94f),()=>AndroidMobileInput.InteractPressed=true,14);
        }

        private void BuildPauseAndSettings()
        {
            pausePanel=Overlay("PAUSED");
            AddOverlayButton(pausePanel.transform,"RESUME",()=>TogglePause());
            AddOverlayButton(pausePanel.transform,"RETRY CHECKPOINT",()=>{if(StoryCampaignDirector.Instance!=null)StoryCampaignDirector.Instance.RetryFromCheckpoint();TogglePause();});
            AddOverlayButton(pausePanel.transform,"SETTINGS",()=>{settingsOpen=true;settingsReturnToPhone=false;settingsPanel.SetActive(true);pausePanel.SetActive(false);});
            AddOverlayButton(pausePanel.transform,"CLOSE",()=>TogglePause());
            settingsPanel=Overlay("MOBILE SETTINGS");
            AddOverlayButton(settingsPanel.transform,"HUD SIZE  •  tap to cycle",CycleHudScale);
            AddOverlayButton(settingsPanel.transform,"GRAPHICS QUALITY  •  cycle preset",CycleGraphicsQuality);
            AddOverlayButton(settingsPanel.transform,"EDIT HUD  •  drag controls",()=>AndroidHudDraggable.EditMode=!AndroidHudDraggable.EditMode);
            AddOverlayButton(settingsPanel.transform,"CAMERA SENSITIVITY  •  cycle",CycleCameraSensitivity);
            AddOverlayButton(settingsPanel.transform,"AUDIO VOLUME  •  cycle",CycleAudioVolume);
            AddOverlayButton(settingsPanel.transform,"HAPTICS  •  toggle",()=>{enableHaptics=!enableHaptics;PlayerPrefs.SetInt("NextCrime.Haptics",enableHaptics?1:0);PlayerPrefs.Save();if(graphicsStatus!=null)graphicsStatus.text="HAPTICS / "+(enableHaptics?"ON":"OFF");});
            AddOverlayButton(settingsPanel.transform,"RESET HUD LAYOUT",ResetHudLayout);
            AddOverlayButton(settingsPanel.transform,"BACK",()=>{settingsOpen=false;settingsPanel.SetActive(false);if(settingsReturnToPhone)phonePanel.SetActive(true);else pausePanel.SetActive(true);});
            graphicsStatus=Label("GRAPHICS / AUTO",settingsPanel.transform,new Vector2(.5f,.08f),Vector2.zero,new Vector2(420,32),14,new Color(.48f,.76f,.96f),TextAnchor.MiddleCenter);
            var qualityDirector=FindObjectOfType<NextCrimeVisualQualityDirector>();
            if(qualityDirector!=null)graphicsStatus.text="GRAPHICS / "+qualityDirector.CurrentPresetLabel;
            pausePanel.SetActive(false);settingsPanel.SetActive(false);
            phonePanel=Overlay("PHONE");
            AddOverlayButton(phonePanel.transform,"MINI MAP  •  show / hide",()=>{if(miniMapFrame!=null)miniMapFrame.SetActive(!miniMapFrame.activeSelf);});
            AddOverlayButton(phonePanel.transform,"PLAYERS",()=>{phonePanel.SetActive(false);playersPanel.SetActive(true);});
            AddOverlayButton(phonePanel.transform,"SWITCH LEAD  •  RAFI / KAMRAN",()=>{var leads=FindObjectOfType<StoryProtagonistSwitcher>();if(leads!=null)leads.SwitchProtagonist();});
            AddOverlayButton(phonePanel.transform,"EDIT CONTROLS",()=>AndroidHudDraggable.EditMode=!AndroidHudDraggable.EditMode);
            AddOverlayButton(phonePanel.transform,"SETTINGS",()=>{phonePanel.SetActive(false);settingsOpen=true;settingsReturnToPhone=true;settingsPanel.SetActive(true);});
            AddOverlayButton(phonePanel.transform,"CLOSE",TogglePhone);
            playersPanel=Overlay("PLAYERS");
            playersLabel=Label("Waiting for multiplayer roster",playersPanel.transform,new Vector2(.5f,.5f),new Vector2(0,-25),new Vector2(420,250),17,new Color(.78f,.86f,.94f),TextAnchor.UpperLeft);
            AddOverlayButton(playersPanel.transform,"BACK",()=>{playersPanel.SetActive(false);phonePanel.SetActive(true);});
            phonePanel.SetActive(false);playersPanel.SetActive(false);
        }

        private void TogglePhone(){if(phonePanel!=null)phonePanel.SetActive(!phonePanel.activeSelf);}
        public void SetVehicleSpeed(float speed){if(vehicleSpeedLabel!=null)vehicleSpeedLabel.text=Mathf.RoundToInt(speed)+" KM/H";}
        public void SetVehicleCondition(float health01){if(vehicleConditionLabel==null)return;int percent=Mathf.RoundToInt(Mathf.Clamp01(health01)*100f);vehicleConditionLabel.text="VEHICLE  "+percent+"%";vehicleConditionLabel.color=Color.Lerp(new Color(1f,.25f,.16f),new Color(.55f,.9f,.68f),percent/100f);}
        public void SetCombatStatus(string value){if(combatLabel!=null)combatLabel.text=value;}
        public void SetWantedLevel(int level)
        {
            if(wantedLabel==null)return;
            level=Mathf.Clamp(level,0,5);
            wantedLabel.gameObject.SetActive(level>0);
            if(level>0)wantedLabel.text="WANTED  "+new string('★',level)+new string('☆',5-level);
        }
        public void SetMissionStatus(string objective)
        {
            if(missionLabel==null||missionFrame==null)return;
            missionLabel.text=objective;
            missionFrame.SetActive(!string.IsNullOrEmpty(objective));
        }
        public void SetPlayerRoster(string[] playerNames)
        {
            if(playersLabel==null)return;
            if(playerNames==null||playerNames.Length==0){playersLabel.text="No players connected";return;}
            playersLabel.text=string.Join("\n",playerNames);
        }

        private GameObject Overlay(string title)
        {
            var overlay=Panel(title,root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(520,900),new Color(.025f,.045f,.075f,.97f)).gameObject;
            Label(title,overlay.transform,new Vector2(.5f,1),new Vector2(0,-55),Vector2.zero,26,Color.white,TextAnchor.MiddleCenter);
            return overlay;
        }
        private void AddOverlayButton(Transform parent,string title,UnityEngine.Events.UnityAction action)
        {
            int index=parent.childCount-1;
            var b=MakeButton(title,parent,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-130-index*92),new Vector2(390,70),new Color(.10f,.23f,.34f,.98f),17);
            b.onClick.AddListener(action);
        }
        private void TogglePause()
        {
            if(phonePanel!=null)phonePanel.SetActive(false);
            if(settingsOpen){settingsOpen=false;settingsPanel.SetActive(false);}
            bool show=!pausePanel.activeSelf;pausePanel.SetActive(show);
            Time.timeScale=show?0f:1f;
        }
        private void CycleCameraSensitivity()
        {
            var camera=FindObjectOfType<PrototypeFollowCamera>();
            if(camera!=null)
            {
                camera.CycleTouchSensitivity();
                if(graphicsStatus!=null)graphicsStatus.text="CAMERA / "+Mathf.RoundToInt(camera.TouchSensitivity*100f)+"%";
            }
        }

        private void CycleAudioVolume()
        {
            float current=PlayerPrefs.GetFloat("NextCrime.Audio.Volume",1f);
            float next=current>.85f?.65f:(current>.5f?.35f:1f);
            PlayerPrefs.SetFloat("NextCrime.Audio.Volume",next);
            PlayerPrefs.Save();
            if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.SetMasterVolume(next);
            else AudioListener.volume=next;
            if(graphicsStatus!=null)graphicsStatus.text="AUDIO / "+Mathf.RoundToInt(next*100f)+"%";
        }

        private void ResetHudLayout()
        {
            foreach(var draggable in FindObjectsOfType<AndroidHudDraggable>())
                draggable.ResetPosition();
        }

        private void CycleGraphicsQuality()
        {
            var director=FindObjectOfType<NextCrimeVisualQualityDirector>();
            if(director==null)
            {
                if(graphicsStatus!=null)graphicsStatus.text="GRAPHICS / AUTO";
                return;
            }
            director.CycleQualityPreset();
            if(graphicsStatus!=null)graphicsStatus.text="GRAPHICS / "+director.CurrentPresetLabel;
        }

        private void CycleHudScale()
        {
            hudScale = hudScale >= 1.16f ? 1f : hudScale + .08f;
            canvas.transform.localScale=Vector3.one*hudScale;
        }
        public void SetLook(Vector2 delta){AndroidMobileInput.Look=delta;}
        public void SwitchVehicleMode(bool value)
        {
            inVehicle=value;
            if(onFootGroup!=null)onFootGroup.SetActive(!value);
            if(vehicleGroup!=null)vehicleGroup.SetActive(value);
            if(movementJoystick!=null)movementJoystick.SetActive(!value);
            AndroidMobileInput.Move=Vector2.zero;
            AndroidMobileInput.Look=Vector2.zero;
            AndroidMobileInput.Steering=0f;
            AndroidMobileInput.Throttle=0f;
            AndroidMobileInput.BrakeHeld=false;
            AndroidMobileInput.HandbrakeHeld=false;
            AndroidMobileInput.SprintHeld=false;
            AndroidMobileInput.FireHeld=false;
            AndroidMobileInput.AimHeld=false;
            AndroidMobileInput.JumpPressed=false;
            AndroidMobileInput.InteractPressed=false;
            AndroidMobileInput.ReloadPressed=false;
            AndroidMobileInput.ChangeWeaponPressed=false;
            AndroidMobileInput.PausePressed=false;
            if(vehicleSpeedLabel!=null)vehicleSpeedLabel.gameObject.SetActive(value);
            if(vehicleConditionLabel!=null)vehicleConditionLabel.gameObject.SetActive(value);
            if(combatLabel!=null)combatLabel.gameObject.SetActive(!value);
        }
        private void HoldButton(string text,Transform parent,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Color color,UnityEngine.Events.UnityAction down,UnityEngine.Events.UnityAction up,int font)
        {
            var b=MakeButton(text,parent,amin,amax,pos,size,color,font);
            var trigger=b.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger,EventTriggerType.PointerDown,_=>{down();Pulse();});
            AddTrigger(trigger,EventTriggerType.PointerUp,_=>up());
            AddTrigger(trigger,EventTriggerType.PointerExit,_=>up());
        }
        private void ActionButton(string text,Transform parent,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Color color,UnityEngine.Events.UnityAction action,int font)
        {MakeButton(text,parent,amin,amax,pos,size,color,font).onClick.AddListener(()=>{action();Pulse();});}
        private void Pulse(){if(enableHaptics && Time.unscaledTime-lastTap>DoubleTapWindow){Handheld.Vibrate();lastTap=Time.unscaledTime;}}
        private Button MakeButton(string title,Transform parent,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Color color,int font)
        {
            var rect=MakeRect(title,parent);rect.anchorMin=amin;rect.anchorMax=amax;rect.anchoredPosition=pos;rect.sizeDelta=size;
            var image=rect.gameObject.AddComponent<Image>();image.sprite=roundedSprite;image.type=Image.Type.Sliced;image.color=color;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            button.onClick.AddListener(()=>{if(NextCrimeAudioSystem.Instance!=null)NextCrimeAudioSystem.Instance.PlayUiClick();});
            var colors=button.colors;colors.normalColor=color;colors.highlightedColor=Color.Lerp(color,Color.white,.18f);colors.pressedColor=Color.Lerp(color,Color.black,.2f);button.colors=colors;
            var label=Label(title,rect,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,font,Color.white,TextAnchor.MiddleCenter);
            label.fontStyle=FontStyle.Bold;label.raycastTarget=false;
            hudButtons.Add(button);
            var draggable=rect.gameObject.AddComponent<AndroidHudDraggable>();draggable.Initialize(rect,title);
            return button;
        }
        private RectTransform CirclePanel(string name,Transform parent,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Color color,bool ring=false)
        {
            var r=MakeRect(name,parent);r.anchorMin=amin;r.anchorMax=amax;r.anchoredPosition=pos;r.sizeDelta=size;
            var image=r.gameObject.AddComponent<Image>();image.sprite=ring?ringSprite:circleSprite;image.type=Image.Type.Simple;image.color=color;
            return r;
        }

        private RectTransform Panel(string name,Transform parent,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Color color)
        {
            var r=MakeRect(name,parent);r.anchorMin=amin;r.anchorMax=amax;r.anchoredPosition=pos;r.sizeDelta=size;
            var image=r.gameObject.AddComponent<Image>();image.sprite=roundedSprite;image.type=Image.Type.Sliced;image.color=color;return r;
        }
        private Text Label(string value,Transform parent,Vector2 amin,Vector2 pos,Vector2 size,int font,Color color,TextAnchor align)
        {
            var r=MakeRect(value,parent);r.anchorMin=amin;r.anchorMax=amin;r.anchoredPosition=pos;r.sizeDelta=size;
            var t=r.gameObject.AddComponent<Text>();t.text=value;t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=font;t.color=color;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        private static Sprite CreateCircleSprite(bool ring)
        {
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.name=ring?"NextCrime Joystick Ring":"NextCrime Joystick Disc";
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Bilinear;
            Vector2 centre=new Vector2((size-1)*.5f,(size-1)*.5f);
            float outer=size*.47f;
            float inner=size*(ring ? 0.425f : 0f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float distance=Vector2.Distance(new Vector2(x,y),centre);
                float outerAlpha=1f-Mathf.SmoothStep(outer-1.5f,outer+1.5f,distance);
                float innerAlpha=ring?Mathf.SmoothStep(inner-1.5f,inner+1.5f,distance):1f;
                texture.SetPixel(x,y,new Color(1f,1f,1f,outerAlpha*innerAlpha));
            }
            texture.Apply();
            return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
        }

        private static Sprite CreateRoundedSprite()
        {
            const int size=64;const float radius=13f;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.name="NextCrime Rounded UI";texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float cx=x<radius?radius:x>=size-radius?size-radius-1:x;
                float cy=y<radius?radius:y>=size-radius?size-radius-1:y;
                bool corner=(x<radius||x>=size-radius)&&(y<radius||y>=size-radius);
                float alpha=!corner||Vector2.Distance(new Vector2(x,y),new Vector2(cx,cy))<=radius?1f:0f;
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();
            return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(18,18,18,18));
        }
        private RectTransform MakeRect(string name,Transform parent)
        {var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return g.GetComponent<RectTransform>();}
        private void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        private void ApplySafeArea()
        {
            if(Screen.width<=0||Screen.height<=0)return;
            Rect safe=Screen.safeArea;
            root.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height);
            root.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
            root.offsetMin=root.offsetMax=Vector2.zero;
        }
        private void AddTrigger(EventTrigger t,EventTriggerType type,System.Action<BaseEventData> action)
        {var e=new EventTrigger.Entry{eventID=type};e.callback.AddListener(d=>action(d));t.triggers.Add(e);}
        private string GetCompass()
        {
            var cam=Camera.main;if(cam==null)return "N";
            float y=cam.transform.eulerAngles.y;string[] dirs={"N","NE","E","SE","S","SW","W","NW"};
            return dirs[Mathf.RoundToInt(y/45f)%8];
        }
    }

    public sealed class AndroidJoystick : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler
    {
        private RectTransform area,thumb;private Vector2 origin;private float radius;
        public void Initialize(RectTransform a,RectTransform t){area=a;thumb=t;radius=Mathf.Min(a.sizeDelta.x,a.sizeDelta.y)*.34f;}
        public void OnPointerDown(PointerEventData e){OnDrag(e);}
        public void OnDrag(PointerEventData e)
        {
            if(area==null||AndroidHudDraggable.EditMode)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(area,e.position,e.pressEventCamera,out var p);
            origin=Vector2.zero;Vector2 v=Vector2.ClampMagnitude(p-origin,radius);thumb.anchoredPosition=v;
            AndroidMobileInput.Move=v/radius;
        }
        public void OnPointerUp(PointerEventData e){AndroidMobileInput.Move=Vector2.zero;if(thumb!=null)thumb.anchoredPosition=Vector2.zero;}
    }

    public sealed class AndroidLookSwipe : MonoBehaviour,IBeginDragHandler,IDragHandler
    {
        private AndroidGameHUD hud;public void SetHUD(AndroidGameHUD value){hud=value;}
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e){if(hud!=null)hud.SetLook(e.delta*.7f);}
    }
}

    /// <summary>Ensures the Android HUD is present in a gameplay scene without manual Canvas setup.</summary>
    namespace NextCrime
    {
    public static class AndroidHUDAutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateHUD()
        {
            if (Object.FindObjectOfType<AndroidGameHUD>() != null) return;
            var go = new GameObject("NextCrime Android HUD");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AndroidGameHUD>();
        }
    }

    }

    public sealed class AndroidHudDraggable : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public static bool EditMode { get; set; }
        private RectTransform rect;
        private Vector2 defaultPosition;
        private string saveKey;
        public void Initialize(RectTransform target,string key)
        {
            rect=target;defaultPosition=target.anchoredPosition;saveKey="NextCrime.HUD."+target.parent.name+"."+key;
            if(PlayerPrefs.HasKey(saveKey+"X"))
                rect.anchoredPosition=new Vector2(PlayerPrefs.GetFloat(saveKey+"X"),PlayerPrefs.GetFloat(saveKey+"Y"));
        }
        public void OnBeginDrag(PointerEventData eventData){}
        public void ResetPosition()
        {
            if(rect==null)return;
            rect.anchoredPosition=defaultPosition;
            PlayerPrefs.DeleteKey(saveKey+"X");
            PlayerPrefs.DeleteKey(saveKey+"Y");
            PlayerPrefs.Save();
        }
        public void OnDrag(PointerEventData eventData)
        {
            if(!EditMode||rect==null)return;
            rect.anchoredPosition+=eventData.delta;
        }
        public void OnEndDrag(PointerEventData eventData)
        {
            if(!EditMode||rect==null)return;
            PlayerPrefs.SetFloat(saveKey+"X",rect.anchoredPosition.x);
            PlayerPrefs.SetFloat(saveKey+"Y",rect.anchoredPosition.y);
            PlayerPrefs.Save();
        }
    }
