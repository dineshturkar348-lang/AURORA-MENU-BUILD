using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool:Component
    {
        // VM-owned state; player movement and the game's shared GUI skin stay separate.
        public static bool MzInitialized,MzOpen,MzDragged,MzDrawingEsp,MzActivationScreen;
        public static GameObject MzDriver;
        public static int MzDrawBudget;
        public static bool MzUiPaint;
        public static Texture2D MzUiWhite;
        public static Matrix4x4 MzUiMatrix;
        public static float MzUiMatrixScale;
        public static string[] MzSliderTitles,MzSliderText;
        public static int[] MzSliderValues;
        public static float MzTabAnim;
        public static float MzBubbleX,MzBubbleY,MzPanelX,MzPanelY,MzOpenAnim,MzDragDX,MzDragDY,MzDownX,MzDownY,MzFov,MzRange,MzScale;
        public static int MzDragMode,MzTab,MzEspPage,MzLineOrigin,MzMenuMode,MzGestureTapCount;
        public static Vector2 MzPointer;
        public static GUIStyle MzLabelStyle,MzCenterStyle,MzWrapStyle;
        public static float MzGestureLast;
        public static bool MzGestureHeld,MzLineExpanded;
        public static bool[] MzSwitch;
        public static float[] MzSwitchAnim;
        // ESP, box, corners, 3D, name, health, distance, skeleton, head, XYZ, line,
        // aim head on fire, silent on fire, FOV circle, aim target line.
        public static void MzEnsure()
        {
            MzRemoveLocalConfig();
            try {
                if(!MzInitialized){MzUiPaint=true;MzSliderTitles=new string[2];MzSliderText=new string[2];MzSliderValues=new int[2];MzSwitch=new bool[16];MzSwitchAnim=new float[16];MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[2]=false;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[13]=true;MzSwitch[2]=false;MzSwitch[3]=false;MzSwitch[8]=false;MzSwitch[9]=false;MzAimkillEnabled=false;MzRunSpeedX5Enabled=false;MzFov=150;MzRange=150;MzEspRange=150;try{int r;if(Int32.TryParse(PlayerPrefs.GetString("Aurora.ESP.Range.V1","150"),out r))MzEspRange=Mathf.Clamp(r,30,500);}catch(Exception){}MzHeadChance=100;MzBubbleX=24;MzBubbleY=96;MzPanelX=120;MzPanelY=16;MzActivationScreen=false;MzOpen=false;MzInitialized=true;MzAppearanceInit();try{MzMenuMode=PlayerPrefs.GetString("Aurora.MenuMode","1")=="0"?0:1;}catch(Exception){MzMenuMode=1;}MzTabIconInit();try{MzLicenseInit();}catch(Exception){MzLicenseMessage="Lỗi khởi tạo khóa. Thử nhập lại";}}
                if(MzDriver!=null)return;var g=GameObject.Find("__aurora_driver");if(g==null)g=new GameObject("__aurora_driver");if(g.GetComponent(typeof(SceneEditBoxSelectTool))==null)g.AddComponent(typeof(SceneEditBoxSelectTool));UnityEngine.Object.DontDestroyOnLoad(g);MzDriver=g;MzMainThread=System.Threading.Thread.CurrentThread.ManagedThreadId;MzAimFrame=-1;MzSilentFrame=-1;
            }catch(Exception){}
        }
        // IEEE comparisons reject NaN and both infinities without reflected
        // Single.IsNaN/IsInfinity calls for every coordinate and line segment.
        public static bool MzFinite(float f){return f>=Single.MinValue&&f<=Single.MaxValue;}
        public static bool MzPoint(Vector3 p){return MzFinite(p.x)&&MzFinite(p.y)&&MzFinite(p.z);}
        public static void MzTint(float r,float g,float b,float a){if(MzBuilding)MzBatchColor=new Color(r,g,b,a);else if(MzUiPaint)GUI.color=new Color(r,g,b,a);}
        public static float MzTween(float value,float target,float t){float difference=value-target;return difference>-.001f&&difference<.001f?target:Mathf.Lerp(value,target,t); }
        public static void MzFill(float x,float y,float w,float h,float radius)
        {
            if(!MzFinite(x)||!MzFinite(y)||!MzFinite(w)||!MzFinite(h)||w<=0||h<=0)return;
            if(MzBuilding){if(MzBatchReady){MzQuadXY(x,y,x+w,y,x+w,y+h,x,y+h);return;}MzCommand(new Rect(x,y,w,h),Matrix4x4.identity,false,null,MzWhite);return;}
            if(!MzUiPaint)return;
            if(MzUiWhite==null)MzUiWhite=Texture2D.whiteTexture;
            // Rounded DrawTexture uses its explicit color.
            var tint=GUI.color;try{GUI.color=new Color(1,1,1,1);GUI.DrawTexture(new Rect(x,y,w,h),MzUiWhite,ScaleMode.StretchToFill,true,0,tint,0,radius);}finally{GUI.color=tint;}
        }
        public static void MzStyles()
        {
            if(MzLabelStyle!=null)return;
            var label=new GUIStyle();label.fontSize=17;label.wordWrap=false;label.alignment=TextAnchor.MiddleLeft;label.normal.textColor=new Color(1,1,1,1);
            var center=new GUIStyle();center.fontSize=15;center.wordWrap=false;center.alignment=TextAnchor.MiddleCenter;center.normal.textColor=new Color(1,1,1,1);
            var wrap=new GUIStyle();wrap.fontSize=16;wrap.wordWrap=true;wrap.alignment=TextAnchor.UpperLeft;wrap.normal.textColor=new Color(1,1,1,1);
            MzCenterStyle=center;MzWrapStyle=wrap;MzLabelStyle=label;
        }
        public static void MzText(float x,float y,float w,string s){if(MzBuilding){MzCommand(new Rect(x,y,w,28),Matrix4x4.identity,false,s,null);return;}if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,28),MzUiText(s),MzLabelStyle);}
        public static void MzCenter(float x,float y,float w,float h,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,h),MzUiText(s),MzCenterStyle);}
        public static void MzMessage(float x,float y,float w,float h,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,h),MzUiText(s),MzWrapStyle);}
        public static void MzLine(float ax,float ay,float bx,float by,float width)
        {
            if(!MzFinite(ax)||!MzFinite(ay)||!MzFinite(bx)||!MzFinite(by)||!MzFinite(width)||width<=0)return;
            int screenWidth=MzBuilding?MzEspWidth:Screen.width,screenHeight=MzBuilding?MzEspHeight:Screen.height;if((ax<0&&bx<0)||(ax>screenWidth&&bx>screenWidth)||(ay<0&&by<0)||(ay>screenHeight&&by>screenHeight))return;
            float dx=bx-ax,dy=by-ay,length=dy==0?(dx<0?-dx:dx):dx==0?(dy<0?-dy:dy):Mathf.Sqrt(dx*dx+dy*dy);if(!MzFinite(length)||length<.5f||length>screenWidth*3)return;
            if(MzBuilding&&MzBatchReady){
                if(dy==0||dx==0){float x=dy==0?(ax<bx?ax:bx)-width*.5f:ax-width*.5f,y=dy==0?ay-width*.5f:(ay<by?ay:by)-width*.5f,w=dy==0?length+width:width,h=dy==0?width:length+width;MzQuadXY(x,y,x+w,y,x+w,y+h,x,y+h);return;}
                float ux=dx/length,uy=dy/length,half=width*.5f,sx=ax-ux*half,sy=ay-uy*half,ex=bx+ux*half,ey=by+uy*half,nx=-uy*half,ny=ux*half;MzQuadXY(sx-nx,sy-ny,ex-nx,ey-ny,ex+nx,ey+ny,sx+nx,sy+ny);return;}
            Rect rect;Matrix4x4 lineMatrix=Matrix4x4.identity;bool rotated=false;
            // Axis-aligned edges need no matrix calls. Extend both ends by half the
            // stroke so every shared endpoint overlaps instead of leaving a seam.
            if(dy==0)rect=new Rect((ax<bx?ax:bx)-width*.5f,ay-width*.5f,length+width,width);
            else if(dx==0)rect=new Rect(ax-width*.5f,(ay<by?ay:by)-width*.5f,width,length+width);
            else {rotated=true;lineMatrix=Matrix4x4.TRS(new Vector3(ax,ay,0),Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*57.29578f),new Vector3(1,1,1));rect=new Rect(-width*.5f,-width*.5f,length+width,width);}
            if(MzBuilding){MzCommand(rect,lineMatrix,rotated,null,MzWhite);return;}
            var old=GUI.matrix;try{if(rotated)GUI.matrix=lineMatrix;GUI.DrawTexture(rect,Texture2D.whiteTexture);}finally{if(rotated)GUI.matrix=old;}
        }
        public static void MzCircle(float cx,float cy,float radius,float width)
        {
            if(!MzFinite(cx)||!MzFinite(cy)||!MzFinite(radius)||radius<=0||radius>Screen.width)return;
            if(MzRing==null||MzHeadRing==null)MzRendererInit();var texture=radius<=12?MzHeadRing:MzRing;float correction=radius<=12?16f/14f:128f/126f;float extent=radius*correction;var rect=new Rect(cx-extent,cy-extent,extent*2,extent*2);
            if(MzBuilding){MzCommand(rect,Matrix4x4.identity,false,null,texture);return;}GUI.DrawTexture(rect,texture);
        }
        public static void MzLayout()
        {
            MzScale=Mathf.Clamp(Screen.height/720f*1.35f,.75f,3);float fitH=Screen.height/456f,fitW=Screen.width/398f;if(MzScale>fitH)MzScale=fitH;if(MzScale>fitW)MzScale=fitW;
            // Capture raw input before the draw matrix; convert exactly once.
            var p=Event.current.mousePosition;MzPointer=new Vector2(p.x/MzScale,p.y/MzScale);
            float width=Screen.width/MzScale,height=Screen.height/MzScale;MzPanelX=Mathf.Clamp(MzPanelX,4,width-464);MzPanelY=Mathf.Clamp(MzPanelY,4,height-504);MzBubbleX=Mathf.Clamp(MzBubbleX,4,width-92);MzBubbleY=Mathf.Clamp(MzBubbleY,4,height-92);
        }
        public static bool MzTap(float x,float y,float w,float h){var e=Event.current;if(!MzOpen||!MzPressValid||MzDragged||e==null||e.type!=EventType.MouseUp||MzDragMode!=0)return false;if(!new Rect(x,y,w,h).Contains(new Vector2(MzPressX,MzPressY)))return false;if(!new Rect(x,y,w,h).Contains(MzPointer))return false;e.Use();return true;}
        public static void MzToggle(int id,float x,float y,string title)
        {
            float a=MzSwitchAnim[id];MzRowVisual(x,y,a,title,Mathf.Sin(a*3.14159265f)*1.5f);
            if(MzTap(x,y,292,40)){MzSwitch[id]=!MzSwitch[id];MzNextEsp=0;if(id==11&&MzSwitch[id])MzSwitch[12]=false;if(id==12&&MzSwitch[id])MzSwitch[11]=false;if(id==2&&MzSwitch[id])MzSwitch[3]=false;if(id==3&&MzSwitch[id])MzSwitch[2]=false;if(id==15&&MzSwitch[id])MzAimkillEnabled=false;if(id==11||id==12||id==15)MzResetAim();}
        }
        // Shared row/switch/slider visuals. Geometry and tap rectangles stay unchanged.
        public static void MzRowVisual(float x,float y,float a,string title,float bounce)
        {
            float o=MzOpenAnim;
            MzGlassCard(x,y,292,40,a>.5f);
            MzTint(.95f,.95f,.96f,o);MzText(x+15,y+6,207,title);
            MzRefCheck(x+254,y+5,a>.5f);
        }
        public static void MzKnob(float cx,float cy,float r,float g,float b)
        {
            float o=MzOpenAnim;MzTint(r,g,b,.22f*o);MzFill(cx-13,cy-13,26,26,13);MzTint(0,0,0,.30f*o);MzFill(cx-9,cy-7.5f,18,18,9);MzTint(1,1,1,o);MzFill(cx-9,cy-9,18,18,9);MzTint(r,g,b,o);MzFill(cx-3.5f,cy-3.5f,7,7,3.5f);
        }
        public static void MzTrack(float x,float y,float w,float fill,float r,float g,float b)
        {
            float o=MzOpenAnim;MzTint(.07f,.085f,.11f,.92f*o);MzFill(x,y,w,6,3);MzTint(1,1,1,.05f*o);MzFill(x+3,y,w-6,1,0);if(fill>0){MzTint(r,g,b,o);MzFill(x,y,fill,6,3);if(fill>6){MzTint(1,1,1,.22f*o);MzFill(x+2,y+1,fill-4,2,1);}}
        }
        public static void MzSlider(float x,float y,string title,bool fov)
        {
            float min=fov?20:50,max=fov?MzFovMaximum():500,value=fov?MzEffectiveFov():MzRange;MzTint(.90f,.90f,.96f,MzOpenAnim);if(MzUiPaint){int slot=fov?0:1,rounded=(int)value;if(MzSliderText[slot]==null||MzSliderTitles[slot]!=title||MzSliderValues[slot]!=rounded){MzSliderTitles[slot]=title;MzSliderValues[slot]=rounded;MzSliderText[slot]=title+"  "+rounded.ToString()+(fov?" px":" m");}MzText(x,y,292,MzSliderText[slot]);}
            var e=Event.current;if(MzOpen&&e.type==EventType.MouseDown&&new Rect(x,y+26,292,32).Contains(MzPointer))MzDragMode=fov?3:4;
            if(MzDragMode==(fov?3:4)&&(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){value=min+Mathf.Clamp((MzPointer.x-x)/292,0,1)*(max-min);if(fov)MzFov=value;else {MzRange=value;MzNextEsp=0;}if(e.type==EventType.MouseUp)MzDragMode=0;e.Use();}
            float fill=292*(value-min)/(max-min);MzTrack(x,y+37,292,fill,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);MzKnob(x+fill,y+40,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);
        }
        // Keep the draggable header off the sidebar: the first Aimbot tab used
        // to start a menu drag instead of receiving its tap.
        public static void MzDrag()
        {
            var e=Event.current;Vector2 p=MzPointer;
            if(e.type==EventType.MouseDown&&MzDragMode==0){bool panel=MzOpen&&new Rect(MzPanelX,MzPanelY,460,500).Contains(p);if(MzMenuMode==1&&!panel&&new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(p)){MzDragMode=1;MzDragDX=p.x-MzBubbleX;MzDragDY=p.y-MzBubbleY;}else if(MzOpen&&new Rect(MzPanelX+117,MzPanelY,241,68).Contains(p)){MzDragMode=2;MzDragDX=p.x-MzPanelX;MzDragDY=p.y-MzPanelY;}if(MzDragMode>0){MzDownX=p.x;MzDownY=p.y;MzDragged=false;e.Use();}}
            if((MzDragMode==1||MzDragMode==2)&&(e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){float dx=p.x-MzDownX,dy=p.y-MzDownY;if(dx*dx+dy*dy>36)MzDragged=true;if(MzDragged){if(MzDragMode==1){MzBubbleX=Mathf.Clamp(p.x-MzDragDX,4,Screen.width/MzScale-92);MzBubbleY=Mathf.Clamp(p.y-MzDragDY,4,Screen.height/MzScale-92);}else{MzPanelX=Mathf.Clamp(p.x-MzDragDX,4,Screen.width/MzScale-386);MzPanelY=Mathf.Clamp(p.y-MzDragDY,4,Screen.height/MzScale-504);}}if(e.type==EventType.MouseUp){if(MzDragMode==1&&!MzDragged){MzOpen=!MzOpen;}MzDragMode=0;}e.Use();}
        }
        // Reference skin: charcoal background, coral actions, quiet typography.
        // Geometry stays inside the existing 460x500 native panel and uses MzTap
        // for all controls; gameplay and authorization are deliberately untouched.
        public static bool MzRefLightTheme;
        public static bool MzNoRecoilEnabled,MzRunSpeedX5Enabled;
        public static void MzRefIcon(Texture2D icon,float x,float y,float size,bool active)
        {
            if(!MzUiPaint||icon==null)return;
            Color tint=active?new Color(MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b,MzOpenAnim):
              (MzRefLightTheme?new Color(.35f,.36f,.39f,MzOpenAnim):new Color(.70f,.70f,.73f,MzOpenAnim));
            GUI.DrawTexture(new Rect(x,y,size,size),icon,ScaleMode.StretchToFill,true,0,tint,0,0);
        }
        // Frosted-glass approximation for stripped Unity IMGUI. This renderer has
        // no guaranteed framebuffer blur pass; retain game visibility through alpha.
        // All selected/active UI surfaces follow the saved Tools > Menu color.
        public static void MzGlassCard(float x,float y,float w,float h,bool selected)
        {
            float o=MzOpenAnim,g=MzGlassOpacity;
            Color c=MzMenuAccent;
            if(selected){
                MzTint(c.r,c.g,c.b,.34f*g*o);MzFill(x-1.2f,y-1.2f,w+2.4f,h+2.4f,h*.5f);
                MzTint(c.r*.50f+.08f,c.g*.50f+.08f,c.b*.50f+.08f,.72f*g*o);MzFill(x,y,w,h,h*.5f);
                MzTint(c.r*.26f+.19f,c.g*.26f+.19f,c.b*.26f+.19f,.55f*g*o);MzFill(x+1.5f,y+1.5f,w-3,h-3,(h-3)*.5f);
            }else{
                MzTint(.77f,.79f,.81f,.29f*g*o);MzFill(x,y,w,h,h*.5f);
                MzTint(MzRefLightTheme?.64f:.23f,MzRefLightTheme?.66f:.24f,MzRefLightTheme?.68f:.26f,.80f*g*o);
                MzFill(x+1.25f,y+1.25f,w-2.5f,h-2.5f,(h-2.5f)*.5f);
            }
            // A narrow specular sheen adds frosted-glass depth without a shader.
            MzTint(.97f,.98f,1,.075f*g*o);
            MzFill(x+11,y+2,w-22,1.6f,.8f);
        }
        public static void MzRefCheck(float x,float y,bool selected)
        {
            float o=MzOpenAnim;
            if(selected){
                MzAccent(o);MzFill(x,y,29,29,14.5f);
                MzGlassUiIcon(6,x+5,y+5,19,o);
            }else{
                MzTint(.81f,.83f,.85f,.40f*o);MzFill(x,y,29,29,14.5f);
                MzTint(.22f,.23f,.25f,.89f*o);MzFill(x+1.8f,y+1.8f,25.4f,25.4f,12.7f);
            }
        }
        public static void MzRefCard(float x,float y,string label,bool selected,bool secondPill)
        {
            float o=MzOpenAnim;
            MzGlassCard(x,y,298,56,selected);
            MzTint(.96f,.96f,.97f,o);MzText(x+21,y+14,224,label);
            MzRefCheck(x+257,y+13,selected);
        }
        public static void MzChevron(float x,float y,bool expanded)
        {
            float o=MzOpenAnim;MzAccent(o);
            if(expanded){MzLine(x,y+2,x+6,y+8,2f);MzLine(x+6,y+8,x+12,y+2,2f);}else{MzLine(x+2,y,x+8,y+6,2f);MzLine(x+8,y+6,x+2,y+12,2f);}
        }
        // The target selector is one expandable row rather than three competing features.
        // It updates the shared target-point selection used by the active aim mode.
        public static void MzRefTargetRow(float x,float y)
        {
            float o=MzOpenAnim;
            MzGlassCard(x,y,298,56,false);
            MzTint(.96f,.96f,.97f,o);MzText(x+21,y+13,159,MzUiText("Target Part"));
            MzAccent(o);MzCenter(x+171,y+13,94,28,MzUiText(MzTargetPart==0?"Head":MzTargetPart==1?"Neck":"Body"));
            if(MzTap(x,y,298,56))MzPartExpanded=!MzPartExpanded;
        }
        public static void MzRefTargetOption(float x,float y,int part)
        {
            float o=MzOpenAnim;bool selected=MzTargetPart==part;
            MzGlassCard(x,y,288,42,selected);
            if(selected){MzAccent(o);MzFill(x+4,y+6,3,30,1.5f);}
            MzTint(.90f,.91f,.94f,o);MzText(x+17,y+7,170,MzUiText(part==0?"Head":part==1?"Neck":"Body"));
            MzRefCheck(x+245,y+7,selected);
            if(MzTap(x,y,288,42)){
                MzTargetPart=part;MzAimNeck=part==1;MzPartExpanded=false;
                if(MzSwitch[11])MzSelectAim(part==1?2:1);
                else MzResetAim();
            }
        }
        public static void MzRefLineModeRow(float x,float y)
        {
            float o=MzOpenAnim;
            MzGlassCard(x,y,298,56,false);
            MzTint(.96f,.96f,.97f,o);MzText(x+21,y+13,159,MzUiText("Line Mode"));
            MzAccent(o);MzCenter(x+171,y+13,94,28,MzUiText(MzLineOrigin==2?"Top":"Bottom"));
            if(MzTap(x,y,298,56))MzLineExpanded=!MzLineExpanded;
        }
        public static void MzRefLineModeOption(float x,float y,int mode)
        {
            float o=MzOpenAnim;bool selected=(mode==0&&MzLineOrigin!=2)||(mode==1&&MzLineOrigin==2);
            MzGlassCard(x,y,288,42,selected);
            if(selected){MzAccent(o);MzFill(x+4,y+6,3,30,1.5f);}
            MzTint(.90f,.91f,.94f,o);MzText(x+17,y+7,170,MzUiText(mode==0?"Bottom":"Top"));
            MzRefCheck(x+245,y+7,selected);
            if(MzTap(x,y,288,42)){MzLineOrigin=mode==0?0:2;MzLineExpanded=false;MzNextEsp=0;}
        }
        public static void MzRefAimRow(int feature,float x,float y,string label)
        {
            bool selected=feature==0?MzSwitch[11]:feature==1?MzSwitch[12]:
                feature==2?MzSwitch[15]:feature==3?MzSwitch[13]:MzSwitch[14];
            MzRefCard(x,y,label,selected,false);
            if(MzTap(x,y,298,56)){
                if(feature==0)MzSelectAim(selected?0:(MzTargetPart==1?2:1));
                else if(feature==1)MzSelectAim(selected?0:3);
                else {int id=feature==2?15:feature==3?13:14;MzSwitch[id]=!MzSwitch[id];MzNextEsp=0;
                    if(id==15){if(MzSwitch[id])MzAimkillEnabled=false;MzResetAim();}}
            }
        }
        // Five-icon glass layout: reticle, eye, gamepad, tools, account.
        // The Tools (tab 3) page contains all UI tint / glass settings.
        public static void MzGlassGamepadIcon(float x,float y,float o)
        {
            // IMGUI-only gamepad silhouette, avoids dependence on emoji fonts.
            MzTint(.97f,.97f,.98f,o);
            MzFill(x+2,y+8,31,19,9.5f);
            MzFill(x+5,y+5,25,13,6.5f);
            MzTint(.34f,.35f,.37f,o);
            MzFill(x+11,y+10,3.5f,12,1.5f);MzFill(x+7,y+14,12,3.5f,1.5f);
            MzFill(x+24,y+12,3.8f,3.8f,1.9f);MzFill(x+29,y+16,3.8f,3.8f,1.9f);
        }
        // Equivalent to the old 5-element icon array without ldtoken/InitializeArray.
        public static int MzGlassTabIcon(int tab)
        {
            return tab==0?1:tab==1?0:tab==2?2:tab==3?3:5;
        }
        public static void MzActivationPanel()
        {
            float x=MzPanelX+54,y=MzPanelY+96,o=MzOpenAnim;
            Color c=MzMenuAccent;
            // Clear transparent startup surface: only controls/text are rendered.
            MzTint(c.r,c.g,c.b,o);
            MzCenter(x,y,352,42,"AIM CORE");
            MzTint(.82f,.84f,.88f,o);
            MzCenter(x,y+45,352,28,"Activated");
            MzTint(c.r,c.g,c.b,.18f*o);
            MzFill(x,y+88,352,56,28);
            MzTint(1,1,1,o);
            MzCenter(x,y+88,352,56,"Inject");
            // Activation screen is shown while the menu is closed, so MzTap
            // cannot be used here (MzTap intentionally requires MzOpen). Handle the
            // Inject button directly, then hand control to the existing menu.
            var e=Event.current;
            if(e!=null&&e.type==EventType.MouseUp&&new Rect(x,y+88,352,56).Contains(MzPointer))
            {
                e.Use();
                MzActivationScreen=false;
                MzOpen=true;
                MzTab=1;
                MzDragged=false;
                MzDragMode=0;
                MzOpenAnim=1;
            }
        }

        public static void MzPanel()
        {
            float x=MzPanelX,y=MzPanelY,o=MzOpenAnim,g=MzGlassOpacity;
            Color c=MzMenuAccent;
            // AIM CORE premium glass panel: light translucent purple so the
            // existing game/banner background remains clearly visible behind it.
            MzTint(0,0,0,.28f*g*o);MzFill(x+4,y+5,460,500,39);
            MzTint(.18f,.08f,.28f,.30f*g*o);MzFill(x,y,460,500,37);
            MzTint(.72f,.45f,1,.18f*g*o);MzFill(x+1.5f,y+1.5f,457,497,36);
            MzTint(.12f,.05f,.20f,.58f*g*o);MzFill(x+3.2f,y+3.2f,453.6f,493.6f,35);
            MzTint(c.r,c.g,c.b,.08f*g*o);MzFill(x+4,y+4,452,492,35);
            // Fixed sidebar: five categories remain in the same positions.
            MzTint(.07f,.03f,.12f,.62f*g*o);MzFill(x+4,y+4,101,492,35);
            MzTint(.80f,.82f,.85f,.06f*g*o);MzFill(x+104,y+19,1.2f,460,0);
            // Avoid C# static data initializers: IFix cannot translate ldtoken.
            // The tab index itself is 0..4; icons are computed individually.
            for(int i=0;i<5;i++){
                float sy=y+18+i*94;bool active=MzTab==i;
                if(active){
                    MzTint(c.r,c.g,c.b,.90f*o);MzFill(x+16,sy,73,73,36.5f);
                    MzTint(1,1,1,.12f*o);MzFill(x+20,sy+2,65,1.8f,.9f);
                }else{
                    MzTint(.79f,.81f,.83f,.22f*g*o);MzFill(x+16,sy,73,73,36.5f);
                    MzTint(.29f,.31f,.34f,.73f*g*o);MzFill(x+17.5f,sy+1.5f,70,70,35);
                }
                MzGlassUiIcon(MzGlassTabIcon(i),x+35,sy+7,34,active?o:.78f*o);
                MzTint(.96f,.96f,1,active?o:.78f*o);
                MzCenter(x+17,sy+46,71,22,i==0?"AIMBOT":i==1?"VISUALS":i==2?"MISC":i==3?"TOOLS":"ACCOUNT");
                if(MzTap(x+7,sy-6,94,87)){MzTab=i;MzDragged=false;}
            }
            int tab=MzTab<0||MzTab>=5?1:MzTab;
            // Header capsule with an accent icon and a large close button.
            MzGlassCard(x+113,y+18,337,64,false);
            MzTint(c.r,c.g,c.b,.13f*g*o);MzFill(x+115,y+20,333,60,30);
            MzGlassUiTintIcon(MzGlassTabIcon(tab),x+125,y+32,36,new Color(c.r,c.g,c.b,o));
            MzTint(.97f,.97f,.98f,o);
            MzTitle(x+167,y+27,165,"AIM CORE");
            MzTint(.72f,.68f,.80f,.90f*o);MzSmall(x+167,y+51,165,MzUiText(tab==1?"VISUALS":tab==0?"AIMBOT":tab==2?"MISC":tab==3?"TOOLS":"ACCOUNT"));
            // Moon changes contrast. X is independently tappable, like the sample.
            MzTint(.12f,.13f,.15f,.62f*o);MzFill(x+354,y+29,42,42,21);
            MzGlassUiIcon(MzRefLightTheme?8:7,x+360,y+34,30,o);
            if(MzTap(x+347,y+22,55,56))MzRefLightTheme=!MzRefLightTheme;
            MzTint(c.r,c.g,c.b,.30f*g*o);MzFill(x+404,y+29,42,42,21);
            MzAccent(o);MzCenter(x+409,y+32,32,35,"X");
            if(MzTap(x+401,y+22,53,56)){MzOpen=false;MzDragMode=0;}
            float cx=x+117,cy=y+101;
            if(tab==0)MzAimbotList(cx,cy);
            else if(tab==1)MzEspList(cx,cy);
            else if(tab==2)MzMiscList(cx,cy);
            else if(tab==3)MzColorPanel(cx,cy);
            else MzKeyPanel(cx,cy);
        }

        public static void MzAimbotList(float x,float y)
        {
            float o=MzOpenAnim;
            MzTint(MzRefLightTheme?.40f:.80f,MzRefLightTheme?.27f:.77f,MzRefLightTheme?.24f:.80f,o);
            MzAccent(o);MzText(x,y,314,"AIMBOT");
            MzTint(.72f,.68f,.80f,.90f*o);MzText(x,y+25,314,"Precision controls");
            float extra=MzPartExpanded?142:0;
            const float height=312;
            float content=564+extra,listY=y+79;
            MzScrollBefore(x,listY,height,content);
            float top=listY,bottom=top+height,offset=MzScroll[0];
            float row=listY-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefAimRow(0,x,row,MzUiText("Aimbot"));
            row=listY+70-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefAimRow(1,x,row,MzUiText("Silent"));
            row=listY+140-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefTargetRow(x,row);
            if(MzPartExpanded){for(int i=0;i<3;i++){
                row=listY+202+i*47-offset;
                if(MzRowVisible(row,42,top,bottom))MzRefTargetOption(x+12,row,i);
            }}
            row=listY+210+extra-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefAimRow(2,x,row,MzUiText("Auto Fire"));
            row=listY+280+extra-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefAimRow(3,x,row,MzUiText("Show FOV Circle"));
            row=listY+350+extra-offset;
            if(MzRowVisible(row,56,top,bottom))MzRefAimRow(4,x,row,MzUiText("Aim Target Line"));
            float fov=listY+422+extra-offset;
            if(MzRowVisible(fov,56,top,bottom))MzSlider(x,fov,MzUiText("Fov Size"),true);
            float range=listY+491+extra-offset;
            if(MzRowVisible(range,56,top,bottom))MzSlider(x,range,MzUiText("Aim Range"),false);
            MzScrollAfter(x,listY,height,content);
        }
        public static void MzMiscList(float x,float y)
        {
            float o=MzOpenAnim;
            // All rows are positioned in the same scroll viewport. Reserve only
            // the space actually needed by enabled status labels.
            const float height=388f;
            float content=62+5*48+12;
            if(MzAimlagEnabled)content+=26;
            if(MzNoReloadEnabled||MzRapidEnabled)content+=26;
            MzScrollBefore(x,y,height,content);
            float top=y,bottom=y+height,p=y-MzScroll[2];
            if(MzRowVisible(p,54,top,bottom)){
                MzTint(.72f,.48f,1,.95f*o);
                MzText(x,p,22,"◈");
                MzText(x+23,p,291,MzUiText("MISC FEATURES"));
                MzText(x+23,p+23,291,MzUiText("Gaming utility controls"));
            }
            p+=62;
            if(MzRowVisible(p,40,top,bottom))MzAimlagRow(x,p);
            p+=48;
            if(MzAimlagEnabled){if(MzRowVisible(p,26,top,bottom))MzAimlagStatus(x,p);p+=26;}
            if(MzRowVisible(p,40,top,bottom))MzRenderFeatureRow(x,p,true);
            p+=48;
            if(MzRowVisible(p,40,top,bottom))MzWeaponFeatureRow(x,p,false);
            p+=48;
            if(MzRowVisible(p,40,top,bottom))MzWeaponFeatureRow(x,p,true);
            p+=48;
            if(MzNoReloadEnabled||MzRapidEnabled){if(MzRowVisible(p,26,top,bottom))MzWeaponFeatureStatus(x,p);p+=26;}
            if(MzRowVisible(p,40,top,bottom)){
                MzRowVisual(x,p,MzNoRecoilEnabled?1:0,MzUiText("No recoil"),0);
                if(MzTap(x,p,292,40))MzNoRecoilEnabled=!MzNoRecoilEnabled;
            }
            p+=48;
            MzScrollAfter(x,y,height,content);
        }
        public void OnGUI()
        {
            if(MzGuiRunning)return;
            if(this==null||Event.current==null||gameObject==null||gameObject.name!="__aurora_driver")return;MzControlId=GUIUtility.GetControlID(0x4D5A36,FocusType.Passive);var type=Event.current.type;
            if(type==EventType.Ignore||type==EventType.MouseLeaveWindow){MzReleasePointer();return;}
            if(type==EventType.TouchDown)type=EventType.MouseDown;else if(type==EventType.TouchUp)type=EventType.MouseUp;else if(type==EventType.TouchMove)type=EventType.MouseDrag;
            if(type!=EventType.Repaint&&type!=EventType.MouseDown&&type!=EventType.MouseDrag&&type!=EventType.MouseUp)return;bool release=type==EventType.MouseUp,pointer=type!=EventType.Repaint;
            MzMainThread=System.Threading.Thread.CurrentThread.ManagedThreadId;bool previousPaint=MzUiPaint;MzUiPaint=type==EventType.Repaint;var color=GUI.color;var contentColor=GUI.contentColor;var matrix=GUI.matrix;Font oldFont=null;bool fontChanged=false;MzGuiRunning=true;
            try {
                GUI.matrix=Matrix4x4.identity;MzLayout();
                // The driver starts in the lobby; do not show gameplay tabs until
                // one user license has been validated by the remote endpoint.
                if(!MzAuthorized()){MzOpen=true;MzDragMode=0;}
                if(!MzBeginPointer(type))return;if(Event.current.type!=type)Event.current.type=type;MzDrag();
                if(MzAuthorized())MzMenuGestureTick();
                if(MzUiPaint){GUI.contentColor=new Color(1,1,1,1);MzCredentialPoll();MzLicensePoll();MzFontInit();if(MzFont!=null){oldFont=GUI.skin.font;GUIStyle.SetDefaultFont(MzFont);fontChanged=true;}}
                if(Event.current.type==EventType.Repaint){MzWeaponFeaturesTick();MzAimlagTick();MzMemoryTick();MzMotion=(Mathf.Sin(Time.realtimeSinceStartup*2.4f)+1)*.5f;float t=Mathf.Clamp(Time.unscaledDeltaTime*14,0,1);MzOpenAnim=MzTween(MzOpenAnim,MzOpen?1:0,t);if(MzOpen||MzOpenAnim>.02f){MzTabAnim=MzTween(MzTabAnim,MzTab,t);for(int i=0;i<MzSwitch.Length;i++)MzSwitchAnim[i]=MzTween(MzSwitchAnim[i],MzSwitch[i]?1:0,t);}if(MzAuthorized()){MzRender();MzRunAim();}else MzResetAim();}
                if(MzUiPaint){if(MzUiMatrixScale!=MzScale){MzUiMatrix=Matrix4x4.TRS(new Vector3(),Quaternion.Euler(0,0,0),new Vector3(MzScale,MzScale,1));MzUiMatrixScale=MzScale;}GUI.matrix=MzUiMatrix;}
                if(MzActivationScreen)MzActivationPanel();
                else if(MzAuthorized()&&MzMenuMode==1)MzBadge();
                if(!MzActivationScreen&&(MzOpen||MzOpenAnim>.02f))MzPanel();
            }catch(Exception){}finally{MzGuiRunning=false;MzUiPaint=previousPaint;MzFinishPointer(release,pointer);if(fontChanged)GUIStyle.SetDefaultFont(oldFont);GUI.color=color;GUI.contentColor=contentColor;GUI.matrix=matrix;}
        }
    }
}
