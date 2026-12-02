using System;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;

namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static string MzKeyHash,MzDeviceHash,MzLicenseMessage;
        public static UnityWebRequest MzRequest;
        public static TouchScreenKeyboard MzKeyboard;
        public static int MzRequestStage,MzDeviceLimit;
        public static float MzRequestStarted,MzLeaseDeadline,MzNextRefresh;
        public static bool MzClaimAttempted,MzCanClaim;
        public static string MzLicenseKey;
        public static bool MzLicenseValid,MzExitRequested,MzLicenseEverActive;
        public static DateTime MzExpiryUtc;
        public static float MzLastValidation;

        private static readonly string MzVerifyEndpoint="https://shafayauth.lovable.app/api/public/v1/verify-license";
        private static readonly string MzLicensePrefsKey="Aurora.OneKey.V1";
        private static readonly string MzProductIdentifier="aimcore";

        public static string MzHash(string value)
        {
            byte[] digest=SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(value??""));
            return BitConverter.ToString(digest).Replace("-","").ToLowerInvariant();
        }

        public static string MzDeviceId()
        {
            try{
                string id=SystemInfo.deviceUniqueIdentifier;
                if(!String.IsNullOrEmpty(id)&&id!="unknown")return id;
                string name=SystemInfo.deviceUniqueIdentifier;
                if(!String.IsNullOrEmpty(name)&&name!="unknown")return MzHash(name);
            }catch(Exception){}
            return "unknown-device";
        }

        public static void MzLicenseInit()
        {
            MzLanguageInit();
            MzExitRequested=false;
            MzRequest=null;
            MzLicenseValid=false;
            MzLicenseEverActive=false;
            MzExpiryUtc=DateTime.MinValue;
            try{MzLicenseKey=PlayerPrefs.GetString(MzLicensePrefsKey,"");}catch(Exception){MzLicenseKey="";}
            MzLicenseMessage=String.IsNullOrEmpty(MzLicenseKey)?"Enter your license key":"Verifying saved license...";
            MzLastValidation=0;
            MzLeaseDeadline=0;
            MzNextRefresh=0;
            if(!String.IsNullOrEmpty(MzLicenseKey))MzBeginRead();
        }

        public static bool MzHex(string s)
        {
            if(s==null||s.Length!=64)return false;
            for(int i=0;i<s.Length;i++){
                char c=s[i];
                if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;
            }
            return true;
        }

        public static bool MzAuthorized(){return MzLicenseValid;}

        public static string MzMaskedLicense()
        {
            string key=MzLicenseKey??"";
            if(String.IsNullOrEmpty(key))return "Not loaded";
            if(key.Length<=6)return new String('*',key.Length);
            int hidden=Math.Min(6,key.Length);
            return key.Substring(0,key.Length-hidden)+new String('*',hidden);
        }

        public static string MzVerifyUrl(){return MzVerifyEndpoint;}
        public static string MzLicenseOrigin(){return MzVerifyEndpoint;}
        public static string MzKeyUrl(){return MzVerifyEndpoint;}
        public static bool MzValidLicenseUrl(string url){return String.Equals(url,MzVerifyEndpoint,StringComparison.Ordinal);}

        public static string MzJsonEscape(string value)
        {
            if(value==null)return "";
            return value.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","\\r").Replace("\t","\\t");
        }

        public static void MzStartRequest(UnityWebRequest request,int stage)
        {
            if(request==null||!MzValidLicenseUrl(request.url)){
                if(request!=null)request.Dispose();
                MzReject("Invalid license endpoint",false);
                return;
            }
            MzRequest=request;
            MzRequestStage=stage;
            MzRequestStarted=Time.realtimeSinceStartup;
            request.timeout=10;
            request.SetRequestHeader("Cache-Control","no-store");
            request.SetRequestHeader("Pragma","no-cache");
            request.SendWebRequest();
        }

        public static void MzBeginRead()
        {
            if(MzRequest!=null)return;
            if(String.IsNullOrEmpty(MzLicenseKey)){
                MzLicenseValid=false;
                MzLicenseMessage="Enter your license key";
                return;
            }

            string deviceId=MzDeviceId();
            string json="{\"key\":\""+MzJsonEscape(MzLicenseKey)+"\",\"device_id\":\""+MzJsonEscape(deviceId)+"\",\"product_identifier\":\""+MzProductIdentifier+"\"}";
            try{
                byte[] body=Encoding.UTF8.GetBytes(json);
                var request=UnityWebRequest.Put(MzVerifyEndpoint,body);
                request.method="POST";
                request.SetRequestHeader("Content-Type","application/json");
                request.SetRequestHeader("Cache-Control","no-store");
                request.SetRequestHeader("Pragma","no-cache");
                request.timeout=10;
                MzRequest=request;
                MzRequestStage=1;
                MzRequestStarted=Time.realtimeSinceStartup;
                MzLicenseMessage="Verifying license...";
                request.SendWebRequest();
            }catch(Exception){
                MzRequest=null;
                MzLicenseValid=false;
                MzLicenseMessage="Unable to start verification";
            }
        }

        public static bool MzMissing(JSONNode n){return System.Object.ReferenceEquals(n,null)||n.IsNull||n.Tag==JSONNodeType.None;}

        public static JSONNode MzField(JSONNode o,string a,string b,string c)
        {
            if(MzMissing(o))return null;
            var n=o[a];if(!MzMissing(n))return n;
            if(b!=null){n=o[b];if(!MzMissing(n))return n;}
            if(c!=null){n=o[c];if(!MzMissing(n))return n;}
            return null;
        }

        public static bool MzParseExpires(JSONNode item,out DateTime utc)
        {
            utc=DateTime.MinValue;
            if(MzMissing(item))return false;
            try{
                if(item.IsNumber){
                    double value=item.AsDouble;
                    if(Double.IsNaN(value)||Double.IsInfinity(value)||value<1)return false;
                    if(value>100000000000d)value/=1000d;
                    utc=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(value);
                    return true;
                }
                DateTime parsed;
                if(DateTime.TryParse(item.Value,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out parsed)){
                    utc=parsed.ToUniversalTime();
                    return true;
                }
            }catch(Exception){}
            return false;
        }

        public static void MzReject(string message,bool clearSaved)
        {
            MzLicenseValid=false;
            MzLeaseDeadline=0;
            MzLicenseMessage=message;
            MzRestoreSilent();
            MzResetAim();
            MzNextRefresh=0;
            if(clearSaved){
                try{PlayerPrefs.DeleteKey(MzLicensePrefsKey);}catch(Exception){}
                MzLicenseKey=null;
            }
        }

        public static void MzReject(string message){MzReject(message,true);}

        public static void MzDenyLicense(string message){MzReject(message,true);}

        public static void MzCheckRecord(string json,string ignoredDate){MzAcceptValidation(json);}

        public static void MzAcceptValidation(string data)
        {
            try{
                if(String.IsNullOrEmpty(data)||data.Length>16384){
                    MzReject("Invalid license response",true);return;
                }

                var envelope=JSONNode.Parse(data);
                if(MzMissing(envelope)||!envelope.IsObject){
                    MzReject("Invalid license response",true);return;
                }

                var item=envelope;
                var nested=envelope["data"];
                if(!MzMissing(nested)&&nested.IsObject)item=nested;

                var success=MzField(item,"success",null,null);
                var valid=MzField(item,"valid","is_valid",null);
                if((!MzMissing(success)&&success.IsBoolean&&!success.AsBool)||
                   MzMissing(valid)||!valid.IsBoolean||!valid.AsBool)
                {
                    var code=MzField(item,"code","error",null);
                    var status=MzField(item,"status",null,null);
                    string c=MzMissing(code)?"":code.Value.ToLowerInvariant();
                    string s=MzMissing(status)?"":status.Value.ToLowerInvariant();

                    if(c=="device_limit"||s=="device_limit_reached"){
                        MzReject("License is already bound to another device",true);return;
                    }
                    if(c=="key_expired"||s=="expired"){
                        MzReject("License expired",true);return;
                    }
                    if(c=="device_mismatch"){
                        MzReject("License is bound to another device",true);return;
                    }
                    MzReject("License invalid or inactive",true);return;
                }

                var statusNode=MzField(item,"status",null,null);
                if(!MzMissing(statusNode)&&statusNode.IsString){
                    string s=statusNode.Value.ToLowerInvariant();
                    if(s=="paused"||s=="blacklisted"||s=="expired"||s=="inactive"||s=="banned"){
                        MzReject("License invalid or inactive",true);return;
                    }
                }

                var responseDevice=MzField(item,"device_id",null,null);
                if(!MzMissing(responseDevice)&&responseDevice.IsString&&!String.IsNullOrEmpty(responseDevice.Value)){
                    if(!String.Equals(responseDevice.Value,MzDeviceId(),StringComparison.Ordinal)){
                        MzReject("Device verification failed",true);return;
                    }
                }

                DateTime expiry;
                var expiryNode=MzField(item,"expires_at","expiresAt","expiry");
                if(MzMissing(expiryNode))expiry=DateTime.UtcNow.AddDays(1);
                else if(!MzParseExpires(expiryNode,out expiry)){
                    MzReject("Missing license expiry",true);return;
                }

                if(expiry<=DateTime.UtcNow){
                    MzReject("License expired",true);return;
                }

                double seconds=(expiry-DateTime.UtcNow).TotalSeconds;
                if(seconds>3660d*86400d){
                    MzReject("Invalid license expiry",true);return;
                }

                MzExpiryUtc=expiry;
                MzLeaseDeadline=Time.realtimeSinceStartup+(float)Math.Min(seconds,2147483000d);
                MzLastValidation=Time.realtimeSinceStartup;
                MzLicenseValid=true;
                MzLicenseEverActive=true;
                MzNextRefresh=Time.realtimeSinceStartup+30;
                try{PlayerPrefs.SetString(MzLicensePrefsKey,MzLicenseKey);}catch(Exception){}
                MzLicenseMessage="License verified";
                MzActivationScreen=false;
                MzOpen=true;
                MzTab=0;
                MzDragMode=0;
            }catch(Exception){
                MzReject("Invalid license response",true);
            }
        }

        public static void MzForceExit()
        {
            // Kept for VM compatibility. Logout now returns directly to the key screen.
        }

        public static void MzLogout()
        {
            if(MzRequest!=null){try{MzRequest.Dispose();}catch(Exception){}MzRequest=null;}
            try{PlayerPrefs.DeleteKey(MzLicensePrefsKey);}catch(Exception){}
            MzLicenseKey=null;
            MzLicenseValid=false;
            MzLicenseEverActive=false;
            MzLeaseDeadline=0;
            MzExpiryUtc=DateTime.MinValue;
            MzLoginClear();
            MzRestoreSilent();
            MzResetAim();
            MzLicenseMessage="Enter your license key";
            MzActivationScreen=false;
            MzOpen=true;
            MzTab=0;
            MzDragMode=0;
        }

        public static void MzLicensePoll()
        {
            if(MzRequest==null)return;
            if(!MzRequest.isDone)return;

            UnityWebRequest completed=MzRequest;
            MzRequest=null;
            try{
                if(!String.IsNullOrEmpty(completed.error)){
                    MzLicenseValid=false;
                    MzLicenseMessage=String.IsNullOrEmpty(completed.error)?"Server verification failed":completed.error;
                    MzLeaseDeadline=0;
                    MzNextRefresh=Time.realtimeSinceStartup+2;
                    return;
                }
                string body=completed.downloadHandler==null?"":completed.downloadHandler.text;
                int code=(int)completed.responseCode;
                if(code<200||code>=300){
                    MzLicenseValid=false;
                    MzLicenseMessage="Server rejected verification ("+code.ToString()+")";
                    MzNextRefresh=Time.realtimeSinceStartup+2;
                    return;
                }
                MzAcceptValidation(body);
            }catch(Exception){
                MzLicenseValid=false;
                MzLicenseMessage="Verification failed";
                MzNextRefresh=Time.realtimeSinceStartup+2;
            }finally{
                try{completed.Dispose();}catch(Exception){}
            }
        }

        public static string MzCountdown()
        {
            double seconds=(MzExpiryUtc-DateTime.UtcNow).TotalSeconds;
            if(seconds<0)seconds=0;
            TimeSpan t=TimeSpan.FromSeconds(seconds);
            return ((int)t.TotalDays).ToString()+"d "+t.Hours.ToString("00")+"h "+t.Minutes.ToString("00")+"m "+t.Seconds.ToString("00")+"s";
        }

        public static void MzOpenFeedback()
        {
            try{
                Type app=Type.GetType("UnityEngine.Application, UnityEngine.CoreModule",false);
                if(app==null)app=Type.GetType("UnityEngine.Application, UnityEngine",false);
                if(app!=null){
                    var method=app.GetMethod("OpenURL",new Type[]{typeof(string)});
                    if(method!=null)method.Invoke(null,new object[]{"https://t.me/aimcorerobo"});
                }
            }catch(Exception){}
        }

        public static void MzFeedbackIcon(float x,float y,float o)
        {
            MzAccent(o);
            MzLine(x+1,y+15,x+10,y+7,2f);MzLine(x+10,y+7,x+19,y+15,2f);
            MzLine(x+2,y+16,x+18,y+16,2f);MzLine(x+2,y+16,x+2,y+6,2f);MzLine(x+18,y+16,x+18,y+6,2f);MzLine(x+2,y+6,x+18,y+6,2f);
        }

        public static void MzLogoutIcon(float x,float y,float o)
        {
            MzAccent(o);
            MzLine(x+2,y+3,x+2,y+19,2f);MzLine(x+2,y+3,x+8,y+3,2f);MzLine(x+2,y+19,x+8,y+19,2f);
            MzLine(x+9,y+11,x+19,y+11,2f);MzLine(x+14,y+6,x+19,y+11,2f);MzLine(x+14,y+16,x+19,y+11,2f);
        }

        public static void MzLanguageSelectorRow(float x,float y,float o)
        {
            MzTint(.115f,.133f,.16f,o);MzFill(x,y,620,44,8);
            MzTint(.94f,.94f,.96f,o);MzText(x+15,y+8,360,MzUiText("Language"));
            MzAccent(o);MzCenter(x+430,y+8,180,28,MzLanguageNames[MzLanguage]);
            if(MzTap(x,y,620,44))MzChooseLanguage=!MzChooseLanguage;
        }

        public static void MzKeyPanel(float x,float y)
        {
            float o=MzOpenAnim;
            if(!MzAuthorized()){MzLoginPopup();return;}

            // Compact Account layout: keep the important license details visible
            // inside the fixed Account viewport without requiring a large scroll.
            const float height=400f;
            const float content=340f;
            MzScrollBefore(x,y,height,content);

            float top=y,bottom=y+height,offset=MzScroll[4];

            // Live license timer.
            float row=y+8-offset;
            if(MzRowVisible(row,62,top,bottom)){
                MzGlassCard(x,row,620,62,true);
                MzTint(.97f,.97f,1,o);
                MzText(x+20,row+7,120,MzUiText("KEY"));
                MzAccent(o);
                MzText(x+20,row+32,560,MzMaskedLicense());
            }

            // Expiry + continuously updating countdown.
            row=y+82-offset;
            if(MzRowVisible(row,62,top,bottom)){
                MzGlassCard(x,row,620,62,false);
                MzTint(.94f,.95f,.98f,o);
                MzText(x+20,row+7,250,MzUiText("KEY TIMER"));
                MzAccent(o);
                MzText(x+20,row+32,560,MzCountdown());
            }

            // Build/version information.
            row=y+156-offset;
            if(MzRowVisible(row,50,top,bottom)){
                MzGlassCard(x,row,620,50,false);
                MzTint(.94f,.95f,.98f,o);
                MzText(x+20,row+11,430,MzUiText("VERSION"));
                MzAccent(o);
                MzText(x+455,row+11,140,"1.4.0");
            }

            // Feedback opens the existing AIM CORE feedback URL.
            row=y+218-offset;
            if(MzRowVisible(row,50,top,bottom)){
                MzTint(.115f,.133f,.16f,o);MzFill(x,row,620,50,10);
                MzFeedbackIcon(x+18,row+14,o);
                MzTint(.94f,.94f,.96f,o);MzText(x+55,row+11,520,MzUiText("Feedback"));
                if(MzTap(x,row,620,50))MzOpenFeedback();
            }

            // Sign out clears the license/session and returns to the key screen.
            row=y+280-offset;
            if(MzRowVisible(row,50,top,bottom)){
                MzTint(.115f,.133f,.16f,o);MzFill(x,row,620,50,10);
                MzLogoutIcon(x+18,row+14,o);
                MzTint(.94f,.94f,.96f,o);MzText(x+55,row+11,520,MzUiText("Sign Out"));
                if(MzTap(x,row,620,50))MzLogout();
            }

            MzScrollAfter(x,y,height,content);
        }

        public static void MzLoginPopup()
        {
            float x=MzPanelX,y=MzPanelY,o=MzOpenAnim,g=MzGlassOpacity;
            Color c=MzMenuAccent;
            MzTint(0,0,0,.34f*o);MzFill(x+4,y+5,800,500,20);
            MzTint(.16f,.05f,.24f,.46f*g*o);MzFill(x,y,800,500,19);
            MzTint(.72f,.45f,1,.16f*g*o);MzFill(x+1.5f,y+1.5f,797,497,18);
            MzTint(.06f,.02f,.10f,.82f*g*o);MzFill(x+3,y+3,794,494,17);

            MzTint(.98f,.98f,1,o);MzText(x+54,y+46,300,"AIM CORE");
            MzTint(.72f,.48f,1,.95f*o);MzText(x+56,y+78,360,"Premium Gaming Interface");
            MzTint(c.r,c.g,c.b,.65f*g*o);MzFill(x+54,y+100,692,2,1);

            MzTint(.96f,.96f,1,o);MzText(x+54,y+126,220,"LICENSE KEY");
            MzTint(.72f,.68f,.80f,o);
            MzMessage(x+54,y+156,692,46,MzLicenseMessage??"Enter your license key");

            MzGlassCard(x+54,y+214,692,62,false);
            MzTint(.97f,.97f,1,o);
            MzText(x+76,y+232,560,String.IsNullOrEmpty(MzLicenseKey)?"Enter your license key":MzLicenseKey);
            MzRefCheck(x+704,y+232,MzRequest!=null);

            if(MzRequest==null&&MzKeyboard==null&&MzTap(x+54,y+214,692,62))MzBeginCredentials();

            MzTint(.72f,.48f,1,.16f*g*o);MzFill(x+54,y+300,692,50,25);
            MzTint(1,1,1,o);
            MzCenter(x+54,y+300,692,50,MzRequest!=null?"VERIFYING...":"Tap the key field to enter and verify");
        }
    }
}
