using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CircuitFlow
{
    public sealed partial class WorkshopGame : MonoBehaviour
    {
        [Header("Kenney UI, light and sound")]
        public Sprite undo, reset, hint, collection, glow, spark;
        public AudioClip click, rotate, restore;
        public AudioClip bgm;
        [SerializeField, Range(0f,1f), Tooltip("BGM volume from 0 to 1. A value of 0.25 is 25%.")]
        float bgmVolume=.25f;
        [Header("Optional replacement art")]
        public Sprite background, tile, straightNorthSouth, elbowNorthEast;
        [HideInInspector] public Sprite sparrow, turtle, butterfly, waterer, owl;

        public Sprite targetBulb, cataloguePanel;
        [Header("Art inset per edge (fraction of slot)")]
        [Range(0,.4f)] public float backgroundInset, bulbInset, catalogueInset;
        [HideInInspector] public float sparrowInset,turtleInset,butterflyInset,watererInset,owlInset;
        [Header("Goal halo")]
        [Min(.1f)] public float haloPeriod = 1f;
        [Range(0,1)] public float haloBase = .10f, haloPeak = .26f;
        [Range(.3f,1.3f)] public float haloSizeInCells = .85f;
        public Color haloColor = new Color(1f,.85f,.52f,1f);
        [Header("Hint trail")]
        [Min(.02f)] public float hintDuration = .1f;
        [Range(.1f,4)] public float hintLength = 1.2f;
        [Range(.1f,1)] public float hintBrightness = 1f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Header("Read-only board preview in Play mode (0 = play)")]
        [Range(0,5)] public int previewChapter;
#endif
        int shownPreview, selectedChapter=1, stagePage;
        CircuitBoard preview;
        CircuitBoard DisplayBoard => preview ?? progress.Board;
        int[] DisplayPorts => preview == null ? progress.State.ports : preview.Initial;
        static readonly string[] ChapterNames={"잊힌 공방","잠든 온실","고요한 천문실","중앙 시계실","새벽 시계탑"};
        sealed class Lamp
        {
            public CircuitBoard.Route route;
            public Graphic graphic;
            public Image halo;
            public bool lit;
        }
        readonly List<Lamp> lamps=new List<Lamp>();
        readonly List<WorkshopDrawing> traces=new List<WorkshopDrawing>();
        float hintElapsed;

        static readonly Color32 Ink = new Color32(50,34,28,255);
        static readonly Color32 Teal = new Color32(23,59,58,255);
        static readonly Color32 Panel = new Color32(78,61,51,255);
        static readonly Color32 Brass = new Color32(198,154,83,255);
        static readonly Color32 Ivory = new Color32(242,230,204,255);
        static readonly Color32 Muted = new Color32(198,141,99,255);
        WorkshopProgress progress;
        RectTransform page;
        Canvas canvas;
        Font font;
        bool ownsFont;
        AudioSource audioSource;
        AudioSource music;

        float revealAt;
        RectTransform guide;
        sealed class CellView
        {
            public Image light, face;
            public int mask;
            public bool powered;
            public WorkshopDrawing circuit;
            public RectTransform FaceTransform => face ? face.rectTransform : circuit.rectTransform;
        }
        CellView[] cells;
        Button undoButton;
        Button hintButton;
        RectTransform hintControls;
        RectTransform turning;
        float turnStarted, endAngle;
        Rect lastSafe;
        Vector2 lastScreen;
        const float BoardWidth = 612, BoardX = 54, BoardY = 268;

        void Awake()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            progress = new WorkshopProgress();
            font = Font.CreateDynamicFontFromOSFont(new[] {"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Noto Sans CJK JP","Arial"},32);
            ownsFont = font != null;
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            ApplySoundSetting();
            if (bgm)
            {
                // Keep the music source on the scene controller, outside the redrawn UI.
                music = gameObject.AddComponent<AudioSource>();
                music.playOnAwake = false;
                music.clip = bgm;
                music.loop = true;
                music.volume = bgmVolume;
                music.Play();
            }
            PrepareProps();
            if (!EventSystem.current)
                new GameObject("Workshop input",typeof(EventSystem),typeof(InputSystemUIInputModule)).transform.SetParent(transform,false);
            canvas = new GameObject("Workshop canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform,false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var backdrop = canvas.gameObject.AddComponent<Image>();
            backdrop.color = woodColor;
            Bind(backdrop,()=>{if(screen==View.Main) Go(View.Chapters);});
            mainTouch=backdrop.GetComponent<Button>();
            mainTouch.transition=Selectable.Transition.None;
            page = Node("Workshop", (RectTransform)canvas.transform);
            page.sizeDelta = new Vector2(720,1200);
            Fit(Screen.safeArea,new Vector2(Screen.width,Screen.height));
            var overlay=Node("Screen fade",(RectTransform)canvas.transform);
            overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;
            overlay.offsetMin=overlay.offsetMax=Vector2.zero;
            curtain=overlay.gameObject.AddComponent<Image>();
            curtain.color=fadeColor;
            StartCoroutine(ScreenFade(View.Main,new Vector2(0,openingFade)));
        }

        void Update()
        {
            if(music && music.volume!=bgmVolume) music.volume=bgmVolume;
            var screenSize=new Vector2(Screen.width,Screen.height);
            if (lastSafe != Screen.safeArea || lastScreen != screenSize) { Fit(Screen.safeArea,screenSize); layoutDirty=true; }
            if(layoutDirty && !transitioning) Draw();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!transitioning && screen==View.Stages && drawnStarPreview!=previewStars) Draw();
            int requested=screen==View.Play ? Mathf.Clamp(previewChapter,0,CircuitBoard.ChapterSizes.Length) : 0;
            if(!transitioning && requested!=shownPreview)
            {
                shownPreview=requested;
                preview=requested==0 ? null : CircuitBoard.Preview(requested);
                settingsOpen=false;
                revealAt=0;
                Draw();
            }
#endif
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true) Back();
            if(touchPrompt) touchPrompt.canvasRenderer.SetAlpha(.90f+.08f*Mathf.Cos(Time.unscaledTime*1.6f));
            if(screen!=View.Play || settingsOpen || transitioning) return;
            TickLights();
            if (guide && !guide.gameObject.activeSelf) guide.gameObject.SetActive(true);
            if (guide) guide.localScale = Vector3.one * (1 + .12f * Mathf.Sin(Time.unscaledTime * 3));
            if (turning)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - turnStarted) / .14f);
                turning.localRotation = Quaternion.Euler(0, 0, endAngle + 90 * (1-t) * (1-t));
                if (t >= 1) turning = null;
            }
            if (revealAt > 0 && Time.unscaledTime >= revealAt) { revealAt=0; Draw(); }
        }

        // Center the logical canvas inside the device safe area.
        void Fit(Rect safe,Vector2 screenSize)
        {
            lastSafe=safe;
            lastScreen=screenSize;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(Vector2.zero,screenSize);
            page.localScale=Vector3.one*Mathf.Min(safe.width/720f,safe.height/1200f);
            page.anchoredPosition=safe.center-lastScreen/2;
        }

        static RectTransform Node(string name,RectTransform parent)
        {
            var node=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent,false);
            return node;
        }

        RectTransform Box(string name,float x,float y,float w,float h)
        {
            var node=Node(name,drawingParent ? drawingParent : page);
            node.anchorMin=node.anchorMax=new Vector2(0,1);
            node.sizeDelta=new Vector2(w,h);
            node.anchoredPosition=new Vector2(x+w/2,-y-h/2);
            return node;
        }

        Image Paint(string name,float x,float y,float w,float h,Color tint,Sprite sprite=null)
        {
            var image=Box(name,x,y,w,h).gameObject.AddComponent<Image>();
            image.sprite=sprite;
            image.color=tint;
            image.raycastTarget=false;
            return image;
        }

        Text Label(string value,float x,float y,float w,float h,int size,Color tint,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var text=Box(value,x,y,w,h).gameObject.AddComponent<Text>();
            text.font=LabelFont(value);
            text.text=value;
            text.fontSize=Mathf.RoundToInt(size*(size>=36?headingScale:bodyScale));
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=Mathf.Max(12,Mathf.RoundToInt(text.fontSize*.72f));
            text.resizeTextMaxSize=text.fontSize;
            text.alignment=align;
            text.color=tint;
            text.raycastTarget=false;
            return text;
        }

        Text RoomLabel(string value,float x,float y,float w,float h,int size,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=Label(value,x,y,w,h,size,paperColor,align);
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(.12f,.07f,.04f,.85f);
            shadow.effectDistance=new Vector2(1.5f,-1.5f);
            return label;
        }

        WorkshopDrawing Glyph(WorkshopDrawing.Shape shape,float x,float y,float side,bool live=false)
        {
            var drawing=Box(shape.ToString(),x,y,side,side).gameObject.AddComponent<WorkshopDrawing>();
            drawing.shape=shape;
            drawing.live=live;
            drawing.raycastTarget=false;
            return drawing;
        }

        void Bind(Image image,Action action,bool enabled=true)
        {
            image.raycastTarget=enabled;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            button.interactable=enabled;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>{if(!transitioning && button.IsInteractable() && image.isActiveAndEnabled && Time.frameCount!=transitionFrame) action();});
        }

        void Sound(AudioClip clip,float volume=.65f) { if (soundOn && clip) audioSource.PlayOneShot(clip,volume); }

        Button Button(string name,float x,float y,float w,float h,Action action,Sprite icon=null,bool enabled=true)
        {
            var face=Plaque(name,x,y,w,h,enabled,buttonArt);
            Bind(face,()=>{ Sound(click,.42f); action(); },enabled);
            Color tint=enabled ? inkColor : disabledInk;
            if (icon || name=="설정")
            {
                if(icon) Paint(name+" icon",x+(w-44)/2,y+11,44,44,tint,icon);
                Label(name,x,y+60,w,36,22,tint);
            }
            else Label(name,x,y,w,h,24,tint);
            return face.GetComponent<Button>();
        }

        void Draw()
        {
            StopResultStars();
            layoutDirty=false;
            for(int i=page.childCount-1;i>=0;i--)
            {
                var old=page.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            guide=null;
            turning=null;
            cells=null;
            undoButton=hintButton=null;
            hintControls=null;
            lamps.Clear();
            traces.Clear();
            touchPrompt=null;
            mainTouch.interactable=screen==View.Main;
            mainTouch.image.raycastTarget=screen==View.Main;
            Paint("Walnut",0,0,720,1200,woodColor);
            if(screen==View.Main) { DrawMain(); return; }
            if(IsMenu(screen)) { RenderRoom(true); DrawMenuControls(); return; }
            RenderRoom();
            if (preview==null && progress.State.result && revealAt == 0) { DrawResult(); return; }
            var number=RoomLabel(DisplayBoard.Number.ToString(),BoardX,125,190,88,60,TextAnchor.MiddleLeft);
            number.rectTransform.localEulerAngles=new Vector3(0,0,6);
            var frame=Paint("Workbench frame",BoardX-12,BoardY-12,BoardWidth+24,BoardWidth+24,boardFrame ? (Color)new Color32(166,121,83,255) : Brass,boardFrame);
            Slice(frame);
            Paint("Board recess",BoardX-3,BoardY-3,BoardWidth+6,BoardWidth+6,Ink);
            DrawBoard();
            bool playable=preview==null && !progress.State.result && !settingsOpen;
            undoButton=Button("되돌리기",54,981,145,103,()=>{progress.Undo(); RefreshBoard();},undo,playable);
            undoButton.interactable=playable && progress.CanUndo;
            Button("초기화",210,981,145,103,()=>{progress.Reset(); StopHint(); RefreshBoard(); SetHintAvailable(true);},reset,playable);
            hintControls=Box("Hint controls",366,981,145,103);
            drawingParent=hintControls;
            hintButton=Button("힌트",0,0,145,103,ShowHint,hint,playable && progress.CanHint);
            drawingParent=null;
            if(!progress.CanHint) SetHintAvailable(false);
            Button("설정",522,981,144,103,OpenSettings,settingsIcon,playable);
            if(!settingsIcon)
            {
                Glyph(WorkshopDrawing.Shape.Gear,574,988,40).color=inkColor;
            }
            if(settingsOpen) DrawSettings();
        }

        Image Art(string name,Sprite sprite,float x,float y,float w,float h,float inset)
        {
            if(!sprite) return null;
            float margin=Mathf.Clamp(inset,0,.4f)*Mathf.Min(w,h);
            var image=Paint(name,x+margin,y+margin,w-2*margin,h-2*margin,Color.white,sprite);
            image.preserveAspect=true;
            return image;
        }

        // Bind each tile to its row-major board index.
        void DrawBoard()
        {
            var board=DisplayBoard;
            var ports=DisplayPorts;
            var powered=progress.Powered;
            if(preview!=null) board.Evaluate(ports,out powered);
            cells=new CellView[powered.Length];
            float cell=BoardWidth/board.Size;
            for(int i=0;i<powered.Length;i++)
            {
                int mask=ports[i];
                float x=BoardX+cell*(i%board.Size), y=BoardY+cell*(i/board.Size);
                var baseTile=Paint("Tile "+i,x+2,y+2,cell-4,cell-4,tile ? Color.white : mask==0 ? Teal : Panel,tile);
                baseTile.raycastPadding=new Vector4(-2,-2,-2,-2);
                if(mask==0) continue;
                var view=cells[i]=new CellView {mask=mask,powered=powered[i]};
                view.light=Paint("Contact glow",x,y,cell,cell,new Color(1,.8f,.45f,.35f),glow);
                view.light.enabled=powered[i];
                bool straight=mask==5 || mask==10;
                bool elbow=mask==3 || mask==6 || mask==12 || mask==9;
                var replacement=straight ? straightNorthSouth : elbow ? elbowNorthEast : teeNorthEastWest;
                if(replacement)
                {
                    var face=view.face=Paint("Circuit",x,y,cell,cell,powered[i]?Ivory:Muted,replacement);
                    face.preserveAspect=true;
                    int baseMask=straight ? 5 : elbow ? 3 : 11;
                    for(int r=0;r<4;r++)
                        if(CircuitBoard.Rotate(baseMask,r)==mask){face.rectTransform.localEulerAngles=new Vector3(0,0,-90*r);break;}
                }
                else
                {
                    var circuit=view.circuit=Glyph(WorkshopDrawing.Shape.Circuit,x,y,cell,powered[i]);
                    circuit.ports=mask;
                    circuit.locked=board.Fixed[i];
                }
                if(board.Fixed[i] || preview!=null) continue;
                int index=i;
                Bind(baseTile,()=>{if(progress.Turn(index)){Sound(rotate,.55f);Changed(index);}},!progress.State.result && !settingsOpen);
                if(i==board.TutorialCell && !progress.State.result)
                {
                    guide=Glyph(WorkshopDrawing.Shape.Ring,x+cell*.22f,y+cell*.22f,cell*.56f).rectTransform;
                    guide.gameObject.SetActive(!transitioning);
                }
            }
            Vector2 supply=Endpoint(board.Source,board.SourceSide);
            if(!Art("Supply",sourcePower,supply.x-20,supply.y-20,40,40,0))
                Glyph(WorkshopDrawing.Shape.Supply,supply.x-20,supply.y-20,40,true);
            foreach(var route in board.Routes)
            {
                Vector2 p=Endpoint(route.Goal,route.GoalSide);
                float extent=Mathf.Min(72,cell*Mathf.Clamp(haloSizeInCells,.3f,1.3f));
                var halo=Paint("Goal halo",p.x-extent/2,p.y-extent/2,extent,extent,haloColor,goalHalo?goalHalo:glow);
                Graphic lamp=Art("Goal lamp",targetBulb,p.x-20,p.y-20,40,40,bulbInset);
                if(!lamp) lamp=Glyph(WorkshopDrawing.Shape.Target,p.x-20,p.y-20,40);
                lamps.Add(new Lamp{route=route,graphic=lamp,halo=halo});
            }
            SetLampStates(powered);
        }

        Vector2 Center(int index)
        {
            int size=DisplayBoard.Size;
            return new Vector2(BoardX,BoardY)+new Vector2(index%size+.5f,index/size+.5f)*(BoardWidth/size);
        }

        Vector2 Endpoint(int index,int side)
        {
            Vector2[] normal={Vector2.down,Vector2.right,Vector2.up,Vector2.left};
            return Center(index)+normal[side]*(BoardWidth/DisplayBoard.Size/2+16);
        }

        void SetLampStates(bool[] powered)
        {
            foreach(var lamp in lamps)
            {
                lamp.lit=lamp.route.Lit(DisplayPorts,powered);
                if(lamp.graphic is WorkshopDrawing glyph)
                {
                    glyph.live=lamp.lit;
                    glyph.SetVerticesDirty();
                }
                else lamp.graphic.color=lamp.lit ? Ivory : Brass;
                lamp.graphic.canvasRenderer.SetAlpha(1);
                lamp.halo.canvasRenderer.SetAlpha(lamp.lit ? Mathf.Max(haloBase,haloPeak) : IdleAlpha());
            }
        }

        float IdleAlpha()
        {
            float phase=.5f-.5f*Mathf.Cos(Time.unscaledTime*2*Mathf.PI/Mathf.Max(.1f,haloPeriod));
            return Mathf.Lerp(haloBase,Mathf.Max(haloBase,haloPeak),phase);
        }

        void OnDisable()
        {
            if(resultStars!=null) layoutDirty=true;
            StopResultStars();
            StopHint();
            if(transitioning)
            {
                StopAllCoroutines();
                transitioning=false;
                settingsOpen=false;
                layoutDirty=true;
                if(curtain) curtain.gameObject.SetActive(false);
            }
            if(canvas) canvas.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if(canvas) canvas.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if(ownsFont && font) Destroy(font);
        }

        void ShowHint()
        {
            if(screen!=View.Play || settingsOpen || preview!=null || traces.Count>0 || !progress.Hint()) return;
            SetHintAvailable(false);
            var board=DisplayBoard;
            foreach(var route in board.Routes)
            {
                var trace=Glyph(WorkshopDrawing.Shape.HintTrace,BoardX,BoardY,BoardWidth);
                trace.name="Hint trail";
                trace.path=new Vector2[route.Cells.Length+2];
                trace.path[0]=Endpoint(board.Source,board.SourceSide);
                for(int i=0;i<route.Cells.Length;i++) trace.path[i+1]=Center(route.Cells[i]);
                trace.path[trace.path.Length-1]=Endpoint(route.Goal,route.GoalSide);
                for(int i=0;i<trace.path.Length;i++)
                {
                    Vector2 p=(trace.path[i]-new Vector2(BoardX,BoardY))/BoardWidth;
                    trace.path[i]=new Vector2(p.x-.5f,.5f-p.y);
                }
                for(int i=1;i<trace.path.Length;i++) trace.pathLength+=Vector2.Distance(trace.path[i-1],trace.path[i]);
                trace.stroke=.15f/board.Size;
                trace.trail=Mathf.Clamp(hintLength,.1f,4)/board.Size;
                trace.head=trace.trail*.5f;
                trace.color=new Color(1,.87f,.19f,Mathf.Clamp01(hintBrightness));
                traces.Add(trace);
            }
            hintElapsed=0;
        }

        void SetHintAvailable(bool available)
        {
            hintButton.transition=Selectable.Transition.None;
            hintButton.interactable=available;
            hintButton.image.raycastTarget=available;
            hintButton.image.canvasRenderer.SetColor(Color.white);
            hintButton.image.color=available ? (buttonArt ? Color.white : paperColor) : (Color)new Color32(164,159,150,255);
            foreach(var graphic in hintControls.GetComponentsInChildren<Graphic>())
                if(graphic!=hintButton.image) graphic.color=available ? inkColor : (Color)new Color32(60,60,60,255);
            if(available) hintButton.transition=Selectable.Transition.ColorTint;
        }

        void StopHint()
        {
            foreach(var trace in traces) if(trace) { trace.gameObject.SetActive(false); Destroy(trace.gameObject); }
            traces.Clear();
        }

        void TickLights()
        {
            float idle=IdleAlpha();
            foreach(var lamp in lamps) if(!lamp.lit) lamp.halo.canvasRenderer.SetAlpha(idle);
            if(traces.Count==0) return;
            // A slow frame must not consume the entire one-use effect before it can render.
            float duration=Mathf.Max(.02f,hintDuration);
            hintElapsed+=Mathf.Min(Time.unscaledDeltaTime,duration/5f);
            float t=hintElapsed/duration;
            if(t>=1) { StopHint(); return; }
            foreach(var trace in traces)
            {
                trace.head=Mathf.Lerp(trace.trail*.5f,trace.pathLength+trace.trail,t);
                trace.SetVerticesDirty();
            }
        }

        // Update changed tiles in place after a move.
        void RefreshBoard()
        {
            if(turning) turning.localRotation=Quaternion.Euler(0,0,endAngle);
            turning=null;
            var powered=progress.Powered;
            for(int i=0;i<cells.Length;i++)
            {
                var view=cells[i];
                if(view==null) continue;
                int mask=progress.State.ports[i];
                if(view.mask==mask && view.powered==powered[i]) continue;
                view.mask=mask;
                view.powered=powered[i];
                view.light.enabled=powered[i];
                if(view.circuit)
                {
                    view.circuit.rectTransform.localRotation=Quaternion.identity;
                    view.circuit.ports=mask;
                    view.circuit.live=powered[i];
                    view.circuit.SetVerticesDirty();
                }
                else
                {
                    view.face.color=powered[i]?Ivory:Muted;
                    int baseMask=mask==5 || mask==10 ? 5 : mask==3 || mask==6 || mask==9 || mask==12 ? 3 : 11;
                    for(int r=0;r<4;r++)
                        if(CircuitBoard.Rotate(baseMask,r)==mask)
                        { view.face.rectTransform.localRotation=Quaternion.Euler(0,0,-90*r); break; }
                }
            }
            SetLampStates(powered);
            undoButton.interactable=progress.CanUndo;
        }

        void Changed(int rotatedCell = -1)
        {
            if(progress.State.result) { Sound(restore); revealAt=Time.unscaledTime+.65f; Draw(); }
            else RefreshBoard();
            if(rotatedCell>=0)
            {
                turning=cells[rotatedCell].FaceTransform;
                endAngle=turning.localEulerAngles.z;
                turnStarted=Time.unscaledTime;
                turning.localRotation=Quaternion.Euler(0,0,endAngle+90);
            }
        }

    }
}
