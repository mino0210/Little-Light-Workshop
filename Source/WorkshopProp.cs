using System;
using UnityEngine;

namespace CircuitFlow
{
    [Serializable]
    public sealed class WorkshopProp
    {
        // Stable reward keys are independent of editable names and illustration order.
        public static readonly string[] Keys = {"brass-stand","sparrow-cage","butterfly-dome","celestial-model","music-box"};
        public string id, displayName;
        [TextArea] public string description;
        public Sprite image;
        public Vector2 center, contact;
        public float width, angle;
        [Range(0,.3f)] public float contactShadow;
        public int layer;

        public static WorkshopProp[] Defaults() => new[]{
            new WorkshopProp {id=Keys[0], displayName="황동 회중시계", description="황동 뚜껑 안에 공방의 시간을 간직한 시계.", center=new Vector2(0.495f,0.790f), width=0.083f, contact=new Vector2(0.55f,0.95f), layer=1},
            new WorkshopProp {id=Keys[1], displayName="진공관 램프", description="작업대 가장자리를 비추는 작은 진공관.", center=new Vector2(0.565f,0.761f), width=0.058f, contact=new Vector2(0.63f,0.97f), layer=3},
            new WorkshopProp {id=Keys[2], displayName="태엽 오르골", description="작은 손잡이를 돌리면 태엽이 노래한다.", center=new Vector2(0.728f,0.758f), width=0.093f, contact=new Vector2(0.49f,0.97f), layer=4},
            new WorkshopProp {id=Keys[3], displayName="미니어처 증기 기관차", description="손바닥 위에 올라오는 황동 증기 기관차.", center=new Vector2(0.631f,0.817f), width=0.123f, contact=new Vector2(0.51f,0.9f), layer=5},
            new WorkshopProp {id=Keys[4], displayName="아날로그 전압계", description="바늘의 작은 움직임으로 전압을 읽는다.", center=new Vector2(0.823f,0.729f), width=0.069f, contact=new Vector2(0.5f,0.98f), layer=2}
        };
    }
}
