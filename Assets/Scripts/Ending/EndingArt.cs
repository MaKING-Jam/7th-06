using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.Ending
{
    // Resources/Ending의 엔딩 그림을 한 번만 읽어 둔다.
    static class EndingArt
    {
        const string Folder = "Ending/";
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (!cache.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>(Folder + name);
                if (!sprite) Debug.LogWarning($"엔딩 그림을 찾지 못했다: {Folder}{name}");
                cache[name] = sprite;
            }
            return sprite;
        }
    }
}
