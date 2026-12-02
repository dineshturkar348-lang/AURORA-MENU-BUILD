using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static int MzPeople,MzBots;
        public static string MzPeopleText,MzBotsText;
        public static bool MzCountValid;
        public static string MzCountText;
        public static GUIStyle MzCountStyle;
        public static GUIStyle MzEspStyle;
        public static string[] MzFullNames,MzShortNames;
        public static string MzCachedName(string name,int slot)
        {
            if(name==null)return null;if(MzFullNames==null){MzFullNames=new string[16];MzShortNames=new string[16];}
            if(!String.Equals(MzFullNames[slot],name)){MzFullNames[slot]=name;MzShortNames[slot]=name.Length>24?name.Substring(0,24):name;}return MzShortNames[slot];
        }
        // Publish only actors whose current projected ESP emitted geometry/text.
        // The renderer already bounds actor work; do not scan the roster again.
        public static void MzCommitCounts(int people,int bots)
        {
            bool changed=MzCountText==null||people!=MzPeople||bots!=MzBots;
            if(MzPeopleText==null||people!=MzPeople){MzPeople=people;MzPeopleText="Người chơi: "+people.ToString();}
            if(MzBotsText==null||bots!=MzBots){MzBots=bots;MzBotsText="Bot: "+bots.ToString();}
            if(changed)MzCountText=people==0&&bots==0?"Clear":"Người "+people.ToString()+"   ·   Bot "+bots.ToString();
            MzCountValid=true;
        }
        public static void MzResetCounts()
        {
            MzCountValid=false;MzCountText=null;MzPeopleText=null;MzBotsText=null;MzPeople=0;MzBots=0;
        }
        public static void MzEspStyles()
        {
            if(MzEspStyle!=null)return;var style=new GUIStyle();style.fontSize=12;style.wordWrap=false;style.alignment=TextAnchor.MiddleCenter;style.normal.textColor=new Color(1,1,1,1);MzEspStyle=style;
        }
        public static void MzCountHud()
        {
            if(!MzEnemyCounterEnabled||!MzSwitch[0]||!MzCountValid)return;
            int total=MzPeople+MzBots;
            float width=150,height=72,x=Screen.width*.5f-width*.5f,y=14;
            MzTint(0,0,0,.33f);MzFill(x+2,y+3,width,height,10);
            MzTint(.045f,.065f,.10f,.95f);MzFill(x,y,width,height,10);
            // AIM CORE stays on top; the enemy account label and player/count row sit below it.
            if(MzCountStyle==null){var style=new GUIStyle();style.fontSize=20;style.alignment=TextAnchor.MiddleCenter;style.normal.textColor=new Color(1,1,1,1);MzCountStyle=style;}
            else MzCountStyle.fontSize=20;
            MzTint(1,1,1,1);GUI.Label(new Rect(x+8,y+5,width-16,24),"AIM CORE",MzCountStyle);
            MzTint(MzFovColor.r,MzFovColor.g,MzFovColor.b,1);
            GUI.Label(new Rect(x+8,y+29,width-16,22),"ENEMY ACCOUNT",MzCountStyle);
            MzFill(x+25,y+52,11,11,5.5f);MzFill(x+22,y+65,17,11,5.5f);
            MzTint(1,1,1,1);GUI.Label(new Rect(x+45,y+47,70,30),total.ToString(),MzCountStyle);
        }

    }
}
