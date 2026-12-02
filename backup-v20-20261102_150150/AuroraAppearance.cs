using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static Color MzEspColor,MzFovColor,MzHealthColor;
        // Independent, saved UI accent; does not change ESP/FOV/HP colors.
        public static Color MzMenuAccent=new Color(.96f,.20f,.22f,1f);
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
            MzEspColor=MzLoadColor("ESP",MzPalette[15]);MzFovColor=MzLoadColor("FOV",MzPalette[7]);MzHealthColor=MzLoadColor("HP",MzPalette[12]);
            MzMenuAccent=MzLoadColor("UI",new Color(.96f,.20f,.22f,1));
            // The tools icon defaults to MENU tint rather than FOV tint.
            MzColorTarget=1;
            int density;
            try{if(Int32.TryParse(PlayerPrefs.GetString("Aurora.Glass.Density.V1","68"),out density))MzGlassOpacity=Mathf.Clamp(density/100f,.40f,.94f);}catch(Exception){}
            // Put the reference's crimson first among available presets.
            MzPalette[0]=new Color(.96f,.20f,.22f,1);
        }
        public static Color MzLoadColor(string key,Color fallback)
        {
            try{string s=PlayerPrefs.GetString("Aurora.Color."+key,"");if(s.Length!=6)return fallback;int n=Convert.ToInt32(s,16);return new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f,1);}catch(Exception){return fallback;}
        }
        public static string MzColorHex(Color c){return ((int)(Mathf.Clamp(c.r,0,1)*255)).ToString("X2")+((int)(Mathf.Clamp(c.g,0,1)*255)).ToString("X2")+((int)(Mathf.Clamp(c.b,0,1)*255)).ToString("X2");}
        public static Color MzSelectedColor(){return MzColorTarget==0?MzFovColor:MzMenuAccent;}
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
            if(text=="Aurora X Ceo 𝒅𝒐𝒏𝒒 𝒏𝒉𝒂𝒕"&&MzBrandTitle(x,y,w))return;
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
            const float height=382f,content=676f;
            float top=y,bottom=y+height,o=MzOpenAnim;
            MzScrollBefore(x,y,height,content);
            float b=y-MzScroll[3];
            if(MzRowVisible(b,37,top,bottom)){
                for(int i=0;i<2;i++){
                    int target=i==0?1:0;
                    float px=x+i*158;
                    MzGlassCard(px,b,151,37,MzColorTarget==target);
                    MzTint(.97f,.97f,.98f,o);MzCenter(px,b,151,37,i==0?"Menu Color":"Fov Color");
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
                MzTint(.78f,.79f,.82f,o);MzSmall(x+7,b+100,300,"COLOR PRESETS");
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
            if(MzRowVisible(b+275,29,top,bottom))MzColorSlider(0,x,b+275,"Red");
            if(MzRowVisible(b+309,29,top,bottom))MzColorSlider(1,x,b+309,"Green");
            if(MzRowVisible(b+343,29,top,bottom))MzColorSlider(2,x,b+343,"Blue");
            if(MzRowVisible(b+384,22,top,bottom)){
                MzTint(.77f,.78f,.81f,o);MzSmall(x+7,b+384,300,"GLASS EFFECT");
            }
            if(MzRowVisible(b+411,33,top,bottom)){
                MzGlassDensity(x,b+411,.40f,"Soft");
                MzGlassDensity(x+108,b+411,.68f,"Balanced");
                MzGlassDensity(x+216,b+411,.94f,"Dense");
            }
            if(MzRowVisible(b+466,22,top,bottom)){
                MzTint(.77f,.78f,.81f,o);MzSmall(x+7,b+466,300,"MENU MODE");
            }
            if(MzRowVisible(b+491,38,top,bottom))MzMenuModeRow(x,b+491,"4 Finger x3",MzMenuMode==0,0);
            if(MzRowVisible(b+535,38,top,bottom))MzMenuModeRow(x,b+535,"Toggle Button",MzMenuMode==1,1);
            if(MzRowVisible(b+594,39,top,bottom)){
                MzGlassCard(x,b+594,306,39,false);
                MzTint(.97f,.97f,.98f,o);MzCenter(x,b+594,306,39,"Reset Menu Color");
                if(MzTap(x,b+594,306,39)){
                    MzColorTarget=1;MzSetColor(new Color(.96f,.20f,.22f,1),true);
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
                "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAHMElEQVR4nO1bvW8jWxU/Z2Y8tsfRxptFNBQ08FYIiYqSjzJPK7Ll9vwBIEGBQDy0oaChAAR/AL0LJBKJ3YDQItGttkJbeSWK7VZyHPtp7r3nfs2hyNy8yZAPZzy2k1V+UmRb8dw553fP9x0D3OMe99gUmBmZGTctx0bAzNFF79eNZBM3ZeYIEYsPHz5sAQAgYs7MCQB4RORNyLQWMHPMzDEAQJ7nT6y1x8bY4zynJ5XvJB+dW9R9nYj2tDbWWsvOeSbSVim1P5/PH4XvjEajeDPStohS8U74bK3ddc69MMaylMoJIU2eCy+lcszMStGxUmp/NpvtVK6/e0SUgp/Fl/l8/khKdcAl8lwYax0zM4fXPBeGSDMzszF2QkR71fXuhEXUFZ/NZjtS0nOl6LhU0ilFzMystTmWkn5ORHvOuZfOnRIhhNREmk/dw72w1u5W17+VRFykONEXiitFnOfizMylpOfBzAOCe1hrmUizEFIHC7m1RFynOJHmPBcmmL6U6qAa6MqIH9cDpDF2Ur/+1hFRvfFVil8ieKee6qpEzGazHaXU/g3WW19FuWpB2ya2DYWxNNVzBcoqTbUN13rz5k37ZACsN1i1EVwbI7D36tWrhMj8Umu9LyW98L44l7fXka4WSa+hhpBSTbTWvyEyvwjXNLIEZo7G43FXSvVXrkAIyUJIf1qwmBNr7doKljoRZYF1yMzsnOc8F8YYeyarlOpwPB53+abdZmDs5ORk6FzBRNoKIY0Q0ilFnkhrKeVnb9++TcvvR+tMRyURHcTTjTXGfNs592+tjRdCOiGk0dpYIZSbTqfbVZ3quLAdRkRm5vjdu3eq1+v9LU3TJ957j4gxM/sowqjb7X7j8ePH32HmfyFiUUbgYk3tbAQAjplhPp8/Kori+0XBXwOAoGSCiBhFeFIURTN5uGxipJQ/K03fSKlYa8N5LmzFzA7W1cXV02jZVZ5lBiFO5RNCFmXDNZ9MJg/CtRetee1ABBEHFQHYOScHg2ygtQHnnB8Msj1EHBPRH4noT8PhcFreLEJE34LeQfgEES3AaSZi5p8g4q73BUipTJb1UyINzjmJCP1F1742ODBzUb5NEPFzRPimEOpXADAdDLJYCOkBYKfb7e5n2WBMRHuIyIjo26jQRqNRXK5nQ1eZJMnLTqeza4w1AABp2km99/9gLr6HCL/t9fporV3OFSsu8Lx0gUJKNX///n0f4P9b3GoXZ4x5uWyFxrWKs5r/q11lvXWuy3udC9x4GLm1tZUyc7K9vX2cZf2nzrlPrbVHadpJAQCMsabT6ewmSfIyxAdEtIjIi8SHYDWI6BGRiWgvywbjbre7DwA7Qkg/GGQxAExPaxPxSa/XO2TmtNX4c5kFVBiN6gEplMb1Co3oiwqNL5nyhNQWPltrd0tLOldxXhZ4F5D3Zq646IJNTTXsdL14aupaGyMgoKkSAU3IW0be1gmoCLagGcsDZv4yMz8QQuwZYy5scBZxn2UIaPVgpKwCbbgZIh4BwBER7UVR/OduN31EpKEoCp9l/T0p1X8R0SdJ5wEAnuVzAIiVokNrzQ+3t7ePAc7SoQeAVmqLgJWcDIVyuNytAhEPZ7PZJ71e70cA8OMs6+9IqThJkgEigrWW4zjGNO2k1tojRPx9lvWPyjU6AODaKqrqWOmZXEhlo9EoHg6H016v92ut6etEdJimqfHeO2stI2IRRdHEe/80TdNPO53OUSUd2lX2F2s5lHz27FmoCjsPHz6c9vv9p0Vhf9fv92IAAESUs9nJt8p8jswcqr+VN1ZrO5UN5WxRFCkAgPesoOzemJm9959z2bevytwvwiaOpcOunrt3t9tNELG44PsrxcbO5eto3LcviVtDwKZwT8CmBdg0bkxAFEUf1dMbNyZAa+14gw81XYGwMdVMcm1gvVYRLGfP5SvGcfwgpKvLGpN1IhRYURQZAIA4jvsAwKXY15b6ixDgAEAVRZFHUZQNh8P/tD33a4rqvPDk5GRHKXUQRfFPlSIXx7EDgDkzNx6LYzns+JJS6g/WWk+k7bJzvzb69quGMEJIXxSnJ0VCiK9ct0GXWkCowxFxwsx/iaLon4iYACw/92uKSoN06bwwy/qRMWZqjH7++vXrD0v3E9WAZ61dau5X/m/Fg5bz88JWwJUB6LpHV8vMC1slYVlhgmKLEnCVn9+U9FaxjDkuOL5uddy+aiKaCJqORqO4TsB0Ot3mytn/TYldm+J1NDXVTR25rQyLxgfn3N+llN+tETCTUn41z+VnRHrzft4Ui8YHpYiFkEJKxVIqFkIWQsic+ewJsNvh501xXXwQQnoizYEApSgQdOmjb7fi0dib4qr4UO56+DNEmo255X7eFPX4oJQ6KApmrQ2Hp7rujJ83RT0+ENEPjLETKdWk+oDjnfHzpqjuKjNvMfNW+Hwn/bwp+PzP5j6+H0otgo/Oz+9xj7uH/wES3Ecw53FHMAAAAABJRU5ErkJggg==",
                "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",
                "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",
                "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",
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
