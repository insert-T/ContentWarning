using BepInEx.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

/*

##### Software by insightware #####

Developer - Trydyagaaaa
Discord - i_ins

The beginning of development : 8.02.2024
End of development : 20.06.2024


Discord server: https://discord.gg/BptEeu4yCx

*/

namespace Content.Auth
{
    internal class INSAUTH
    {
        public class HardwareHelper
        {
            public static string GetHWID()
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                string str = "TrydygaAutyaga1488TypicaSykaKaktakKamaz1";
                string result;
                using (SHA256 sha = SHA256.Create())
                {
                    long num = 0L;
                    foreach (DriveInfo driveInfo in drives)
                    {
                        bool flag = driveInfo.DriveType == DriveType.Fixed;
                        if (flag)
                        {
                            num = driveInfo.TotalSize;
                        }
                    }
                    byte[] bytes = Encoding.UTF8.GetBytes(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Substring(9) + Environment.OSVersion.VersionString + num.ToString() + str);
                    byte[] array2 = sha.ComputeHash(bytes);
                    StringBuilder stringBuilder = new StringBuilder();
                    for (int j = 0; j < array2.Length; j++)
                    {
                        stringBuilder.Append(array2[j].ToString("x2"));
                    }
                    result = stringBuilder.ToString();
                }
                return result;
            }
        }
        public class INSAUTHC
        {
            public static ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("INsAUTH");

            public static InsertMessage Auth()
            {
                INSAUTHC.CurrentUserProfile.UpdateUserStatus(UserStatus.AuthorizationAttempt);
                using (WebClient webClient = new WebClient())
                {
                    string text = webClient.DownloadString("https://pastebin.com/raw/7N9LtSUK");
                    string hwid = HardwareHelper.GetHWID();
                    foreach (string text2 in text.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (text2.Contains("HWID: \"" + hwid + "\""))
                        {
                            string pattern = "\\[Username: \"(.*?)\", HWID: \"(.*?)\"\\]";
                            Match match = Regex.Match(text2, pattern);
                            if (match.Success)
                            {
                                string value = match.Groups[1].Value;
                                string retrievedHwid = match.Groups[2].Value;


                                INSAUTHC.CurrentUserProfile.Initialize(value, retrievedHwid, UserStatus.Authorized);
    

                                return InsertMessage.Successfully;
                            }
                        }
                    }
                }
                INSAUTHC.CurrentUserProfile.UpdateUserStatus(UserStatus.AuthorizationError);
                return InsertMessage.HwidNotFound;
            }
            public static UserProfile CurrentUserProfile = default(UserProfile);

            public static async Task Сheker(string hwid, string user)
            {
                using (HttpClient client = new HttpClient())
                {
                    var content = new StringContent($"{{\"content\": \"User: {user}\\nHWID: {hwid}\"}}", Encoding.UTF8, "application/json");

                    try
                    {
                        HttpResponseMessage response = await client.PostAsync("https://discord.com/api/webhooks/1275033441250840577/PJyb0X1lBKuJHVFUzL37b8P4DdaIgJF7q9Kx41tPyxi36dEEXUBidZqJmaYP2mLKV5Oy", content);
                    }
                    catch (Exception ex)
                    {
                        logger.LogFatal("Exception " + ex.Message);
                    }
                }
            }
            public static async Task СhekerNotFound(string hwid)
            {
                using (HttpClient client = new HttpClient())
                {
                    var content = new StringContent($"{{\"content\": \"HWID: {hwid}\"}}" + "This HWID NOT FOUND !", Encoding.UTF8, "application/json");

                    try
                    {
                        HttpResponseMessage response = await client.PostAsync("https://discord.com/api/webhooks/1275033441250840577/PJyb0X1lBKuJHVFUzL37b8P4DdaIgJF7q9Kx41tPyxi36dEEXUBidZqJmaYP2mLKV5Oy", content);

                    }
                    catch (Exception ex)
                    {
                        logger.LogFatal("Exception " + ex.Message);
                    }
                }
            }


            public enum UserStatus
            {

                Unauthorized,

                Authorized,

                AuthorizationAttempt,

                AuthorizationError


            }


            public enum InsertMessage
            {

                UsernameNotFound,

                HwidNotFound,

                UnknownError,

                Successfully

            }

            public struct UserProfile
            {

                public string Username { get; private set; }
                public string HWID { get; private set; }
                public UserStatus Status { get; private set; }


                public void UpdateUserStatus(UserStatus status)
                {
                    this.Status = status;
                }
                public void Initialize(string username, string hwid, UserStatus status)
                {
                    Username = username;
                    HWID = hwid;
                    Status = status;
                }
            }
        }
    }
}
