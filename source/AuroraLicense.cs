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
        public static string MzHash(string value){byte[] digest=SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(value));return BitConverter.ToString(digest).Replace("-","").ToLowerInvariant();}
        public static void MzLicenseInit()
        {
            MzLanguageInit();MzLicenseValid=false;MzLeaseDeadline=0;MzExitRequested=false;
            // Hash the OS/Unity vendor-scoped device identifier. Never send raw IDFV.
            // No random fallback: changing a generated value would bypass 1-device binding.
            MzDeviceHash=null;
            try{
                string id=SystemInfo.deviceUniqueIdentifier;
                if(!String.IsNullOrEmpty(id)&&id!="n/a"&&id!="unknown")
                    MzDeviceHash=MzHash("aurora-ios-hwid-v11:"+id);
            }catch(Exception){}
            MzLicenseKey=PlayerPrefs.GetString("Aurora.OneKey.V1","");
            MzLicenseMessage=MzHex(MzDeviceHash)?"Enter your license key":"Device ID unavailable; contact support";
            if(MzHex(MzDeviceHash)&&MzCredentialText(MzLicenseKey,6,128))MzBeginRead();
        }
        public static bool MzHex(string s){if(s==null||s.Length!=64)return false;for(int i=0;i<s.Length;i++){char c=s[i];if(!(c>='0'&&c<='9')&&!(c>='a'&&c<='f'))return false;}return true;}
        // Fail closed on expiry and on validation outages; do not trust the UI toggle.
        public static bool MzAuthorized()
        {
            return MzLicenseValid&&Time.realtimeSinceStartup<MzLeaseDeadline&&Time.realtimeSinceStartup<MzLastValidation+90f;
        }
        public static string MzLicenseOrigin(){return "https://license.auroraios.online";}
        public static string MzKeyUrl(){return MzLicenseOrigin()+"/v1/validate";}
        public static bool MzValidLicenseUrl(string url){return String.Equals(url,MzKeyUrl(),StringComparison.Ordinal);}
        public static void MzStartRequest(UnityWebRequest request,int stage)
        {
            if(request==null||stage!=1||!MzValidLicenseUrl(request.url)){
                if(request!=null)request.Dispose();MzReject("Invalid license endpoint");return;
            }
            MzRequest=request;MzRequestStage=stage;MzRequestStarted=Time.realtimeSinceStartup;
            request.timeout=8;request.SetRequestHeader("Cache-Control","no-store");request.SendWebRequest();
        }
        public static void MzBeginRead()
        {
            if(MzRequest!=null||!MzCredentialText(MzLicenseKey,6,128))return;
            if(!MzHex(MzDeviceHash)){MzReject("Device ID unavailable; contact support");return;}
            // Same key entered on website and in-game; backend enforces 1 iOS device.
            // Admin credentials stay in VPS gateway, never embedded in this payload.
            string safeKey=MzLicenseKey.Replace("\\","\\\\").Replace("\"","\\\"");
            string body="{\"key\":\""+safeKey+"\",\"device_hash\":\""+MzDeviceHash+"\"}";
            var request=UnityWebRequest.Put(MzKeyUrl(),Encoding.UTF8.GetBytes(body));request.method="POST";
            request.SetRequestHeader("Content-Type","application/json");MzLicenseMessage="Validating license...";
            MzStartRequest(request,1);
        }
        public static bool MzMissing(JSONNode n){return System.Object.ReferenceEquals(n,null)||n.IsNull||n.Tag==JSONNodeType.None;}
        public static void MzReject(string message)
        {
            MzLicenseValid=false;MzLeaseDeadline=0;MzLicenseMessage=message;
            MzRestoreSilent();MzResetAim();MzNextRefresh=Time.realtimeSinceStartup+8;
        }
        public static void MzCheckRecord(string json,string ignoredDate){MzAcceptValidation(json);}
        public static void MzDenyLicense(string message)
        {
            MzReject(message);PlayerPrefs.DeleteKey("Aurora.OneKey.V1");MzLicenseKey=null;
            if(MzLicenseEverActive)MzForceExit();
        }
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
            utc=DateTime.MinValue;if(MzMissing(item))return false;
            try{
                if(item.IsNumber){double value=item.AsDouble;if(Double.IsNaN(value)||Double.IsInfinity(value)||value<1)return false;
                    if(value>100000000000d)value/=1000d;
                    utc=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(value);return true;}
                DateTime parsed;
                if(DateTime.TryParse(item.Value,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out parsed)){
                    utc=parsed.ToUniversalTime();return true;
                }
            }catch(Exception){}
            return false;
        }
        public static void MzAcceptValidation(string data)
        {
            // Expected: {"valid":true,"expires_at":"...UTC..."}, optionally nested in data.
            // Unknown/incomplete responses are denied rather than treated as success.
            try{
                if(String.IsNullOrEmpty(data)||data.Length>8192){MzReject("Invalid license response");return;}
                var envelope=JSONNode.Parse(data);if(MzMissing(envelope)||!envelope.IsObject){MzReject("Invalid license response");return;}
                var item=envelope;var nested=envelope["data"];
                if(!MzMissing(nested)&&nested.IsObject)item=nested;
                var state=MzField(item,"valid","is_valid","active");
                if(MzMissing(state)||!state.IsBoolean||!state.AsBool){
                    var why=MzField(item,"error",null,null);
                    string error=MzMissing(why)?"":why.Value;
                    if(error=="ip_not_verified"){MzReject("Verify IP on the website first");return;}
                    if(error=="device_mismatch"){MzDenyLicense("Key already bound to another device; ask admin to Reset HWID");return;}
                    MzDenyLicense("License invalid, paused or expired");return;
                }
                var bound=MzField(item,"device_bound",null,null);
                if(MzMissing(bound)||!bound.IsBoolean||!bound.AsBool){MzReject("Device binding not verified");return;}
                var status=MzField(item,"status",null,null);
                if(!MzMissing(status)&&status.IsString){string s=status.Value.ToLowerInvariant();
                    if(s=="paused"||s=="blacklisted"||s=="expired"||s=="inactive"||s=="banned"){
                        MzDenyLicense("License invalid, paused or expired");return;}}
                DateTime expiry;var expiryNode=MzField(item,"expires_at","expiresAt","expiry");
                if(MzMissing(expiryNode))expiryNode=MzField(item,"expires","expiration",null);
                if(!MzParseExpires(expiryNode,out expiry)){MzReject("Missing license expiry in API response");return;}
                double seconds=(expiry-DateTime.UtcNow).TotalSeconds;
                if(seconds<=0||seconds>3660d*86400d){MzDenyLicense("License expired");return;}
                bool firstLogin=!MzLicenseValid;
                MzExpiryUtc=expiry;MzLeaseDeadline=Time.realtimeSinceStartup+(float)seconds;
                MzLastValidation=Time.realtimeSinceStartup;MzLicenseValid=true;
                MzLicenseEverActive=true;MzNextRefresh=Time.realtimeSinceStartup+30;
                PlayerPrefs.SetString("Aurora.OneKey.V1",MzLicenseKey);
                MzLicenseMessage="License activated";
                if(firstLogin){MzOpen=true;MzTab=4;}
            }catch(Exception){MzReject("Invalid license response");}
        }
        public static void MzForceExit()
        {
            if(MzExitRequested)return;MzExitRequested=true;
            try{
                Type app=Type.GetType("UnityEngine.Application, UnityEngine.CoreModule",false);
                if(app==null)app=Type.GetType("UnityEngine.Application, UnityEngine",false);
                if(app==null)return;
                MethodInfo quit=app.GetMethod("Quit",new Type[0]);
                if(quit!=null)quit.Invoke(null,new object[0]);
            }catch(Exception){}
        }
        public static void MzLogout()
        {
            if(MzRequest!=null){MzRequest.Dispose();MzRequest=null;}
            PlayerPrefs.DeleteKey("Aurora.OneKey.V1");MzLicenseKey=null;
            MzLicenseValid=false;MzLeaseDeadline=0;MzLoginClear();MzRestoreSilent();MzResetAim();
            MzLicenseMessage="Signed out";MzForceExit();
        }
        public static void MzLicensePoll()
        {
            MzCredentialPoll();
            try{
                var request=MzRequest;
                if(request!=null&&request.isDone){
                    bool validOrigin=MzValidLicenseUrl(request.url);long code=request.responseCode;
                    string error=request.error;string data=request.downloadHandler==null?null:request.downloadHandler.text;
                    MzRequest=null;request.Dispose();
                    if(!validOrigin){MzReject("Invalid license endpoint");}
                    else if(code==502||code==503||code==504){MzReject("License gateway unavailable or API credentials invalid");}
                    else if(code!=200||error!=null||data==null){MzReject("Cannot validate license online (HTTP "+code.ToString()+")");}
                    else MzAcceptValidation(data);
                }
                if(MzLicenseValid&&Time.realtimeSinceStartup>=MzLeaseDeadline){
                    MzDenyLicense("License expired");
                }else if(MzLicenseValid&&Time.realtimeSinceStartup>=MzLastValidation+90f){
                    MzReject("Cannot validate license online");
                }
                if(MzRequest==null&&MzCredentialText(MzLicenseKey,6,128)&&!MzExitRequested&&
                    Time.realtimeSinceStartup>=MzNextRefresh)MzBeginRead();
                // A connection error denies gameplay, but does not force quit a paid
                // user's game. A definite revoke/expiry does force logout/quit.
                if(MzLicenseEverActive&&!MzAuthorized())MzRestoreSilent();
            }catch(Exception){MzReject("License check failed");}
        }
        public static string MzCountdown()
        {
            double seconds=(MzExpiryUtc-DateTime.UtcNow).TotalSeconds;
            if(seconds<0)seconds=0;TimeSpan t=TimeSpan.FromSeconds(seconds);
            return ((int)t.TotalDays).ToString()+"d "+t.Hours.ToString("00")+"h "+t.Minutes.ToString("00")+"m "+t.Seconds.ToString("00")+"s";
        }
        public static void MzOpenFeedback()
        {
            try{
                Type app=Type.GetType("UnityEngine.Application, UnityEngine.CoreModule",false);
                if(app==null)app=Type.GetType("UnityEngine.Application, UnityEngine",false);
                if(app!=null){var method=app.GetMethod("OpenURL",new Type[]{typeof(string)});
                    if(method!=null)method.Invoke(null,new object[]{"https://t.me/aurora_ios"});}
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
            MzTint(.115f,.133f,.16f,o);MzFill(x,y,314,44,8);
            MzTint(.94f,.94f,.96f,o);MzText(x+15,y+8,176,MzUiText("Language"));
            MzAccent(o);MzCenter(x+164,y+8,118,28,MzLanguageNames[MzLanguage]);
            // Account language selector intentionally has no chevron / arrow.
            if(MzTap(x,y,314,44))MzChooseLanguage=!MzChooseLanguage;
        }
        public static void MzKeyPanel(float x,float y)
        {
            float o=MzOpenAnim;
            if(!MzAuthorized()){
                MzLoginPopup();return;
            }
            float extra=MzChooseLanguage?8*40+12:0;
            const float height=367f;
            float content=378f+extra;
            MzScrollBefore(x,y,height,content);
            float top=y,bottom=y+height,offset=MzScroll[4];
            float row=y-offset;
            if(MzRowVisible(row,28,top,bottom)){MzTint(.92f,.93f,.96f,o);MzText(x,row,314,MzUiText("Your subscription expires at"));}
            row=y+29-offset;
            if(MzRowVisible(row,28,top,bottom)){MzAccent(o);MzText(x,row,314,MzExpiryUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"));}
            row=y+61-offset;
            if(MzRowVisible(row,28,top,bottom)){MzTint(.91f,.91f,.94f,o);MzText(x,row,314,MzUiText("Time remaining")+": "+MzCountdown());}
            row=y+103-offset;
            if(MzRowVisible(row,28,top,bottom)){MzTint(.90f,.91f,.95f,o);MzText(x,row,314,"This build is version 1.4.0");}
            row=y+132-offset;
            if(MzRowVisible(row,28,top,bottom)){MzAccent(o);MzText(x,row,314,"For game version 1.132.1");}
            row=y+176-offset;if(MzRowVisible(row,44,top,bottom)){
                MzTint(.115f,.133f,.16f,o);MzFill(x,row,314,44,8);
                MzFeedbackIcon(x+15,row+11,o);
                MzTint(.94f,.94f,.96f,o);MzText(x+47,row+8,226,MzUiText("Feedback"));
                if(MzTap(x,row,314,44))MzOpenFeedback();
            }
            row=y+228-offset;if(MzRowVisible(row,44,top,bottom)){
                MzTint(.115f,.133f,.16f,o);MzFill(x,row,314,44,8);
                MzLogoutIcon(x+15,row+11,o);
                MzTint(.94f,.94f,.96f,o);MzText(x+47,row+8,226,MzUiText("Logout"));
                if(MzTap(x,row,314,44))MzLogout();
            }
            row=y+276-offset;
            if(MzRowVisible(row,44,top,bottom))MzLanguageSelectorRow(x,row,o);
            if(MzChooseLanguage){
                for(int i=0;i<8;i++){
                    row=y+328+i*40-offset;if(!MzRowVisible(row,36,top,bottom))continue;
                    MzTint(.10f,.12f,.15f,o);MzFill(x+12,row,290,36,8);
                    if(MzLanguage==i){MzAccent(o);MzFill(x+16,row+4,3,28,1.5f);}
                    MzTint(.92f,.93f,.96f,o);MzText(x+28,row+4,226,MzLanguageNames[i]);
                    MzRefCheck(x+262,row+3,MzLanguage==i);
                    if(MzTap(x+12,row,290,36)){MzSetLanguage(i);MzChooseLanguage=false;}
                }
            }
            MzScrollAfter(x,y,height,content);
        }
        public static void MzLoginPopup()
        {
            float x=MzPanelX,y=MzPanelY,o=MzOpenAnim,g=MzGlassOpacity;
            Color c=MzMenuAccent;
            // Glass-style login window. Only UI styling; same existing handlers.
            MzTint(0,0,0,.26f*o);MzFill(x+5,y+7,460,500,38);
            MzTint(.79f,.81f,.85f,.24f*g*o);MzFill(x,y,460,500,36);
            MzTint(.13f,.14f,.17f,.90f*g*o);MzFill(x+2,y+2,456,496,34);
            MzTint(c.r,c.g,c.b,.11f*g*o);MzFill(x+4,y+4,452,492,33);
            MzTint(.98f,.98f,.99f,o);MzCenter(x+45,y+49,370,42,"AURORA IOS");
            MzTint(c.r,c.g,c.b,o);MzFill(x+179,y+98,102,3,1.5f);
            MzTint(.97f,.97f,.99f,o);MzCenter(x+43,y+117,374,39,MzUiText("License verification"));
            MzTint(.79f,.82f,.87f,o);MzMessage(x+54,y+173,352,47,MzUiText(MzLicenseMessage??"Enter your license key"));
            MzGlassCard(x+54,y+242,352,57,false);
            MzTint(.95f,.96f,.98f,o);MzCenter(x+68,y+242,324,57,MzUiText("Enter your license key"));
            if(MzRequest==null&&MzKeyboard==null&&MzTap(x+54,y+242,352,57))MzCredentialButton();
            MzTint(c.r,c.g,c.b,.36f*g*o);MzFill(x+54,y+322,352,55,27.5f);
            MzTint(c.r,c.g,c.b,.83f*o);MzFill(x+56,y+324,348,51,25.5f);
            MzTint(1,1,1,o);MzCenter(x+56,y+324,348,51,MzUiText(MzRequest==null?"Validate":"Checking..."));
            if(MzRequest==null&&MzTap(x+54,y+322,352,55)){
                if(MzCredentialText(MzLicenseKey,6,128))MzBeginRead();else MzBeginCredentials();
            }
        }
    }
}
