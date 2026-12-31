using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CircuitFlow
{
    public sealed partial class WorkshopGame
    {
        enum View { Main, Chapters, Stages, Play, Catalogue }
        View screen=View.Main;
        bool settingsOpen, soundOn;
        int transitionFrame=-1;
        const string SoundKey="CircuitFlow.SoundEnabled";
        RectTransform drawingParent;
        Text touchPrompt;
        Button mainTouch;

        [Header("Workshop illustration and props")]
        public Sprite titleBackground, panelTrim;
        public Material playSoftFocus;
        [Tooltip("Table detail in main.jpg, normalized from its top-left corner.")]
        public Rect catalogueCrop=new Rect(.423f,.685f,.454f,.16f);
        [Header("Screen transitions (seconds)")]
        public Color fadeColor=new Color32(45,31,26,255);
        [Min(0)] public float openingFade=.30f, popupFade=.12f;
        public Vector2 majorFade=new Vector2(1.5f,1.5f);
        [Min(.01f)] public float listSeconds=.20f, catalogueSeconds=.40f;
        Image curtain;
        RectTransform roomPicture, roomViewport;
        WorkshopDrawing tableShade;
        CanvasGroup menuControls;
        Coroutine resultStars;
        bool transitioning, layoutDirty;
        CanvasGroup modalGroup;
        public WorkshopProp[] workshopProps=WorkshopProp.Defaults();
        WorkshopProp[] props, layers;
        [Tooltip("In-game viewport in normalized screen coordinates, origin at top left.")]
        public Rect playArtArea=new Rect(0,0,1,1);
        [Range(0,1)] public float playShade=.22f;

        [Header("Board replacements")]
        public Sprite boardFrame, teeNorthEastWest, sourcePower, goalHalo;
        [Header("Shared stationery")]
        public Sprite buttonArt, cardArt, panelArt, emptyStar, fullStar, lockIcon, settingsIcon;
        public Font handwriting, latinAndNumbers;
        public Color woodColor=new Color32(72,48,41,255), paperColor=new Color32(239,219,182,255),
            inkColor=new Color32(59,41,36,255), disabledInk=new Color32(59,54,50,255);
        [Range(.75f,1.25f)] public float headingScale=1, bodyScale=1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Tooltip("-1 uses the save. 0–3 overrides unlocked stage cards for display only.")]
        [Range(-1,3)] public int previewStars=-1;
        int drawnStarPreview=-2;
#endif

        void PrepareProps()
        {
            props=WorkshopProp.Defaults();
            for(int i=0;i<props.Length;i++)
            {
                string key=props[i].id;
                var configured=Array.Find(workshopProps??Array.Empty<WorkshopProp>(),p=>p!=null && p.id==key);
                if(configured!=null) props[i]=configured;
            }
            layers=(WorkshopProp[])props.Clone();
            Array.Sort(layers,(a,b)=>a.layer!=b.layer?a.layer.CompareTo(b.layer):string.CompareOrdinal(a.id,b.id));
        }

        Font LabelFont(string value)
        {
            bool latin=true;
            foreach(char c in value) if(c>127) {latin=false;break;}
            Font preferred=latin && latinAndNumbers ? latinAndNumbers : handwriting;
            if(preferred)
            {
                bool available=true;
                foreach(char c in value) if(!char.IsWhiteSpace(c) && !preferred.HasCharacter(c)){available=false;break;}
                if(available) return preferred;
            }
            return font;
        }

        void ApplySoundSetting()
        {
            soundOn=PlayerPrefs.GetInt(SoundKey,1)!=0;
            // The listener gate pauses effects and BGM without changing their configured gains.
            AudioListener.pause=!soundOn;
        }

        void Go(View next)
        {
            if(screen==View.Play && next==View.Stages && progress.State.result)
            {
                progress.State.resultSeen=true;
                progress.Save();
            }
            transitionFrame=Time.frameCount;
            if(settingsOpen && next==View.Play){
                StartCoroutine(PopupTransition(false));return;
            }
            if(screen==next){SwitchTo(next);return;}
            if(IsMenu(screen) && IsMenu(next))
            {
                StartCoroutine(MenuTransition(next));
                return;
            }
            bool longRoute=(screen==View.Main && next==View.Chapters)
                || (screen==View.Stages && next==View.Play)
                || (screen==View.Play && next==View.Chapters);
            var duration=longRoute
                ? new Vector2(Mathf.Max(1.5f,majorFade.x),Mathf.Max(1.5f,majorFade.y))
                : new Vector2(.12f,.15f);
            StartCoroutine(ScreenFade(next,duration));
        }

        static bool IsMenu(View view) => view==View.Chapters || view==View.Stages || view==View.Catalogue;

        IEnumerator MenuTransition(View next)
        {
            transitioning=true;
            bool fromTable=screen==View.Catalogue, toTable=next==View.Catalogue;
            float duration=Mathf.Max(.01f,fromTable || toTable ? catalogueSeconds : listSeconds);
            double start=Time.realtimeSinceStartupAsDouble;
            bool swapped=false;
            do
            {
                float t=Mathf.Clamp01((float)((Time.realtimeSinceStartupAsDouble-start)/duration));
                if(t>=.5f && !swapped)
                {
                    menuControls.gameObject.SetActive(false);
                    Destroy(menuControls.gameObject);
                    screen=next;
                    DrawMenuControls();
                    swapped=true;
                }
                menuControls.alpha=Mathf.SmoothStep(0,1,Mathf.Abs(2*t-1));
                if(fromTable || toTable)
                    FrameRoom(Mathf.SmoothStep(fromTable?1:0,toTable?1:0,t));
                if(t>=1) break;
                yield return null;
            } while(true);
            transitioning=false;
            transitionFrame=Time.frameCount;
        }

        void DrawMenuControls()
        {
            var holder=Box("Menu controls",0,0,720,1200);
            menuControls=holder.gameObject.AddComponent<CanvasGroup>();
            drawingParent=holder;
            if(screen==View.Chapters) DrawChapters();
            else if(screen==View.Stages) DrawStages();
            else Button("돌아가기",52,1050,180,76,Back);
            drawingParent=null;
        }

        IEnumerator ScreenFade(View next,Vector2 duration)
        {
            transitioning=true;
            curtain.gameObject.SetActive(true);
            if(duration.x>0) yield return AnimateAlpha(0,1,duration.x,null);
            curtain.canvasRenderer.SetAlpha(1);
            SwitchTo(next);
            yield return AnimateAlpha(1,0,duration.y,null);
            curtain.gameObject.SetActive(false);
            if(guide) guide.gameObject.SetActive(true);
            transitioning=false;
            transitionFrame=Time.frameCount;
        }

        IEnumerator AnimateAlpha(float from,float to,float seconds,CanvasGroup group)
        {
            double start=Time.realtimeSinceStartupAsDouble;
            float fraction;
            do {
                fraction=seconds<=0 ? 1 : Mathf.Clamp01((float)((Time.realtimeSinceStartupAsDouble-start)/seconds));
                float alpha=Mathf.SmoothStep(from,to,fraction);
                if(group) group.alpha=alpha; else curtain.canvasRenderer.SetAlpha(alpha);
                if(fraction<1) yield return null;
            } while(fraction<1);
        }

        IEnumerator PopupTransition(bool open)
        {
            transitioning=true;
            if(open){settingsOpen=true;Draw();}
            yield return AnimateAlpha(open?0:1,open?1:0,popupFade,modalGroup);
            if(!open){settingsOpen=false;Draw();}
            transitioning=false;
            transitionFrame=Time.frameCount;
        }

        // Clear modal and reveal state before drawing the destination.
        void SwitchTo(View next)
        {
            screen=next;
            settingsOpen=false;
            revealAt=0;
            Draw();
        }

        void Back()
        {
            if(transitioning || transitionFrame==Time.frameCount || preview!=null || revealAt>0) return;
            if(settingsOpen){Go(View.Play);return;}
            switch(screen)
            {
                case View.Chapters: Go(View.Main);break;
                case View.Stages: case View.Catalogue: Go(View.Chapters);break;
                case View.Play:
                    selectedChapter=progress.Board.Chapter;
                    Go(View.Stages);break;
            }
        }

        void OpenSettings()
        {
            if(progress.State.result || preview!=null) return;
            StartCoroutine(PopupTransition(true));
        }

        void Enter(int index,bool replay=false)
        {
            if(!(replay ? progress.StartStage(index) : progress.EnterStage(index))) return;
            selectedChapter=progress.Board.Chapter;
            stagePage=(progress.Board.Number-1)/CircuitBoard.DefaultStagesPerChapter;
            Go(View.Play);
        }

        static void Slice(Image image)
        {
            if(image.sprite && image.sprite.border.sqrMagnitude>0) image.type=Image.Type.Sliced;
        }

        Image Plaque(string name,float x,float y,float w,float h,bool enabled,Sprite art)
        {
            Color tint=enabled ? (art ? Color.white : paperColor) : (Color)new Color32(164,159,150,255);
            var image=Paint(name,x,y,w,h,tint,art);
            Slice(image);
            return image;
        }

        void Heading(string title)
        {
            RoomLabel(title,52,65,500,85,48,TextAnchor.MiddleLeft);
            Paint("Brass rule",52,169,616,3,Brass);
        }

        void DrawMain()
        {
            RenderRoom(true);
            touchPrompt=RoomLabel("아무 곳이나 터치하세요",155,1058,410,66,31);
        }

        // Layout coordinates stay safe-area relative, while the illustration fills the display.
        void RenderRoom(bool objects=false)
        {
            float scale=Mathf.Max(.001f,page.localScale.x);
            Vector2 extent=lastScreen/scale;
            Vector2 offset=page.anchoredPosition/scale;
            float width=extent.x, height=extent.y;
            float x=(720-width)/2-offset.x, y=(1200-height)/2+offset.y;
            if(screen==View.Play){
                x+=playArtArea.x*width; y+=playArtArea.y*height;
                width*=Mathf.Max(.01f,playArtArea.width); height*=Mathf.Max(.01f,playArtArea.height);
            }
            roomViewport=Box("Workshop viewport",x,y,width,height);
            roomViewport.gameObject.AddComponent<RectMask2D>();
            drawingParent=roomViewport;
            Sprite art=screen==View.Main && titleBackground ? titleBackground : background;
            float aspect=art ? art.rect.width/art.rect.height : 4f/3f;
            // Children use this unscaled, aspect-correct picture coordinate system.
            float w=width, h=w/aspect;
            roomPicture=Box("Workshop picture",0,0,w,h);
            roomPicture.pivot=new Vector2(0,1);
            drawingParent=roomPicture;
            if(art)
            {
                var image=Paint("Workshop image",0,0,w,h,Color.white,art);
                if(screen==View.Play && playSoftFocus) image.material=playSoftFocus;
            }
            else
            {
                var room=Box("Workshop drawing",0,0,w,h).gameObject.AddComponent<WorkshopDrawing>();
                room.shape=WorkshopDrawing.Shape.Room; room.raycastTarget=false;
            }
            if(objects)
                foreach(var prop in layers)
                    if(progress.State.props.Contains(prop.id))
                    {
                        float pw=prop.width*w;
                        float ph=prop.image ? pw*prop.image.rect.height/prop.image.rect.width : pw;
                        var slot=Box(prop.id,prop.center.x*w,prop.center.y*h,pw,ph);
                        slot.pivot=new Vector2(prop.contact.x,1-prop.contact.y);
                        slot.anchoredPosition=new Vector2(prop.center.x*w,-prop.center.y*h);
                        slot.localRotation=Quaternion.Euler(0,0,prop.angle);
                        drawingParent=slot;
                        if(prop.contactShadow>0){
                            float side=pw*.75f;
                            var shadow=Glyph(WorkshopDrawing.Shape.ContactShadow,
                                prop.contact.x*pw-side/2,prop.contact.y*ph-side/2,side);
                            shadow.color=new Color(.14f,.08f,.04f,prop.contactShadow);
                        }
                        DrawProp(prop,0,0,pw,ph);
                        drawingParent=roomPicture;
                    }
            if(screen==View.Play){
                drawingParent=roomViewport;
                Paint("Workbench shade",0,0,width,height,new Color(.13f,.08f,.06f,Mathf.Clamp01(playShade)));
            }
            tableShade=null;
            if(IsMenu(screen))
            {
                drawingParent=roomViewport;
                tableShade=Box("Table edge shade",0,0,width,height).gameObject.AddComponent<WorkshopDrawing>();
                tableShade.shape=WorkshopDrawing.Shape.TableShade;
                tableShade.raycastTarget=false;
            }
            FrameRoom(screen==View.Catalogue ? 1 : 0);
            drawingParent=null;
        }

        // Keep props aligned with the artwork as the catalogue zooms in.
        void FrameRoom(float zoom)
        {
            var viewport=roomViewport.rect.size;
            var size=roomPicture.rect.size;
            float cover=Mathf.Max(viewport.x/size.x,viewport.y/size.y);
            var crop=catalogueCrop;
            float width=Mathf.Clamp(crop.width,.05f,1), height=Mathf.Clamp(crop.height,.02f,1);
            var center=new Vector2(Mathf.Clamp(crop.center.x,width/2,1-width/2),
                Mathf.Clamp(crop.center.y,height/2,1-height/2));
            // Fit both dimensions of the chosen tabletop, even on short displays.
            float tableScale=Mathf.Min(viewport.x/(size.x*width),viewport.y/(size.y*height));
            float factor=Mathf.Lerp(cover,tableScale,zoom);
            var focus=Vector2.Lerp(new Vector2(.5f,.5f),center,zoom);
            if(screen==View.Play)
            {
                // Keep the existing lower workbench framing.
                factor=Mathf.Max(cover,viewport.y/(size.y*.68f));
                focus=new Vector2(.5f,1);
            }
            Vector2 extent=size*factor;
            float left=viewport.x/2-focus.x*extent.x, top=viewport.y/2-focus.y*extent.y;
            if(extent.x>=viewport.x) left=Mathf.Clamp(left,viewport.x-extent.x,0);
            if(extent.y>=viewport.y) top=Mathf.Clamp(top,viewport.y-extent.y,0);
            roomPicture.localScale=Vector3.one*factor;
            roomPicture.anchoredPosition=new Vector2(left,-top);
            if(tableShade)
            {
                float halfBand=height*extent.y/(viewport.y*2);
                tableShade.head=.5f-(top+center.y*extent.y)/viewport.y;
                tableShade.trail=Mathf.Clamp(halfBand,0,.5f);
                tableShade.color=new Color(.105f,.065f,.045f,zoom*.94f);
                tableShade.SetVerticesDirty();
            }
        }

        void DrawProp(WorkshopProp prop,float x,float y,float w,float h)
        {
            if(Art(prop.id,prop.image,x,y,w,h,0)) return;
            float side=Mathf.Min(w,h);
            var shape=(WorkshopDrawing.Shape)((int)WorkshopDrawing.Shape.Stand+Array.IndexOf(WorkshopProp.Keys,prop.id));
            Glyph(shape,x+(w-side)/2,y+(h-side)/2,side).name=prop.id;
        }

        void DrawChapters()
        {
            Heading("챕터 선택");
            Image index=Plaque("도감",530,58,134,76,true,buttonArt);
            Bind(index,()=>{Sound(click);Go(View.Catalogue);});
            var book=Art("Book",collection,539,75,40,40,0);
            if(book) book.color=inkColor;
            Label("도감",578,65,79,60,25,inkColor);
            for(int i=0;i<ChapterNames.Length;i++)
            {
                int chapter=i+1;
                bool open=progress.ChapterUnlocked(chapter);
                float y=221+i*149;
                var card=Plaque("Chapter "+chapter,54,y+12,612,96,open,cardArt);
                Bind(card,()=>{Sound(click);selectedChapter=chapter;stagePage=0;Go(View.Stages);},open);
                Label(chapter+"장",69,y+19,87,80,30,open?inkColor:disabledInk);
                Label(ChapterNames[i],171,y+19,285,80,32,open?inkColor:disabledInk,TextAnchor.MiddleLeft);
                string status=open?(progress.ChapterComplete(chapter)?"완료":"열림"):"미해금";
                if(!open) Lock(474,y+43,32);
                Label(status,513,y+30,123,59,21,open?inkColor:disabledInk);
            }
            Button("뒤로",54,1048,168,80,Back);
        }

        void Lock(float x,float y,float size)
        {
            if(!Art("Lock",lockIcon,x,y,size,size,0))
                Glyph(WorkshopDrawing.Shape.Lock,x,y,size).color=disabledInk;
        }

        void Stars(int filled,float x,float y,bool celebrate=false)
        {
            var earned=celebrate && filled>0 ? new RectTransform[filled] : null;
            for(int i=0;i<3;i++)
            {
                bool on=i<filled;
                var art=on?fullStar:emptyStar;
                Graphic star=Art(on?"Filled star":"Empty star",art,x+34*i,y,28,28,0);
                if(!star)
                {
                    star=Glyph(WorkshopDrawing.Shape.Star,x+34*i,y,28,on);
                    star.color=on?new Color32(144,89,28,255):disabledInk;
                }
                if(earned!=null && on)
                {
                    star.color=new Color32(255,224,102,255);
                    var outline=star.gameObject.AddComponent<Outline>();
                    outline.effectColor=new Color32(61,35,20,230);
                    outline.effectDistance=new Vector2(1.25f,-1.25f);
                    earned[i]=star.rectTransform;
                    earned[i].localScale=Vector3.one*.85f;
                }
            }
            if(earned!=null) resultStars=StartCoroutine(PulseResultStars(earned));
        }

        IEnumerator PulseResultStars(RectTransform[] earned)
        {
            while(transitioning) yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            const float delay=.10f, rise=.09f, fall=.14f;
            float elapsed;
            do
            {
                elapsed=(float)(Time.realtimeSinceStartupAsDouble-start);
                for(int i=0;i<earned.Length;i++)
                {
                    float t=elapsed-i*delay;
                    float scale=t<rise ? Mathf.SmoothStep(.85f,1.10f,t/rise)
                        : Mathf.SmoothStep(1.10f,1f,(t-rise)/fall);
                    earned[i].localScale=Vector3.one*scale;
                }
                yield return null;
            } while(elapsed<(earned.Length-1)*delay+rise+fall);
            resultStars=null;
        }

        void StopResultStars()
        {
            if(resultStars==null) return;
            StopCoroutine(resultStars);
            resultStars=null;
        }

        void DrawStages()
        {
            Heading(ChapterNames[selectedChapter-1]);
            var boards=Array.FindAll(CircuitBoard.Stages,b=>b.Chapter==selectedChapter);
            for(int i=0;i<10 && i+stagePage*10<boards.Length;i++)
            {
                var board=boards[i+stagePage*10];
                int index=Array.IndexOf(CircuitBoard.Stages,board);
                bool open=progress.Unlocked(index), done=progress.State.cleared.Contains(board.Id);
                float x=54+(i%2)*313,y=213+(i/2)*155;
                var card=Plaque("Stage "+board.Id,x,y,299,131,open,cardArt);
                Bind(card,()=>{Sound(click);Enter(index);},open);
                Label(board.Number.ToString(),x+21,y+12,89,65,40,open?inkColor:disabledInk,TextAnchor.MiddleLeft);
                if(!open) Lock(x+132,y+28,28);
                Label(done?"클리어":open?"열림":"미해금",x+162,y+14,118,54,22,open?inkColor:disabledInk);
                int stars=open?progress.Stars(board.Id):0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                drawnStarPreview=previewStars;
                if(open && previewStars>=0) stars=Mathf.Clamp(previewStars,0,3);
#endif
                Stars(stars,x+22,y+84);
            }
            Button("뒤로",54,1048,168,80,Back);
            if(boards.Length>10)
            {
                Button("이전",292,1048,160,80,()=>{stagePage--;Go(View.Stages);},null,stagePage>0);
                Button("다음",484,1048,180,80,()=>{stagePage++;Go(View.Stages);},null,(stagePage+1)*10<boards.Length);
            }
        }

        void DrawSettings()
        {
            var root=Box("Settings overlay",0,0,720,1200);
            modalGroup=root.gameObject.AddComponent<CanvasGroup>();
            drawingParent=root;
            var shield=Paint("Modal blocker",-360,-600,1440,2400,new Color(.09f,.06f,.05f,.48f));
            shield.raycastTarget=true;
            var panel=Paint("Settings panel",88,324,544,543,panelArt?Color.white:woodColor,panelArt);
            Slice(panel);
            if(panelTrim) Slice(Paint("Copper trim",94,330,532,531,Brass,panelTrim));
            Label("설정",115,349,490,76,45,inkColor);
            Button("돌아가기",145,467,430,82,()=>Go(View.Play));
            Button(soundOn?"사운드 ON":"사운드 OFF",145,574,430,82,()=>{
                PlayerPrefs.SetInt(SoundKey,soundOn?0:1);
                PlayerPrefs.Save(); ApplySoundSetting();
                transitionFrame=Time.frameCount; Draw();
            });
            Button("챕터 선택으로",145,681,430,82,()=>Go(View.Chapters));
            drawingParent=null;
        }

        void DrawResult()
        {
            bool final=progress.Index==CircuitBoard.Stages.Length-1 && progress.State.props.Count==props.Length;
            int award=Array.IndexOf(WorkshopProp.Keys,progress.State.rewardNotice);
            const float starTop=773, starCenter=starTop+14;
            bool ordinary=!final && award<0;
            if(ordinary)
            {
                float targetY=600-.01f*lastSafe.height/page.localScale.y;
                drawingParent=Box("Result content",0,targetY-starCenter,720,1200);
            }
            Paint("Restoration light",164,202,392,392,new Color(1,.8f,.42f,.58f),glow);
            if(award>=0) DrawProp(props[award],238,280,244,220);
            else Art("Restoration spark",spark,280,310,160,160,0);
            RoomLabel(final?"공방 복원 완료":"회로 복원 완료",45,600,630,87,48);
            if(award>=0) RoomLabel(props[award].displayName+" 획득",50,703,620,60,31);
            else if(final) RoomLabel("공방 소품 5 / 5",50,703,620,60,31);
            Stars(progress.ResultStars,312,starTop,ordinary);
            if(!final && progress.Index+1<CircuitBoard.Stages.Length)
                Button("다음 회로",174,830,372,79,()=>Enter(progress.Index+1));
            Button("스테이지 선택",174,927,372,79,()=>Go(View.Stages));
            Button("다시 플레이",174,1024,372,79,()=>Enter(progress.Index,true));
            drawingParent=null;
        }
    }
}
