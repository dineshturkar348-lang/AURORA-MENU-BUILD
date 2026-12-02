using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static Color MzEspColor,MzFovColor,MzHealthColor;
        // Independent, saved UI accent; does not change ESP/FOV/HP colors.
        public static Color MzMenuAccent=new Color(.7176f,.4784f,1f,1f);
        // UI-only material density: .40 for lighter glass, .94 for darker glass.
        public static float MzGlassOpacity=.68f;
        public static void MzAccent(float opacity){Color c=MzMenuAccent;MzTint(c.r,c.g,c.b,opacity);}
        public static Color[] MzPalette;
        public static int MzColorTarget;
        public static Font MzFont,MzStrongFont;
        public static bool MzFontTried;
        public static GUIStyle MzSmallStyle,MzTitleStyle;
        public static float MzMotion;
        public static void MzAppearanceInit()
        {
            MzPalette=new Color[18];
            MzPalette[0]=new Color(.55f,.18f,.88f,1);MzPalette[1]=new Color(.72f,.28f,1,1);MzPalette[2]=new Color(.85f,.50f,1,1);MzPalette[3]=new Color(.40f,.10f,.72f,1);MzPalette[4]=new Color(.28f,.05f,.55f,1);MzPalette[5]=new Color(.90f,.65f,1,1);
            MzPalette[6]=new Color(.65f,.22f,.95f,1);MzPalette[7]=new Color(.78f,.40f,1,1);MzPalette[8]=new Color(.95f,.75f,1,1);MzPalette[9]=new Color(.50f,.15f,.82f,1);MzPalette[10]=new Color(1,.40f,.70f,1);MzPalette[11]=new Color(.30f,.60f,1,1);
            MzPalette[12]=new Color(.96f,.19f,.24f,1);MzPalette[13]=new Color(1,.72f,.28f,1);MzPalette[14]=new Color(1,.95f,.35f,1);MzPalette[15]=new Color(.25f,1,.48f,1);MzPalette[16]=new Color(1,1,1,1);MzPalette[17]=new Color(.72f,.68f,.80f,1);
            MzEspColor=MzLoadColor("ESP",MzPalette[15]);MzFovColor=MzLoadColor("FOV",new Color(1,1,1,1));MzHealthColor=MzLoadColor("HP",MzPalette[12]);
            MzMenuAccent=MzLoadColor("UI",new Color(.7176f,.4784f,1f,1));
            // The tools icon defaults to MENU tint rather than FOV tint.
            MzColorTarget=1;
            int density;
            try{if(Int32.TryParse(PlayerPrefs.GetString("Aurora.Glass.Density.V1","68"),out density))MzGlassOpacity=Mathf.Clamp(density/100f,.40f,.94f);}catch(Exception){}
            // Put the reference's crimson first among available presets.
            MzPalette[0]=new Color(.7176f,.4784f,1f,1);
        }
        public static Color MzLoadColor(string key,Color fallback)
        {
            try{string s=PlayerPrefs.GetString("Aurora.Color."+key,"");if(s.Length!=6)return fallback;int n=Convert.ToInt32(s,16);return new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f,1);}catch(Exception){return fallback;}
        }
        public static string MzColorHex(Color c){return ((int)(Mathf.Clamp(c.r,0,1)*255)).ToString("X2")+((int)(Mathf.Clamp(c.g,0,1)*255)).ToString("X2")+((int)(Mathf.Clamp(c.b,0,1)*255)).ToString("X2");}
        public static Color MzSelectedColor(){return MzColorTarget==0?MzFovColor:MzMenuAccent;}
        public static void MzSaveCoreSettings()
        {
            try{
                for(int i=0;i<16;i++)PlayerPrefs.SetString("AIMCORE.Switch."+i,MzSwitch[i]?"1":"0");
                PlayerPrefs.SetString("AIMCORE.Fov",((int)MzFov).ToString());
                PlayerPrefs.SetString("AIMCORE.Range",((int)MzRange).ToString());
                PlayerPrefs.SetString("AIMCORE.Target",MzTargetPart.ToString());
                PlayerPrefs.SetString("AIMCORE.Aimkill",MzAimkillEnabled?"1":"0");
                PlayerPrefs.SetString("AIMCORE.RunSpeed",MzRunSpeedX5Enabled?"1":"0");
            }catch(Exception){}
        }
        public static void MzResetCoreSettings()
        {
            try{
                for(int i=0;i<16;i++)PlayerPrefs.DeleteKey("AIMCORE.Switch."+i);
                PlayerPrefs.DeleteKey("AIMCORE.Fov");PlayerPrefs.DeleteKey("AIMCORE.Range");PlayerPrefs.DeleteKey("AIMCORE.Target");
                PlayerPrefs.DeleteKey("AIMCORE.Aimkill");PlayerPrefs.DeleteKey("AIMCORE.RunSpeed");
                PlayerPrefs.DeleteKey("Aurora.MenuMode");PlayerPrefs.DeleteKey("Aurora.Language.V1");
                PlayerPrefs.DeleteKey("Aurora.ESP.Range.V1");PlayerPrefs.DeleteKey("Aurora.Glass.Density.V1");
                PlayerPrefs.DeleteKey("Aurora.Color.FOV");PlayerPrefs.DeleteKey("Aurora.Color.UI");
            }catch(Exception){}
            MzLanguage=0;MzMenuMode=0;MzColorTarget=1;MzRefLightTheme=false;
            MzFov=150;MzRange=150;MzEspRange=150;MzTargetPart=0;MzAimNeck=false;
            MzAimkillEnabled=false;MzRunSpeedX5Enabled=false;MzGlassOpacity=.68f;
            if(MzSwitch==null)MzSwitch=new bool[16];
            for(int i=0;i<16;i++)MzSwitch[i]=false;
            MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[13]=true;
            MzSwitchAnim=new float[16];
            MzFovColor=new Color(1,1,1,1);MzMenuAccent=new Color(.7176f,.4784f,1,1);
            MzNextEsp=0;MzResetCounts();MzResetAim();
            MzFont=null;MzStrongFont=null;
        }
        public static void MzSetColor(Color color,bool save)
        {
            color=new Color(Mathf.Clamp(color.r,0,1),Mathf.Clamp(color.g,0,1),Mathf.Clamp(color.b,0,1),1);
            if(MzColorTarget==0){MzFovColor=color;MzNextEsp=0;}
            else MzMenuAccent=color;
            if(save)PlayerPrefs.SetString("Aurora.Color."+(MzColorTarget==0?"FOV":"UI"),MzColorHex(color));
        }
        public static void MzFontInit()
        {
            // Load once, keep the font alive, and restore the game's default after this OnGUI.
            // OS font availability varies. Failure retains the game's working Unicode font.
            if(MzFont!=null)return;
            try{
                string[] names=MzLanguage==3?new string[]{"Noto Sans Thai","Thonburi","Arial Unicode MS","SF Pro Display"}:
                    MzLanguage==5?new string[]{"Noto Naskh Arabic","Geeza Pro","Arial Unicode MS","SF Pro Display"}:
                    MzLanguage==6?new string[]{"PingFang SC","Hiragino Sans GB","Arial Unicode MS","SF Pro Display"}:
                    new string[]{"SF Pro Display","Helvetica Neue","Arial Unicode MS","Arial"};
                string[] strong=MzLanguage==3?new string[]{"Noto Sans Thai Bold","Noto Sans Thai","Thonburi Bold","Thonburi","Arial Unicode MS","SF Pro Display"}:
                    MzLanguage==5?new string[]{"Noto Naskh Arabic Bold","Noto Naskh Arabic","Geeza Pro Bold","Geeza Pro","Arial Unicode MS","SF Pro Display"}:
                    MzLanguage==6?new string[]{"PingFang SC Semibold","PingFang SC","Hiragino Sans GB W6","Hiragino Sans GB","Arial Unicode MS","SF Pro Display"}:
                    new string[]{"SF Pro Display Semibold","SF Pro Text Semibold","Helvetica Neue Bold","Helvetica Neue","Arial Unicode MS","Arial"};
                // This game's stripped GUIStyle binding does not expose fontStyle.
                // Choose a semi-bold OS font as the default instead.
                try{MzFont=Font.CreateDynamicFontFromOSFont(strong,18);}
                catch(Exception){MzFont=Font.CreateDynamicFontFromOSFont(names,18);}
                MzStrongFont=MzFont;
            }catch(Exception){MzFont=null;MzStrongFont=null;}
        }
        public static void MzStrongLabel(Rect rect,string text,GUIStyle style)
        {
            if(MzStrongFont!=null)GUIStyle.SetDefaultFont(MzStrongFont);
            try{GUI.Label(rect,text,style);}finally{GUIStyle.SetDefaultFont(MzFont!=null?MzFont:GUI.skin.font);}
        }
        public static void MzTitle(float x,float y,float w,string text)
        {
            if(!MzUiPaint)return;

            if(MzTitleStyle==null){var style=new GUIStyle();style.fontSize=19;style.wordWrap=false;style.alignment=TextAnchor.MiddleLeft;style.normal.textColor=new Color(1,1,1,1);MzTitleStyle=style;}MzStrongLabel(new Rect(x,y,w,32),MzUiText(text),MzTitleStyle);
        }
        public static void MzSmall(float x,float y,float w,string text)
        {
            if(!MzUiPaint)return;
            if(MzSmallStyle==null){var style=new GUIStyle();style.fontSize=13;style.wordWrap=false;style.alignment=TextAnchor.MiddleLeft;style.normal.textColor=new Color(1,1,1,1);MzSmallStyle=style;}
            GUI.Label(new Rect(x,y,w,22),MzUiText(text),MzSmallStyle);
        }
        public static void MzColorSlider(int channel,float x,float y,string label)
        {
            Color c=MzSelectedColor();float value=channel==0?c.r:channel==1?c.g:c.b;MzTint(.88f,.88f,.94f,MzOpenAnim);MzSmall(x,y,64,label+" "+((int)(value*255)).ToString());
            var e=Event.current;int mode=5+channel;float tw=238f;
            if(MzOpen&&e.type==EventType.MouseDown&&new Rect(x+66,y-2,tw,28).Contains(MzPointer)){MzDragMode=mode;e.Use();}
            if(MzDragMode==mode&&(e.type==EventType.Used||e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                bool save=e.type==EventType.MouseUp;value=Mathf.Clamp((MzPointer.x-x-66)/tw,0,1);if(channel==0)c.r=value;else if(channel==1)c.g=value;else c.b=value;MzSetColor(c,save);if(save)MzDragMode=0;e.Use();
            }
            float cr=channel==0?1:.4f,cg=channel==1?1:.4f,cb=channel==2?1:.4f;
            MzTint(.20f,.22f,.26f,.90f*MzOpenAnim);MzFill(x+66,y+8,tw,6,3);
            MzTint(cr,cg,cb,MzOpenAnim);MzFill(x+66,y+8,tw*value,6,3);
            MzTint(0,0,0,.32f*MzOpenAnim);MzFill(x+66+tw*value-8,y+4.5f,16,16,8);
            MzTint(.94f,.90f,.98f,MzOpenAnim);MzFill(x+66+tw*value-8,y+3,16,16,8);
            MzTint(cr,cg,cb,MzOpenAnim);MzFill(x+66+tw*value-3,y+8,6,6,3);
        }
        public static void MzMenuModeRow(float x,float y,string label,bool active,int mode)
        {
            float o=MzOpenAnim;
            MzGlassCard(x,y,306,38,active);
            if(active){MzAccent(o);MzFill(x+2,y+8,3,22,1.5f);}
            MzTint(.94f,.94f,.96f,o);MzText(x+15,y+7,210,label);
            MzRefCheck(x+262,y+4,active);
            if(MzTap(x,y,306,38))MzSetMenuMode(mode);
        }
        public static void MzGlassDensity(float x,float y,float value,string label)
        {
            float o=MzOpenAnim;
            bool active=Math.Abs(MzGlassOpacity-value)<.015f;
            if(active){MzAccent(.52f*o);MzFill(x-1,y-1,99,35,17.5f);}
            MzGlassCard(x,y,97,33,active);
            MzTint(.96f,.96f,.97f,o);MzCenter(x,y,97,33,label);
            if(MzTap(x,y,97,33)){
                MzGlassOpacity=value;
                PlayerPrefs.SetString("Aurora.Glass.Density.V1",((int)(value*100+.5f)).ToString());
            }
        }
        // Tools icon: independent Menu / FOV colors, persistent palette and glass.
        public static void MzColorPanel(float x,float y)
        {
            const float height=382f,content=735f;
            float top=y,bottom=y+height,o=MzOpenAnim;
            MzScrollBefore(x,y,height,content);
            float b=y-MzScroll[3];
            if(MzRowVisible(b,37,top,bottom)){
                for(int i=0;i<2;i++){
                    int target=i==0?1:0;
                    float px=x+i*158;
                    MzGlassCard(px,b,151,37,MzColorTarget==target);
                    MzTint(.97f,.97f,.98f,o);MzCenter(px,b,151,37,MzUiText(i==0?"Menu Color":"Fov Color"));
                    if(MzTap(px,b,151,37))MzColorTarget=target;
                }
            }
            Color chosen=MzSelectedColor();
            if(MzRowVisible(b+49,43,top,bottom)){
                MzGlassCard(x,b+49,314,43,false);
                MzTint(chosen.r,chosen.g,chosen.b,o);MzFill(x+9,b+55,30,30,15);
                MzTint(.98f,.98f,.99f,o);MzText(x+49,b+57,252,"#"+MzColorHex(chosen));
            }
            if(MzRowVisible(b+100,22,top,bottom)){
                MzTint(.78f,.79f,.82f,o);MzSmall(x+7,b+100,300,MzUiText("COLOR PRESETS"));
            }
            for(int i=0;i<18;i++){
                float px=x+(i%6)*52f,py=b+128+(i/6)*46f;
                if(!MzRowVisible(py,36,top,bottom))continue;
                Color c=MzPalette[i];
                bool active=Math.Abs(chosen.r-c.r)<.006f&&Math.Abs(chosen.g-c.g)<.006f&&Math.Abs(chosen.b-c.b)<.006f;
                MzTint(.81f,.83f,.86f,active?.90f*o:.14f*o);MzFill(px-1,py-1,49,36,17);
                MzTint(c.r,c.g,c.b,o);MzFill(px,py,47,34,17);
                if(active){MzTint(.98f,.98f,.99f,o);MzFill(px+18,py+12,10,10,5);}
                if(MzTap(px,py,47,34))MzSetColor(c,true);
            }
            if(MzRowVisible(b+275,29,top,bottom))MzColorSlider(0,x,b+275,MzUiText("Red"));
            if(MzRowVisible(b+309,29,top,bottom))MzColorSlider(1,x,b+309,MzUiText("Green"));
            if(MzRowVisible(b+343,29,top,bottom))MzColorSlider(2,x,b+343,MzUiText("Blue"));
            if(MzRowVisible(b+384,22,top,bottom)){
                MzTint(.77f,.78f,.81f,o);MzSmall(x+7,b+384,300,MzUiText("GLASS EFFECT"));
            }
            if(MzRowVisible(b+411,33,top,bottom)){
                MzGlassDensity(x,b+411,.40f,MzUiText("Soft"));
                MzGlassDensity(x+108,b+411,.68f,MzUiText("Balanced"));
                MzGlassDensity(x+216,b+411,.94f,MzUiText("Dense"));
            }
            if(MzRowVisible(b+466,22,top,bottom)){
                MzTint(.77f,.78f,.81f,o);MzSmall(x+7,b+466,300,MzUiText("MENU MODE"));
            }
            if(MzRowVisible(b+491,38,top,bottom))MzMenuModeRow(x,b+491,MzUiText("Four Finger 3X"),MzMenuMode==0,0);
            if(MzRowVisible(b+535,38,top,bottom))MzMenuModeRow(x,b+535,MzUiText("Toggle Button"),MzMenuMode==1,1);
            if(MzRowVisible(b+638,44,top,bottom))MzLanguageSelectorRow(x,b+638,o);
            if(MzRowVisible(b+594,39,top,bottom)){
                MzGlassCard(x,b+594,306,39,false);
                MzTint(.97f,.97f,.98f,o);MzCenter(x,b+594,306,306,39,MzUiText("Reset Menu"));
                if(MzTap(x,b+594,306,39)){
                    MzResetCoreSettings();
                }
            }
            MzScrollAfter(x,y,height,content);
        }

        // UI-only GIF frames: quantized from the supplied GIF; no added native APIs.
        public static Texture[] MzGlassFrames;
        public static Color[] MzGlassPixels,MzGlassColors;
        public static string[] MzGlassEncoded;
        public static int MzGlassLoaded;
        public static bool MzGlassFailed;
        public static float MzGlassNext,MzGlassLast,MzGlassClock;
        public static void MzGlassInit()
        {
            if(MzGlassFrames!=null)return;MzGlassFrames=new Texture[15];MzGlassEncoded=MzGlassData();MzGlassHashes=MzGlassImageHashes();
        }
        public static void MzGlassBackground(float x,float y)
        {
            if(!MzUiPaint||MzGlassFailed)return;Texture2D created=null;
            try{
                float now=Time.realtimeSinceStartup;
                if(MzOpen){if(MzGlassLast>0){float dt=now-MzGlassLast;if(dt>0&&dt<.25f)MzGlassClock+=dt;}MzGlassLast=now;
                    if(MzGlassLoaded<15&&now>=MzGlassNext){MzGlassInit();string data=MzGlassEncoded[MzGlassLoaded];
                        if(data==null)throw new InvalidOperationException("Missing menu PNG");
                        created=MzCheckedImage(data,MzGlassHashes[MzGlassLoaded]);
                        MzGlassFrames[MzGlassLoaded]=created;created=null;MzGlassEncoded[MzGlassLoaded]=null;MzGlassHashes[MzGlassLoaded]=null;MzGlassLoaded++;MzGlassNext=now+.12f;
                        if(MzGlassLoaded==15){MzGlassEncoded=null;MzGlassHashes=null;MzGlassPixels=null;MzGlassColors=null;}
                    }
                }else MzGlassLast=0;
                if(MzGlassLoaded==0)return;
                float phase=MzGlassClock%2.5f;int group=(int)(phase/.5f);float part=phase-group*.5f;int frame=group*3+(part<.17f?0:part<.33f?1:2);if(frame>=MzGlassLoaded)frame=0;
                var texture=MzGlassFrames[frame];if(texture==null)return;MzTint(1,1,1,.55f*MzOpenAnim);GUI.DrawTexture(new Rect(x,y,382,440),texture);
            }catch(Exception){if(created!=null)UnityEngine.Object.Destroy(created);MzGlassFailed=true;MzGlassEncoded=null;MzGlassHashes=null;MzGlassPixels=null;MzGlassColors=null;}
        }
        public static void MzGlassBackdrop(float x,float y){}
        // Embedded monochrome vector-style glyphs for the glassmorphism UI.
        // Kept inside this already-compiled source, so no build-script changes.
        public static Texture2D[] MzGlassUiIcons;
        public static void MzGlassUiIconInit()
        {
            if(MzGlassUiIcons!=null)return;
            MzGlassUiIcons=new Texture2D[9];
            string[] data=new string[]{
                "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",
                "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",
                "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",
                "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",
                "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",
                "iVBORw0KGgoAAAANSUhEUgAAAIAAAACACAYAAADDPmHLAAAFRklEQVR42u2dy28WZRTGf+eTIiVgNUGFYqBGLUgQjC4KFlEJYIwxag0sIF43blj4J7AwMa4MCxVduNC4VBM3CgoJiVHwgheQa7EFxCosTCMxaJHHxcwGo0Lbme+bd77nt+mii56e55nzXuZ9z4AxxhhjjDHGGGOMMcYYY4wxxhhjjDGmPkQ7/bOSeoDFwALgWmBG/quzwGngCLAvIo7bGvUQPCStlPS6pCFdPj9I2irpbknhTKYn/FRJz0g6rMlzSNLTkjqc2TTEv0/SARXPUUn3O8PVFb4zL/Vls1VSpzNeLfHnSvpWzeNrSd3OfDXE75U0rOYzJOkWLwNb/OQDnwA9LQrhR+CuiDhpA7RgzAd2A0taHMo3wPKIOJdiHhsJF4AtFRAf4HbgJVeA5j79a4DtFQtrdUTssAGasMkD7AeqNgE7BCyJiDEPAeXyeAXFB1gIbHQFKPfpj/xJ661oiIeBWyNCrgDlsLLC4kP2lrHfQ0B5bEggxo02QHmsTSDGNZ4DlDP+9wBDiYQ7PyJOuAIUy20JxbrYQ0Dx9CYU6wIboHhmOdb2NsCMhGKdaQMYG6BgziYU6282QPGccaztbYAjCcV62AYonn0JxbrfBiiY/LrWcAKhDqZ0RjC1VcC2BGLcnlJCUzPA246x4MqaUrD5gZCDVHer9RCwyAdCypsHCHixwiG+kJL4yVWAvAp05CuCqlWBg2SHQs97DlBuFRgDNlUwtE2piZ+kAXITfAy8VqGQXomInUnmkkSRNA34jOxmTivZC/T7aljzq8A54EFauzl0EngkVfGTNkBugp/IDoq2wgTDwKqUbwbXBkndedOGZvGVpDnOfMXmBJJebYL4L+fzD1NRI9wj6fsShD8iaa0znIYJOiQ9lbd4mywHJT0haYozm54RQtKKfGg4Ng7RB/NS31/3RpHt1ip2HtmljV5gNhe3ih0hO3W03zN7Y4wxxhhTa2q3CsjX6z3AzcB1ZB+GmJ3/nA50kb0D6fjHKmAMuACMAr+TXe74Of/5C3AMGIqIv2yA6og9A1hG1pdnKVmnrpuAqSX9yT+BQbKzf9+RtandExFnbYDmCB5AHzAArMpFb/UO3XmydrE7gXeAL1I6FxiJCH8n8CTwKHBDxcM9CbwLvBkRez3LmLjoDUkPSfpI6fKl3yNMTPx149y7rzqDkh6zspcW/g5Ju1RfdktaVqWcNyoi/BWSNgOfk3UDrSt9wKeStlTlK2RRAfGvB94isQaLBbAL2BgRp9rWAPns/oN8k6YdOQ080MrVQqOF4q8AdrSx+JDtVO6U1N9WBpC0CviQbFu23ekCtkm6ty2GAEm9wB7gamt/Eb8CfRFxtLYVQNJM4D2L/69cA7wvqau2Bshn+4us9X+yEHijlgaQtB542BpfkgFJA7WaA0i6CjgAzLW+l8UI2beHRutSAZ63+ONiDrC5FhUg3+kbBnyfbnz8AdwYESOpV4DnLP6EuJImtMKJkp/+mcAJL/smzCjZ94dGU60AGyz+pOgC1qc8BKy3hpNmXZJDgKRZ+XLGx6Emx3mgOyLOpFYBBix+IUyhxA20Mg2wxtoVxuoUDbDMulU/l6XMASR1A6esW6HMzdviJVEBlluvwulLaQhYYr0KZ2lKBphvvQpnXkoG6LFeaeTUFSAdSslp4asASQ3gHFkDBlMcY8C0iLhQ9Qow3eKXQgclvFYvywCmHKanYIBO69TeBnAFaHMD+PhXeXSmYICGdSqNhsUyNoCxAUxBlHFk6zjwrFNbCsedAmOMMcYYY4wxxhhjjDHGGGOMMcYY87/8DaC8sf9IFkvSAAAAAElFTkSuQmCC",
                "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAFgElEQVR4nO2ZwW7cNhCGZ0itVlpvayBILn6WFOghSAFvHKeX5tBX6LkFCiS95V2aXGojdoGiQIyib1Lk4AQJIJQSKYrk34Mpx17vrtf2rr1O9QF7sETJ8w9Hw+GQqKOjo6Ojo6Ojo+N/Cd+0AYsAgCQiEf8MzOxv0p5rBUAyz7VpzD1wFQGQMLPTWj/Isuw+EZEx5m9m/rO9d9M2Lg0ATESklHqutfGIaG28Uur5Tdu3VOI3T2Vptj6JLq1SpW2dUZblYwDcjp3GrUuCceZFURTradr/R0rZb5qGhRCCiCiEENI0hXNOl6XauHv3riIiYmZMep+YdHHFSZnZJ0nyQ55nuXMutOKJiJiZAQgi8nzEROEtt8oBAHrMXBdFMUrT/o91bQOdTeTgo7iWMS3MjPJb44AovimKYpTn+Q6ANeecYOZTAoUQPkl6DITv79279y8RifOiYOVpE1lRFCNrrTOm9mVZ+arSOPkry8oBgFLVbnzu3Ale+STYrudVVd1PkuQgBLD3nphZjI3zaZqyc81+lmXfxsv+VueAOIMBgBRCvJBSSudcGBcfM790zpmPHz8+jQVQmCf0V9YBbfi+evWKjTE7/X7/K62NF0IkY+NCkiQUQvDM9N3GxoYBIJk53IzlCyAWMAKA1Fq/PipsKjvhm/fG1N5a64qiGMVnZxY+K08Un7x58yaZJV6pMtS1xZj43nUZyOetr1d4f4+ISKlqd8bMB2Nqa61VRaGuVfx45l1oDmlFFEXR1vhnxEcHmKPlTv0Sn+sv0o6ZHB4eDgF8eXh4OFzkez+JVyNrm8aYuinLKkwQbwGgqvRrAGsAesuKxlPGAeiVZbllbfOuru0Ha5t3ZVlutfeu+P4zhY5S5VTxMTfI+OzSxSdERFVVPYthCWNqaG0Qq65ncdylwhCABCCMMaO6nl7lKVW6VvzLly9lXCWWu4y3XlZKPbTWKmNqF40LcQly1jZKKbUZx18oEloBb9++HWhtyqZxUKqcJL7x3sMY81frsEWJP+8lgohISvl1r9db8977WIUxMwvvPQNYS9N0tyiKETM38zqhFQBA3rlz59ckSTJrrT+5tY33Q5IkwnvvQwg/x4anWFShcyUvMrNwzoUQwHme7yilNudxwonvlo0xO1mWPbLWgpnl2LggpSQhGFrr7cFg8Hes8hbW6zvPAYGIyHt/0DRNKaWUIYRT9XWMBAoBnKbp7nlOiOLlwcGBiOJHVaWbcfEhBCRJIlrx6+vre3FLfL0t7zYJKqWexeWnmZKhj8vSWTlhpQudacSlLjXGPLLWNjP24zOdsIqFztxrKABmZhSFGuV5ujNjX3783VprHw+Hw/1W+FFHR43yvP9bCIG893K8owOgGQzyntZmL8+zp0Rkicgtq6tzoSKibUsppTbTNN2d0wnbw+Fwj4hIKTVK0yPnOedYCDFRvDFmL8uybWb2reOvLnUyF66iLuoEZoa19UMiojTt/wFM7+gMBrlsxRMRiIiWva+/VBk5rxNiJucQjjQIIcg5hwkzf7Kd9YSuSTzRJeuAdpkbDof71trHQjCklATglMFCCPbeH4ev9/6M+AntLB//x7V0dK60kbjA59DO6PjMH38mQNju9/u/x2HXttZftRKcKxLiCc34zKNNlMbo7SzL9uiaxRMtqC0+byScGA8ppRdCkNb1k/X1YVvlNYuw50b4VOGpzXMOL4LWxgJAURRbJ5+99UxxQl2WVYg/N+H05vMQ33Ki3B1Zaz0A1LVF0zi0aK33ASTxt/KnUxemdYLW+oH3/kVV6Xd1bT8oVf2ktf6m7Sd+luJbTnZs3r9//wWA4dj9lRC/VCNiS43bBkbcWoPmPLf7bMASD1I6Ojo6Ojo6Ojo6Ojouw3869Wn2Q4FnNgAAAABJRU5ErkJggg==",
                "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",
                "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"
            };
            for(int i=0;i<data.Length;i++){
                try{MzGlassUiIcons[i]=MzPng(data[i],FilterMode.Bilinear);}catch(Exception){MzGlassUiIcons[i]=null;}
            }
        }
        public static void MzGlassUiTintIcon(int id,float x,float y,float size,Color tint)
        {
            if(!MzUiPaint||id<0||id>=9)return;
            if(MzGlassUiIcons==null)MzGlassUiIconInit();
            Texture2D tex=MzGlassUiIcons[id];if(tex==null)return;
            GUI.DrawTexture(new Rect(x,y,size,size),tex,ScaleMode.StretchToFill,true,0,tint,0,0);
        }
        public static void MzGlassUiIcon(int id,float x,float y,float size,float opacity)
        {
            MzGlassUiTintIcon(id,x,y,size,new Color(1,1,1,opacity));
        }

    }
}
