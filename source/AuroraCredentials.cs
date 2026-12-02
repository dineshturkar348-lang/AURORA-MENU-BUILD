using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static string MzLoginKey,MzLoginPassword;
        public static int MzLoginStep;
        // Legacy method kept for VM compatibility, but passwords are no longer requested.
        public static string MzCredentialHash(string key,string password){return null;}
        public static bool MzCredentialText(string value,int minimum,int maximum)
        {
            if(String.IsNullOrEmpty(value)||value.Length<minimum||value.Length>maximum)return false;
            for(int i=0;i<value.Length;i++)if(value[i]<33||value[i]>126)return false;
            return true;
        }
        public static void MzLoginClear(){MzLoginKey=null;MzLoginPassword=null;MzLoginStep=0;MzKeyboard=null;}
        public static void MzBeginCredentials()
        {
            if(MzRequest!=null)return;
            MzLoginStep=1;MzLicenseMessage="Enter your license key";
            MzKeyboard=TouchScreenKeyboard.Open("",TouchScreenKeyboardType.ASCIICapable,false,false,false,false,MzUiText("Enter your license key"),128);
        }
        public static void MzCredentialButton(){MzBeginCredentials();}
        public static void MzAcceptCredential(string value)
        {
            string key=value==null?null:value.Trim().ToUpperInvariant();MzLoginClear();
            if(!MzCredentialText(key,6,128)){MzReject("Invalid license key");return;}
            MzLicenseKey=key;MzBeginRead();
        }
        public static void MzCredentialPoll()
        {
            var keyboard=MzKeyboard;if(keyboard==null)return;
            var status=keyboard.status;
            if(status==TouchScreenKeyboard.Status.Done){string value=keyboard.text;MzKeyboard=null;MzAcceptCredential(value);}
            else if(status==TouchScreenKeyboard.Status.Canceled||status==TouchScreenKeyboard.Status.LostFocus){MzKeyboard=null;MzLoginStep=0;}
        }
    }
}
