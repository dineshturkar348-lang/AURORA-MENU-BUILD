using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static int MzControlId;
        public static bool MzPointerCaptured,MzPressValid;
        public static float MzPressX,MzPressY;
        // AURORA V19.1: three-finger, three-tap menu gesture for legacy IFix builds.
        // Reflection avoids a compile-time dependency on InputLegacyModule.
        public static System.Reflection.MethodInfo MzTouchCountMethod,MzTouchGetMethod,MzTouchPhaseMethod;
        public static bool MzTouchApiChecked;
        public static void MzSetMenuMode(int mode)
        {
            MzMenuMode=mode==0?0:1;MzGestureTapCount=0;MzGestureHeld=false;
            try{PlayerPrefs.SetString("Aurora.MenuMode",MzMenuMode==0?"0":"1");}catch(Exception){}
        }
        public static void MzMenuGestureTick()
        {
            if(MzMenuMode!=0)return;
            try{
                if(!MzTouchApiChecked){
                    MzTouchApiChecked=true;
                    Type input=Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule",false);
                    if(input==null)input=Type.GetType("UnityEngine.Input, UnityEngine.CoreModule",false);
                    Type touch=Type.GetType("UnityEngine.Touch, UnityEngine.InputLegacyModule",false);
                    if(touch==null)touch=Type.GetType("UnityEngine.Touch, UnityEngine.CoreModule",false);
                    if(input!=null){
                        MzTouchCountMethod=input.GetMethod("get_touchCount",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                        MzTouchGetMethod=input.GetMethod("GetTouch",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                    }
                    if(touch!=null)MzTouchPhaseMethod=touch.GetMethod("get_phase",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance);
                }
                if(MzTouchCountMethod==null||MzTouchGetMethod==null||MzTouchPhaseMethod==null)return;
                int count=Convert.ToInt32(MzTouchCountMethod.Invoke(null,null));
                if(count>=3){
                    bool began=false;
                    for(int i=0;i<count;i++){
                        object touch=MzTouchGetMethod.Invoke(null,new object[]{i});
                        if(touch!=null&&Convert.ToInt32(MzTouchPhaseMethod.Invoke(touch,null))==0){began=true;break;}
                    }
                    if(!MzGestureHeld&&began){
                        float now=Time.realtimeSinceStartup;
                        if(now-MzGestureLast>.9f)MzGestureTapCount=0;
                        MzGestureHeld=true;MzGestureLast=now;MzGestureTapCount++;
                        if(MzGestureTapCount>=3){MzOpen=!MzOpen;MzGestureTapCount=0;MzGestureHeld=false;MzDragMode=0;}
                    }
                }else MzGestureHeld=false;
            }catch(Exception){MzGestureHeld=false;}
        }
        public static bool MzBeginPointer(EventType type)
        {
            if(type==EventType.Repaint)return true;
            // While open, the menu is a modal IMGUI surface: consume pointer
            // events even outside the panel so they do not reach underlying
            // IMGUI controls. Only presses inside the panel can trigger rows.
            bool modal=MzOpen;
            if(type==EventType.MouseDown){
                if(MzPointerCaptured)MzReleasePointer();
                bool panel=modal&&new Rect(MzPanelX,MzPanelY,800,500).Contains(MzPointer);
                bool badge=MzMenuMode==1&&new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(MzPointer);
                // Do not make the whole screen modal. A press outside the menu
                // must continue to the game/other UI instead of freezing touch.
                if(!panel&&!badge)return false;
                int owner=GUIUtility.hotControl;
                if(!modal&&owner!=0&&owner!=MzControlId)return false;
                GUIUtility.hotControl=MzControlId;
                MzPointerCaptured=true;MzPressValid=panel||(!modal&&badge);
                MzPressX=MzPointer.x;MzPressY=MzPointer.y;MzDragged=false;
                return true;
            }
            if(!MzPointerCaptured){
                // Consume unmatched drags/releases while the modal UI is open,
                // without ever treating them as a new click on a menu control.
                if(!modal)return false;
                GUIUtility.hotControl=MzControlId;MzPointerCaptured=true;
                MzPressValid=false;MzDragged=false;
                return true;
            }
            if(GUIUtility.hotControl!=MzControlId){
                if(modal)GUIUtility.hotControl=MzControlId;
                else {MzPointerCaptured=false;MzPressValid=false;MzDragMode=0;return false;}
            }
            return true;
        }
        public static void MzReleasePointer()
        {
            try{if(MzPointerCaptured&&GUIUtility.hotControl==MzControlId)GUIUtility.hotControl=0;}catch(Exception){}
            MzPointerCaptured=false;MzPressValid=false;MzDragMode=0;MzDragged=false;
        }
        public static void MzFinishPointer(bool release,bool pointer)
        {
            // Only individual controls consume their own events. Do not consume the
            // entire pointer stream here; this was causing the right side of the
            // screen to feel frozen while the menu was open.
            if(release)MzReleasePointer();
        }
        public static GUIStyle MzBadgeStyle;
        public static void MzBadge()
        {
            if(!MzUiPaint)return;
            float x=MzBubbleX,y=MzBubbleY;MzBadgeImageInit();
            float pressed=MzPointerCaptured&&MzDragMode==1?2:0;
            MzTint(0,0,0,.28f);MzFill(x+6,y+8,76,76,38);
            Texture2D btnTex=MzTexLogo??MzBadgeTexture;
            if(btnTex!=null){
                MzTint(1,1,1,1);GUI.DrawTexture(new Rect(x+6+pressed,y+6+pressed,76-pressed*2,76-pressed*2),btnTex,ScaleMode.StretchToFill,true,0,new Color(1,1,1,1),0,38);
            }else{
                MzTint(.06f,.03f,.12f,.96f);MzFill(x+6,y+6,76,76,38);
                MzTint(.55f,.18f,.88f,.30f);MzFill(x+8,y+8,72,72,36);
                if(MzBadgeStyle==null){var style=new GUIStyle();style.fontSize=17;style.alignment=TextAnchor.MiddleCenter;style.normal.textColor=new Color(1,1,1,1);MzBadgeStyle=style;}
                MzTint(.85f,.55f,1,1);GUI.Label(new Rect(x+6,y+6,76,76),"A",MzBadgeStyle);
            }
            bool live=MzAuthorized();MzTint(live?.66f:.72f,live?.12f:.72f,live?.18f:.74f,.95f);
            MzFill(x+69,y+69,7,7,3.5f);
        }
    }
}
