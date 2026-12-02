using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static bool MzAimNeck;
        public static int MzTargetPart; // 0 head, 1 neck, 2 body
        public static bool MzPartExpanded;
        public static float[] MzAimChoiceAnim;
        public static int MzAimMode(){return MzSwitch==null?0:MzSwitch[12]?3:MzSwitch[11]?(MzAimNeck?2:1):0;}
        public static void MzSelectAim(int mode)
        {
            if(MzSwitch==null||mode<0||mode>3)return;
            MzResetAim();if(mode==2){MzTargetPart=1;MzAimNeck=true;}else MzAimNeck=MzTargetPart==1;MzSwitch[11]=mode==1||mode==2;MzSwitch[12]=mode==3;
        }
        public static void MzAimChoice(int mode,float x,float y,string title)
        {
            if(MzAimChoiceAnim==null)MzAimChoiceAnim=new float[3];
            bool selected=MzAimMode()==mode;int index=mode-1;
            if(MzUiPaint)MzAimChoiceAnim[index]=MzTween(MzAimChoiceAnim[index],selected?1:0,Mathf.Clamp(Time.unscaledDeltaTime*16,0,1));
            float a=MzAimChoiceAnim[index],o=MzOpenAnim;
            MzTint(.12f,.10f,.22f,.96f*o);MzFill(x,y,292,40,10);
            MzTint(.55f,.18f,.88f,(.30f+.65f*a)*o);MzFill(x,y,3,40,1.5f);
            MzTint(.90f,.90f,.95f,o);MzText(x+10,y+8,196,title);
            MzTint(.22f,.20f,.34f,o);MzFill(x+252,y+10,20,20,4);
            MzTint(.16f,.14f,.26f,o);MzFill(x+253,y+11,18,18,4);
            if(a>.01f){MzTint(1,.84f,.10f,a*o);MzFill(x+254,y+12,16,16,3);MzTint(.10f,.08f,.18f,a*o);for(int i=0;i<3;i++)MzFill(x+256+i,y+18+i,2,2,0);for(int i=0;i<7;i++)MzFill(x+259+i,y+21-i,2,2,0);}
            if(MzTap(x,y,292,40))MzSelectAim(selected?0:mode);
        }
    }
}
