using System;
using System.Collections;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace MakingJam.Player
{
    // 화면에 그려진 결과 카드 영역만 PNG로 저장한다. 글자는 화면에 그려진 그대로 찍히므로 한글이 깨지지 않는다.
    // WebGL: Plugins/WebGL/ResultImage.jslib로 내려받기(막히면 그림을 띄워 직접 저장). 에디터·PC: persistentDataPath.
    public static class ResultImageSaver
    {
        public enum Result { Downloaded, ShownForManualSave, SavedToFile, Failed }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int HeroSelfSaveImage(byte[] data, int length, string fileName);
        [DllImport("__Internal")] static extern void HeroSelfShowImage(byte[] data, int length, string fileName);
#endif

        public static byte[] LastImage { get; private set; }
        public static string LastFileName { get; private set; }
        public static string LastPath { get; private set; }

        // virtualArea: 960×540 가상 화면 좌표(MinigameSkin과 같은 기준). 그 프레임이 다 그려진 뒤 읽는다.
        public static IEnumerator Capture(Rect virtualArea, string fileName, Action<Result> done)
        {
            yield return new WaitForEndOfFrame();
            Result result;
            try
            {
                LastImage = Read(virtualArea);
                LastFileName = fileName;
                result = Save(LastImage, fileName);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                result = Result.Failed;
            }
            done?.Invoke(result);
        }

        static byte[] Read(Rect area)
        {
            float sx = Screen.width / MinigameSkin.Width, sy = Screen.height / MinigameSkin.Height;
            int x = Mathf.Clamp(Mathf.RoundToInt(area.x * sx), 0, Screen.width - 1);
            int width = Mathf.Clamp(Mathf.RoundToInt(area.width * sx), 1, Screen.width - x);
            int height = Mathf.Clamp(Mathf.RoundToInt(area.height * sy), 1, Screen.height);
            // ReadPixels는 왼쪽 아래가 원점이다.
            int y = Mathf.Clamp(Screen.height - Mathf.RoundToInt(area.yMax * sy), 0, Screen.height - height);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                texture.ReadPixels(new Rect(x, y, width, height), 0, 0, false);
                texture.Apply(false);
                return texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        static Result Save(byte[] png, string fileName)
        {
            if (png == null || png.Length == 0) return Result.Failed;
#if UNITY_WEBGL && !UNITY_EDITOR
            return HeroSelfSaveImage(png, png.Length, fileName) == 1 ? Result.Downloaded : Result.ShownForManualSave;
#else
            LastPath = Path.Combine(Application.persistentDataPath, fileName);
            File.WriteAllBytes(LastPath, png);
            Debug.Log("Result image saved: " + LastPath);
            return Result.SavedToFile;
#endif
        }

        // 다운로드가 보이지 않을 때: 마지막으로 만든 그림을 화면에 띄워 직접 저장하게 한다.
        public static bool ShowLast()
        {
            if (LastImage == null) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
            HeroSelfShowImage(LastImage, LastImage.Length, LastFileName);
            return true;
#else
            if (!string.IsNullOrEmpty(LastPath)) Application.OpenURL("file:///" + LastPath.Replace('\\', '/'));
            return true;
#endif
        }
    }
}
