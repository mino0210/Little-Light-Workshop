using UnityEngine;
using UnityEngine.UI;

namespace CircuitFlow
{
    // Replace the workshop silhouette or an entire circuit face with a sprite in the scene inspector.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorkshopDrawing : MaskableGraphic
    {
        public enum Shape { Sparrow, Circuit, Ring, Supply, Target, Plate, Turtle, Butterfly, Waterer, Owl, HintTrace, Room, Stand, Cage, Dome, Orrery, MusicBox, Star, Lock, Gear, ContactShadow, TableShade }
        public Shape shape;
        // Coordinates and distances are relative to one board width.
        public Vector2[] path;
        public float head, trail, stroke, pathLength;
        static readonly Vector2[] PortEnds={Vector2.up,Vector2.right,Vector2.down,Vector2.left};
        public int ports;
        public bool live;
        public bool locked;
        static readonly Color32 Brass = new Color32(198,154,83,255);
        static readonly Color32 Ivory = new Color32(242,230,204,255);
        static readonly Color32 Gold = new Color32(255,214,120,255);
        static readonly Color32 Shadow = new Color32(57,38,31,255);
        static readonly Color32 Patina = new Color32(109,139,125,255);
        VertexHelper mesh;

        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        // Build the selected glyph in local UI coordinates.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            float unit = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height);
            switch (shape)
            {
                case Shape.TableShade:
                    // Keep the selected band clear; darken the same illustration beyond it.
                    float fadeEdge=Mathf.Min(.5f,trail+.105f);
                    ShadeRow(-.5f,1); ShadeRow(head-fadeEdge,1); ShadeRow(head-trail,0);
                    ShadeRow(head+trail,0); ShadeRow(head+fadeEdge,1); ShadeRow(.5f,1);
                    return;
                case Shape.Room:
                    Room();
                    break;
                case Shape.Stand:
                    Line(new Vector2(0,-.36f),new Vector2(0,.2f),.07f,Brass);
                    Tri(-.35f,.04f,0,.44f,.35f,.04f,Ivory);
                    Oval(0,-.38f,.30f,.055f,Brass);
                    break;
                case Shape.Cage:
                    Ring(0,.08f,.34f,.036f,Brass);
                    for(int i=-1;i<=1;i++) Line(new Vector2(i*.18f,.30f),new Vector2(i*.18f,-.28f),.026f,Brass);
                    Oval(0,-.29f,.35f,.07f,Ivory);
                    Oval(0,-.09f,.14f,.085f,Patina);
                    break;
                case Shape.Dome:
                    Ring(0,.02f,.34f,.03f,Ivory);
                    Oval(-.10f,.05f,.1f,.17f,Brass); Oval(.10f,.05f,.1f,.17f,Brass);
                    Oval(0,-.32f,.39f,.065f,Patina);
                    break;
                case Shape.Orrery:
                    Ring(0,.08f,.28f,.025f,Brass); Disc(0,.08f,.105f,Ivory);
                    Disc(.24f,.23f,.07f,Patina); Disc(-.25f,-.04f,.045f,Gold);
                    Line(new Vector2(0,-.2f),new Vector2(0,-.35f),.045f,Brass);
                    Oval(0,-.37f,.25f,.055f,Brass); break;
                case Shape.MusicBox:
                    Quad(-.38f,-.28f,.38f,.08f,Brass);
                    Tri(-.38f,.11f,-.23f,.38f,.38f,.11f,Ivory);
                    Disc(0,-.10f,.06f,Shadow); break;
                case Shape.Lock:
                    Ring(0,.12f,.22f,.06f,color);
                    Quad(-.30f,-.32f,.30f,.08f,color); break;
                case Shape.Gear:
                    for(int i=0;i<8;i++){var d=Polar(i*Mathf.PI/4);Line(d*.27f,d*.43f,.115f,color);}
                    Ring(0,0,.34f,.15f,color);break;
                case Shape.ContactShadow:
                    Color edge=color;
                    edge.a*=.28f;
                    Oval(0,0,.46f,.08f,edge);
                    Oval(0,0,.37f,.055f,edge);
                    Oval(0,0,.27f,.034f,color);
                    break;
                case Shape.Star:
                    for(int i=0;i<10;i++)
                    {
                        float a=Mathf.PI/2+i*Mathf.PI/5,b=a+Mathf.PI/5;
                        Vector2 p=Polar(a)*(i%2==0?.45f:.20f),q=Polar(b)*(i%2==0?.20f:.45f);
                        if(live) Triangle(Vector2.zero,p,q,color);
                        else Line(p,q,.055f,color);
                    }
                    break;
                case Shape.HintTrace:
                    float distance = 0;
                    for (int i=1; path!=null && i<path.Length; i++)
                    {
                        Vector2 a=path[i-1], b=path[i];
                        float length=Vector2.Distance(a,b);
                        float start=Mathf.Max(0,head-trail-distance), stop=Mathf.Min(length,head-distance);
                        if (stop>start)
                            Line(Vector2.Lerp(a,b,start/length),Vector2.Lerp(a,b,stop/length),stroke,color);
                        distance+=length;
                    }
                    break;
                case Shape.Turtle:
                    Oval(0,-.02f,.34f,.19f,Patina); Disc(.32f,.03f,.09f,Ivory);
                    Disc(-.2f,-.19f,.06f,Brass); Disc(.16f,-.19f,.06f,Brass); break;
                case Shape.Butterfly:
                    Oval(-.19f,.10f,.16f,.22f,Brass); Oval(.19f,.10f,.16f,.22f,Brass);
                    Disc(-.13f,-.15f,.13f,Ivory); Disc(.13f,-.15f,.13f,Ivory);
                    Oval(0,0,.035f,.22f,Shadow); break;
                case Shape.Waterer:
                    Ring(.2f,.07f,.17f,.05f,Brass); Oval(0,-.06f,.21f,.2f,Patina);
                    Tri(-.12f,-.05f,-.4f,.18f,-.20f,-.15f,Ivory); break;
                case Shape.Owl:
                    Oval(0,0,.24f,.33f,Patina);
                    Disc(-.10f,.1f,.1f,Ivory); Disc(.10f,.1f,.1f,Ivory);
                    Disc(-.10f,.1f,.045f,Shadow); Disc(.10f,.1f,.045f,Shadow);
                    Tri(-.055f,0,.055f,0,0,-.09f,Brass); break;
                case Shape.Circuit:
                    Color metal = live ? Gold : new Color32(198,141,99,255);
                    for (int d = 0; d < 4; d++)
                    {
                        if ((ports & (1 << d)) == 0) continue;
                        Vector2 end = PortEnds[d] * .5f;
                        Line(Vector2.zero, end, .112f, Shadow);
                        Line(Vector2.zero, end, .065f, metal);
                    }
                    Oval(0,0,.096f,.096f,Shadow,16);
                    Oval(0,0,.066f,.066f,metal,16);
                    Oval(0,0,.028f,.028f,locked ? Shadow : Ivory,12);
                    if (locked) { Disc(-.37f,.37f,.025f,Brass); Disc(.37f,-.37f,.025f,Brass); }
                    break;
                case Shape.Ring: Ring(0,0,.46f,.022f,color); break;
                case Shape.Supply:
                    Disc(0,0,.46f,Brass);
                    Tri(-.04f,.33f,-.24f,-.04f,.07f,.01f,Shadow);
                    Tri(.04f,-.33f,.24f,.04f,-.07f,-.01f,Shadow);
                    break;
                case Shape.Target:
                    Disc(0,.07f,.31f,live ? Gold : Shadow);
                    Ring(0,.07f,.32f,.055f,live ? Ivory : Brass);
                    Line(new Vector2(-.13f,-.24f),new Vector2(.13f,-.24f),.085f,Brass);
                    Line(new Vector2(-.08f,-.35f),new Vector2(.08f,-.35f),.05f,Brass);
                    break;
                case Shape.Plate:
                    Ring(0,0,.47f,.006f,Patina);
                    Ring(0,0,.445f,.003f,Brass);
                    for(int i=0;i<12;i++)
                    {
                        Vector2 dir = Polar(i*Mathf.PI/6);
                        Line(dir*.427f,dir*.45f,.007f,Brass);
                    }
                    break;
                case Shape.Sparrow:
                    // Tail feathers, feet, enamel body, brass wing and glass eye.
                    Tri(-.13f,-.04f,-.48f,.17f,-.35f,-.08f,Brass);
                    Tri(-.14f,-.08f,-.46f,.06f,-.32f,-.15f,Ivory);
                    Line(new Vector2(-.06f,-.10f),new Vector2(-.10f,-.28f),.025f,Brass);
                    Line(new Vector2(.09f,-.10f),new Vector2(.06f,-.28f),.025f,Brass);
                    Line(new Vector2(-.16f,-.29f),new Vector2(.16f,-.29f),.018f,Brass);
                    Oval(0,-.014f,.27f,.18f,Ivory);
                    Disc(.185f,.135f,.13f,Ivory);
                    Tri(.294f,.17f,.432f,.112f,.29f,.096f,Brass);
                    Oval(-.056f,.005f,.159f,.103f,Brass);
                    Ring(-.055f,.004f,.067f,.015f,Shadow);
                    Disc(-.055f,.004f,.02f,Ivory);
                    Disc(.222f,.158f,.038f,Shadow);
                    Disc(.228f,.168f,.012f,live ? Gold : Ivory);
                    break;
            }

            // Geometry is authored in centered, normalized coordinates.
            var vertex = new UIVertex();
            for (int i=0; i<mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex,i);
                vertex.position = shape==Shape.Room ? Vector3.Scale(vertex.position,rectTransform.rect.size) : vertex.position*unit;
                vertex.position += (Vector3)rectTransform.rect.center;
                mesh.SetUIVertex(vertex,i);
            }
        }

        void ShadeRow(float y,float opacity)
        {
            var r=rectTransform.rect;
            y=Mathf.Clamp(y,-.5f,.5f);
            var tint=color; tint.a*=opacity;
            int i=mesh.currentVertCount;
            mesh.AddVert(new Vector2(r.xMin,r.center.y+y*r.height),tint,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax,r.center.y+y*r.height),tint,Vector2.zero);
            if(i>=2){mesh.AddTriangle(i-2,i,i-1);mesh.AddTriangle(i-1,i,i+1);}
        }

        void Quad(float x0,float y0,float x1,float y1,Color32 tint)
        {
            Tri(x0,y0,x0,y1,x1,y1,tint);
            Tri(x0,y0,x1,y1,x1,y0,tint);
        }

        void Room()
        {
            Color32 wall=new Color32(160,113,77,255), wood=new Color32(99,64,48,255);
            Color32 edge=new Color32(72,48,41,255), daylight=new Color32(151,172,155,255);
            Quad(-.5f,-.5f,.5f,.5f,wall);
            for(int i=1;i<12;i++) {float x=i/12f-.5f;Quad(x,-.2f,x+.002f,.5f,wood);}
            Quad(-.48f,.45f,.48f,.49f,edge);
            Quad(-.29f,-.02f,.12f,.40f,wood);
            Quad(-.275f,0,.105f,.38f,daylight);
            Disc(-.16f,.26f,.044f,Ivory);
            Tri(-.275f,.02f,-.14f,.15f,.05f,.02f,Patina);
            Tri(-.17f,.01f,0,.17f,.105f,.01f,Patina);
            Quad(-.096f,0,-.08f,.38f,wood);
            Quad(-.275f,.18f,.105f,.193f,wood);
            Quad(-.32f,-.035f,.15f,-.008f,edge);
            Quad(.16f,.046f,.46f,.082f,wood);
            Quad(.19f,-.005f,.215f,.05f,edge); Quad(.41f,-.005f,.435f,.05f,edge);
            Quad(-.5f,-.5f,.5f,-.25f,wood);
            Quad(-.46f,-.34f,-.42f,-.49f,edge); Quad(.42f,-.34f,.46f,-.49f,edge);
            Quad(-.49f,-.32f,.49f,-.20f,edge);
            Quad(-.49f,-.235f,.49f,-.20f,Brass);
            Quad(-.36f,-.47f,.36f,-.325f,wood);
            for(int i=0;i<3;i++){float x=-.34f+i*.23f;Quad(x,-.45f,x+.21f,-.345f,edge);Quad(x+.075f,-.38f,x+.135f,-.368f,Brass);}
        }

        static Vector2 Polar(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color32 tint)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,tint,Vector2.zero);
            mesh.AddVert(b,tint,Vector2.zero);
            mesh.AddVert(c,tint,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
        }
        void Tri(float ax,float ay,float bx,float by,float cx,float cy,Color32 tint) =>
            Triangle(new Vector2(ax,ay),new Vector2(bx,by),new Vector2(cx,cy),tint);
        void Line(Vector2 a,Vector2 b,float width,Color32 tint)
        {
            Vector2 n=Vector2.Perpendicular(b-a).normalized * (width/2);
            Triangle(a+n,b+n,b-n,tint);
            Triangle(a+n,b-n,a-n,tint);
        }
        void Ring(float x,float y,float radius,float width,Color32 tint)
        {
            Vector2 center=new Vector2(x,y);
            for(int i=0;i<64;i++)
            {
                Vector2 a=Polar(i*Mathf.PI/32), b=Polar((i+1)*Mathf.PI/32);
                Vector2 outerA=center+a*radius, outerB=center+b*radius;
                Vector2 innerA=center+a*(radius-width), innerB=center+b*(radius-width);
                Triangle(outerA,outerB,innerA,tint);
                Triangle(innerA,outerB,innerB,tint);
            }
        }
        void Disc(float x,float y,float r,Color32 tint) => Oval(x,y,r,r,tint);
        void Oval(float x,float y,float w,float h,Color32 tint,int segments=48)
        {
            Vector2 center=new Vector2(x,y), size=new Vector2(w,h);
            float step=2*Mathf.PI/segments;
            for(int i=0;i<segments;i++)
                Triangle(center,center+Polar(i*step)*size,center+Polar((i+1)*step)*size,tint);
        }
    }
}
