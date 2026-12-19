using UnityEngine;
using MakingJam.NPC;

namespace MakingJam.Art
{
    // 고정 장치 시트를 TrapController 상태(기본·설치·사고)에 맞춰 바꾼다.
    public sealed class TrapArt : MonoBehaviour
    {
        [SerializeField] TrapController trap;
        [SerializeField] SpriteRenderer target;
        [Tooltip("Init, Installed, Caught 순서. 사고 칸이 둘이면 번갈아 재생한다.")]
        [SerializeField] Sprite[] frames;
        [SerializeField] bool loopIncident;

        public void Setup(TrapController owner, SpriteRenderer renderer, Sprite[] sheet, bool loop)
        {
            trap = owner;
            target = renderer;
            frames = sheet;
            loopIncident = loop;
        }

        SpriteRenderer cat, yarn, kid, balloon;
        Sprite sleeping, startled, meowing, smiling, crying, tears;
        static readonly Vector3 CatBed = new Vector3(-.04f, 1.29f, 0);
        static readonly Vector3 BranchTip = new Vector3(-1.20f, 1.62f, 0);
        float jump;
        float releasedAt;
        bool released;

        static Sprite Load(string name) => Resources.Load<Sprite>("TrapActors/" + name);

        SpriteRenderer Part(string label, Sprite sprite, float height, float x, float y, int order)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.transform.localPosition = new Vector3(x, y, 0);
            part.transform.localScale = Vector3.one * (height * sprite.pixelsPerUnit / sprite.rect.height);
            part.sprite = sprite;
            part.sortingLayerID = target.sortingLayerID;
            part.sortingOrder = target.sortingOrder + order;
            return part;
        }

        public void BindActors(NpcQuest quest)
        {
            if (cat || kid || !target) return;
            if (quest == NpcQuest.Cat)
            {
                var tree = Load("tree");
                var wool = Load("yarn");
                sleeping = Load("cat_sleep");
                startled = Load("cat_a");
                meowing = Load("cat_b");
                if (!tree || !wool || !sleeping || !startled || !meowing) return;
                // 기존 나무 시트에는 잠든 고양이가 그려져 있어 통째로 교체한다.
                target.enabled = false;
                Part("Cherry tree", tree, 3.41f, 0, 0, 0);
                cat = Part("Tabby", sleeping, .97f, CatBed.x, CatBed.y, 1);
                yarn = Part("Yarn", wool, .47f, .32f, -.05f, 2);
                yarn.enabled = false;
            }
            else if (quest == NpcQuest.Balloon)
            {
                var bunch = Load("bunch");
                var red = Load("balloon");
                smiling = Load("kid");
                crying = Load("cry_a");
                tears = Load("cry_b");
                if (!bunch || !red || !smiling || !crying || !tears) return;
                Part("Balloon bunch", bunch, .78f, 0, 2.02f, 1);
                kid = Part("Child", smiling, 1.32f, 1.62f, -.12f, 3);
                balloon = Part("Red balloon", red, 1.18f, 1.91f, .49f, 2);
            }
        }

        void AnimateCat()
        {
            bool caught = trap.currentState == TrapController.state.Caught;
            bool awake = caught || trap.currentState == TrapController.state.Installed;
            yarn.enabled = awake;
            // 설치에서 사고로 넘어갈 때는 다시 뛰지 않고, 구출 후에는 같은 경로로 돌아온다.
            jump = trap.currentState == TrapController.state.Init ? 0 :
                Mathf.MoveTowards(jump, awake ? 1 : 0, Time.deltaTime / .4f);
            float arc = 4 * jump * (1 - jump);
            var position = Vector3.Lerp(CatBed, BranchTip, jump);
            position.y += .48f * arc;

            bool landed = jump >= 1 && awake;
            float t = Time.time;
            float shake = landed ? Mathf.Sin(t * (caught ? 42 : 30)) * (caught ? .045f : .026f) : 0;
            position.x += shake;
            cat.flipX = awake;
            cat.sprite = !awake && jump <= 0 ? sleeping :
                landed && caught && Mathf.FloorToInt(t * 5) % 2 == 0 ? meowing : startled;
            cat.transform.localPosition = position;
            cat.transform.localRotation = Quaternion.Euler(0, 0, arc * (awake ? -9 : 9) - shake * 70);
        }

        void AnimateChild()
        {
            bool caught = trap.currentState == TrapController.state.Caught;
            if (caught && !released) releasedAt = Time.time;
            released = caught;
            float t = Time.time;
            float flight = caught ? t - releasedAt : 0;
            kid.sprite = !caught ? smiling : Mathf.FloorToInt(flight * 5) % 2 == 0 ? crying : tears;
            balloon.transform.localPosition = new Vector3(1.91f + Mathf.Sin(t * 2.5f) * .025f,
                .49f + Mathf.Sin(t * 3) * .02f + flight * (1.1f + .32f * flight), 0);
            balloon.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-13, 0, flight) + 3 * Mathf.Sin(t * 2));
            balloon.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(1.35f, 2.1f, flight));
        }

        void LateUpdate()
        {
            if (!trap || !target || frames == null || frames.Length == 0) return;
            if (cat) { AnimateCat(); return; }
            if (kid) { AnimateChild(); return; }
            int index = trap.currentState switch
            {
                TrapController.state.Installed => 1,
                TrapController.state.Caught => loopIncident
                    ? 2 + Mathf.FloorToInt(Time.time * 4) % Mathf.Max(1, frames.Length - 2) : 2,
                _ => 0
            };
            target.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }
    }
}
