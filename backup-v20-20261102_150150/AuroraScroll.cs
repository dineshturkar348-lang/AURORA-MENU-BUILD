using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static float[] MzScroll,MzScrollTarget;
        public static float MzScrollDown,MzScrollStart;
        public static float MzHeadChance;
        public static bool MzEnemyCounterEnabled=true;
        public static string MzChanceLabel;
        public static int MzChanceValue;
        public static void MzScrollBefore(float x,float y,float height,float content)
        {
            if(MzScroll==null||MzScroll.Length<5){MzScroll=new float[5];MzScrollTarget=new float[5];}
            int tab=MzTab;float maximum=content-height;if(maximum<0)maximum=0;var e=Event.current;
            if(MzDragMode==8&&(e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                float delta=MzPointer.y-MzScrollDown;if(Math.Abs(delta)>6)MzDragged=true;
                if(MzDragged){MzScrollTarget[tab]=Mathf.Clamp(MzScrollStart-delta,0,maximum);MzScroll[tab]=MzScrollTarget[tab];}
                if(e.type==EventType.MouseUp){MzDragMode=0;if(MzDragged||!new Rect(x,y,292,height).Contains(MzPointer))e.Use();}else e.Use();
            }
            MzScrollTarget[tab]=Mathf.Clamp(MzScrollTarget[tab],0,maximum);
            if(MzUiPaint&&MzDragMode!=8)MzScroll[tab]=MzTween(MzScroll[tab],MzScrollTarget[tab],Mathf.Clamp(Time.unscaledDeltaTime*18,0,1));
        }
        public static void MzScrollAfter(float x,float y,float height,float content)
        {
            var e=Event.current;int tab=MzTab;
            if(MzOpen&&MzDragMode==0&&e.type==EventType.MouseDown&&new Rect(x,y,292,height).Contains(MzPointer)){MzDragMode=8;MzScrollDown=MzPointer.y;MzScrollStart=MzScrollTarget[tab];MzDragged=false;e.Use();}
            float maximum=content-height;if(maximum>0){float thumb=height*height/content;MzAccent(.15f*MzOpenAnim);MzFill(x+308,y,3,height,1.5f);MzAccent(.88f*MzOpenAnim);MzFill(x+308,y+(height-thumb)*MzScroll[tab]/maximum,3,thumb,1.5f);}
        }
        public static bool MzRowVisible(float y,float height,float top,float bottom){return y>=top&&y+height<=bottom;}
        public static void MzChanceSlider(float x,float y)
        {
            float value=Mathf.Clamp(MzHeadChance,0,100);var e=Event.current;
            if(MzOpen&&e.type==EventType.MouseDown&&new Rect(x,y+25,292,27).Contains(MzPointer))MzDragMode=9;
            if(MzDragMode==9&&(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                MzHeadChance=(int)(Mathf.Clamp((MzPointer.x-x)/292,0,1)*100+.5f);MzChanceFrame=-1;if(e.type==EventType.MouseUp)MzDragMode=0;e.Use();value=MzHeadChance;
            }
            if(MzUiPaint){int rounded=(int)value;if(MzChanceLabel==null||rounded!=MzChanceValue){MzChanceValue=rounded;MzChanceLabel="SILENT  HEAD "+rounded.ToString()+"% / BODY "+(100-rounded).ToString()+"%";}MzTint(.15f,.06f,.25f,MzOpenAnim);MzText(x,y,292,MzChanceLabel);}
            float fill=292*value/100;MzTrack(x,y+36,292,fill,.36f,.74f,1);MzKnob(x+fill,y+39,.36f,.74f,1);
        }
        public static void MzGlassEspSwitch(int id,float x,float y,string label)
        {
            MzRefCard(x,y,label,MzSwitch[id],false);
            if(MzTap(x,y,314,56)){
                MzSwitch[id]=!MzSwitch[id];MzNextEsp=0;
                if(id==2&&MzSwitch[id])MzSwitch[3]=false;
                if(id==3&&MzSwitch[id])MzSwitch[2]=false;
            }
        }
        public static int MzGlassEspFeatureId(int index)
        {
            return index==0?1:index==1?10:index==2?7:index==3?4:
                index==4?5:index==5?6:index==6?2:index==7?3:index==8?8:9;
        }
        public static void MzEspList(float x,float y)
        {
            const float height=382f;
            const float rowGap=66f;
            float extra=MzLineExpanded?94f:0f;
            float content=105f+10f*rowGap+68f+extra;
            MzScrollBefore(x,y,height,content);
            float top=y,bottom=top+height,offset=MzScroll[1];
            float at=y-offset;
            if(MzRowVisible(at,56,top,bottom))MzGlassEspSwitch(0,x,at,"ESP master");
            at=y+72-offset;
            if(MzRowVisible(at,22,top,bottom)){MzTint(.73f,.74f,.76f,MzOpenAnim);MzSmall(x+7,at,250,"DRAW");}
            // Same underlying feature IDs, just reordered for reference styling.
            // IFix-safe equivalent of the 10-element feature ID array.
            // Avoid a compiled static initializer (ldtoken/RuntimeHelpers).
            // Preserve the original feature order and corresponding labels.
            string[] names={"Box ESP","Line ESP","Skeleton ESP","Name ESP","Health Bar","Distance ESP","Corner Box","3D Box","Head Marker","XYZ Axes"};
            for(int i=0;i<10;i++){
                at=y+106f+i*rowGap-offset;
                if(MzRowVisible(at,56,top,bottom))MzGlassEspSwitch(MzGlassEspFeatureId(i),x,at,names[i]);
            }
            at=y+106f+10*rowGap-offset;
            if(MzRowVisible(at,56,top,bottom)){
                MzGlassCard(x,at,314,56,false);
                MzTint(.97f,.97f,.98f,MzOpenAnim);MzText(x+20,at+14,178,"Line start");
                MzTint(.97f,.97f,.98f,MzOpenAnim);
                MzCenter(x+205,at+14,100,28,MzLineOrigin==2?"Top":MzLineOrigin==1?"Centre":"Bottom");
                if(MzTap(x,at,314,56))MzLineExpanded=!MzLineExpanded;
            }
            if(MzLineExpanded){
                for(int i=0;i<3;i++){
                    at=y+106f+10*rowGap+61f+i*31-offset;
                    if(!MzRowVisible(at,28,top,bottom))continue;
                    MzGlassCard(x+12,at,287,28,MzLineOrigin==i);
                    MzTint(.95f,.95f,.96f,MzOpenAnim);
                    MzText(x+25,at,170,i==0?"Bottom":i==1?"Centre":"Top");
                    if(MzTap(x+12,at,287,28)){MzLineOrigin=i;MzLineExpanded=false;MzNextEsp=0;}
                }
            }
            MzScrollAfter(x,y,height,content);
        }
        public static void MzAimList(float x,float y)
        {
            const float height=312,content=420;MzScrollBefore(x,y,height,content);float top=y,bottom=y+height,offset=MzScroll[0];
            for(int i=0;i<3;i++){float row=y+i*44-offset;if(MzRowVisible(row,40,top,bottom))MzAimChoice(i+1,x,row,i==0?"AIM HEAD":i==1?"AIM NECK":"AIM SILENT");}
            for(int i=0;i<2;i++){float row=y+132+i*44-offset;if(MzRowVisible(row,40,top,bottom))MzToggle(13+i,x,row,i==0?"FOV CIRCLE":"AIM TARGET LINE");}
            float fov=y+228-offset;if(MzRowVisible(fov,56,top,bottom))MzSlider(x,fov,"FOV SIZE",true);
            float range=y+292-offset;if(MzRowVisible(range,56,top,bottom))MzSlider(x,range,"AIM RANGE",false);
            MzScrollAfter(x,y,height,content);
        }
    }
}
